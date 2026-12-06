using System;
using System.Collections.Generic;
using IBlameYou.Player;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // 온라인 친구 화면에도 (Net/NetGUI)
using GUILayout = IBlameYou.Net.NetGUILayout;

namespace IBlameYou.Core
{
    // 스테이지 사이 쉼터 (2026-11-24 사람 결정, Chunks/RestRule): 스테이지 1~4 클리어 결과 창 "쉼터로" → 이 창 → 다음 스테이지.
    // 판은 치운 상태라 저장 데이터(RunSave.Data)를 직접 고친다: 샘(한 번, 체력 가득), 떠돌이 상인(장비 4개, 낀 장비 판매가만큼 깎아 줌),
    // 상인 한마디. [다음 스테이지]·[저장하고 시작 화면] 둘 다 고친 데이터를 저장하고 넘긴다. 들어올 때 이미 한 번 저장했다.
    // 그림은 아직 없다 (메뉴 창만, 걷는 쉼터 장면은 아트 승인 뒤). CityMenu와 같은 둥근 패널·젤리 버튼.
    // 2026-12-05 걸어 다니는 쉼터 (RestArea, 사람 결정 C2 — 그림은 자리 표시): 쉼터에 오면 걷고, 샘 앞 W = 한 모금, 상인 앞 W = 이 창,
    // 오른쪽 문 앞 W = 다음 스테이지. 걷는 동안은 위쪽에 체력·골드·한마디만. Esc = 이 창, 창에서 Esc = 다시 걷기. 걷는 방을 못 만들면 예전처럼 창만.
    public class RestMenu : MonoBehaviour
    {
        private RunSave.Data data;
        private Action<RunSave.Data> onNext;
        private Action<RunSave.Data> onSaveQuit;
        private EquipmentShop shop;
        private float priceRate = 1f; // NPC 평판 값 배율 (ReputationRule, 쉼터에 들어올 때 정함)
        private string line;
        private string feedback = "";

        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle small;
        private GUIStyle button;
        private GUIStyle panel;
        private int keySelection;
        private bool keyboardUsed;
        private bool activateKeyHeld;
        private bool firstFrame = true;
        private bool done;
        private float openedAt = -1f;
        private RestArea walkArea;        // 걸어 다니는 쉼터 (없으면 창만)
        private bool menuOpen;        // 걷다가 연 쉼터 창
        private bool PanelVisible => walkArea == null || menuOpen;
        private const int EscapePressed = 100;

        // 칸: 0 샘 · 1..진열 수 상인 · 그다음 다음 스테이지 · 저장하고 시작 화면
        private int SlotSpring => 0;
        private int SlotShop(int i) => 1 + i;
        private int SlotNext => 1 + shop.Stock.Count;
        private int SlotQuit => SlotNext + 1;
        private int SlotCount => SlotQuit + 1;

        public void Initialize(RunSave.Data runData, Action<RunSave.Data> nextCallback, Action<RunSave.Data> saveQuitCallback)
        {
            data = runData;
            onNext = nextCallback;
            onSaveQuit = saveQuitCallback;
            shop = new EquipmentShop(RunFlowRule.StageSeed(data.seed, data.stage), RestRule.ShopRoom(data.stage));
            var reputation = ReputationState.Current;
            priceRate = ReputationRule.PriceRate(reputation);
            // 평판이 보통이 아니면 상인이 평판 한마디 (ReputationRule), 아니면 인과율이 높을 때 어두운 한마디 (GloomRule)
            line = ReputationRule.RestMerchantLine(reputation, unchecked(data.seed * 17 + data.stage) & 0x7fffffff)
                ?? RestRule.Line(data.seed, data.stage, GloomState.Causality);
            keySelection = SlotNext;
            GameAudio.PlayMusic("Menu");
            walkArea = RestArea.Create(data.stage, data.health, Mathf.Max(data.maxHealth, data.health));
            if (walkArea != null) walkArea.SpotChosen += OnAreaSpot;
        }

        private float MaxHealth => Mathf.Max(data.maxHealth, data.health);

        // 걷는 쉼터에서 W: 샘 = 한 모금, 상인 = 쉼터 창, 문 = 다음 스테이지
        private void OnAreaSpot(int index)
        {
            if (done || PanelVisible) return;
            switch ((RestAreaSpot)index)
            {
                case RestAreaSpot.Spring:
                    if (SpringLeft <= 0) feedback = "샘이 말랐다.";
                    else if (data.health >= MaxHealth) feedback = "체력이 이미 가득하다.";
                    else DrinkSpring(MaxHealth);
                    break;
                case RestAreaSpot.Merchant:
                    menuOpen = true;
                    keySelection = shop.Stock.Count > 0 ? SlotShop(0) : SlotNext;
                    keyboardUsed = false;
                    activateKeyHeld = false;
                    openedAt = -1f;
                    break;
                case RestAreaSpot.Door:
                    Leave(onNext);
                    break;
            }
        }

        private void OnDestroy()
        {
            // 온라인 친구로 들어가며 이 창이 치워질 때 등: 걷는 쉼터·몸도 같이
            TeardownArea();
        }

        private void TeardownArea()
        {
            if (walkArea == null) return;
            walkArea.SpotChosen -= OnAreaSpot;
            walkArea.Teardown();
            walkArea = null;
        }

        // 걷는 동안: 위쪽 가운데에 쉼터 이름·체력·골드·한마디·방금 한 일, 아래에 안내 한 줄. Esc = 쉼터 창.
        private void DrawWalkHud()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                e.Use();
                menuOpen = true;
                keyboardUsed = false;
                activateKeyHeld = false;
                keySelection = SlotNext;
                openedAt = -1f;
                GameAudio.PlaySfx("UiClick", 0.5f, 0.04f);
                return;
            }
            float width = Mathf.Min(620f, Screen.width - 20f);
            var box = new Rect((Screen.width - width) / 2f, 10f, width, 128f);
            GUI.Box(box, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(box.x + 16f, box.y + 8f, width - 32f, box.height - 16f));
            GUILayout.Label($"<b>쉼터 — 스테이지 {data.stage} 앞</b>   체력 {data.health:0}/{MaxHealth:0}  ·  <color=#ffd84d><b>골드 {data.gold}</b></color>", body);
            GUILayout.Label(line, small);
            if (IBlameYou.Net.NetSession.RemoteP2Active) GUILayout.Label("<color=#9fd8ff>온라인: 쉼터는 호스트(아루)가 걷고 고른다</color>", small);
            GUILayout.Label(feedback ?? "", small);
            GUILayout.EndArea();
            GUI.Label(new Rect(10f, Screen.height - 34f, Screen.width - 20f, 26f), RestAreaRule.Hint, small);
        }

        private void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
            title.normal.textColor = new Color(1f, 0.95f, 0.8f);
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            body.normal.textColor = Color.white;
            small = new GUIStyle(body) { fontSize = 13 };
            small.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            panel = new GUIStyle(GUI.skin.box);
            var panelTexture = Resources.Load<Texture2D>("UI/HUD/Panel");
            if (panelTexture != null)
            {
                panel.normal.background = panelTexture;
                panel.border = new RectOffset(10, 10, 10, 10);
            }
            button = CuteButton.Create(17);
        }

        private void OnGUI()
        {
            if (done || data == null) return;
            EnsureStyles();
            if (firstFrame)
            {
                firstFrame = false;
                activateKeyHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.Space);
            }
            if (walkArea != null) walkArea.Lock(PanelVisible);
            if (!PanelVisible)
            {
                DrawWalkHud();
                return;
            }
            if (openedAt < 0f) openedAt = Time.unscaledTime;

            // 창은 늘 600×620으로 짜고, 낮거나 좁은 창(600px 미만 높이 등)에서는 통째로 줄여 [다음]·[저장] 버튼이 잘리지 않게 한다 (GUI.matrix는 클릭 자리도 같이 바꾼다)
            const float width = 600f, height = 620f;
            float fit = Mathf.Min(1f, Mathf.Min((Screen.width - 20f) / width, (Screen.height - 20f) / height));
            if (fit < 0.3f) fit = 0.3f; // 말도 안 되게 작은 창: 너무 작아져 못 읽는 것보다 일부 잘리는 쪽
            var area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.3f);
            var screenMatrix = GUI.matrix;
            float pop = (t >= 1f ? 1f : Mathf.Lerp(0.88f, 1f, Mathf.SmoothStep(0f, 1f, t))) * fit;
            if (pop != 1f) GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), area.center);
            GUI.Box(area, GUIContent.none, panel);
            GUI.Box(area, GUIContent.none, panel);

            int pressed = HandleKeys(Event.current);

            GUILayout.BeginArea(new Rect(area.x + 28f, area.y + 16f, width - 56f, height - 32f));
            GUILayout.Label($"쉼터 — 스테이지 {data.stage} 앞", title, GUILayout.Height(48f));
            GUILayout.Label(line, small);
            if (IBlameYou.Net.NetSession.RemoteP2Active) GUILayout.Label("<color=#9fd8ff>온라인: 쉼터는 호스트(아루) 화면에서 고른다</color>", small); // 친구 화면에도 같은 글이 간다 (버그 점검 2026-11-24)
            GUILayout.Space(8f);
            float max = Mathf.Max(data.maxHealth, data.health);
            GUILayout.Label($"체력 {data.health:0}/{max:0}  ·  <color=#ffd84d><b>골드 {data.gold}</b></color>  ·  레벨 {data.level}", body);
            GUILayout.Label(EquippedText(), small);
            GUILayout.Space(10f);

            string spring = SpringLeft > 0 ? (data.health >= max ? "샘 — 체력이 이미 가득하다" : "샘 — 한 모금 마시고 체력 가득") : "샘 — 다 마셨다";
            if (MenuButton(SlotSpring, spring, 40f, pressed)) DrinkSpring(max);
            GUILayout.Space(8f);
            GUILayout.Label("떠돌이 상인 (낀 장비는 판매가만큼 깎아 준다)", small);
            int bought = -1;
            int nextSlot = SlotNext, quitSlot = SlotQuit; // 산 칸이 빠지기 전 번호: 마지막 진열품에서 Enter가 [다음 스테이지]까지 누르지 않게
            for (int i = 0; i < shop.Stock.Count; i++)
            {
                var item = shop.Stock[i];
                var current = Equipped(item.Slot);
                int cost = EquipmentShop.NetCost(item, current, priceRate);
                string swap = current != null ? $" ← {current.Name}" : "";
                string price = data.gold >= cost ? $"{cost}G" : $"<color=#ff8080>{cost}G</color>";
                string fresh = SaveData.IsNewGear((int)item.Id) ? " <color=#7dff7a>NEW</color>" : ""; // 장비 도감에 없는 장비 (2026-12-06)
                if (MenuButton(SlotShop(i), $"{item.Name}{fresh}{swap} · {price}", 34f, pressed)) bought = i;
                GUILayout.Space(3f);
            }
            if (bought >= 0) Buy(bought);
            GUILayout.Label(feedback ?? "", small); // 늘 그린다: 사고 마신 그 이벤트에 칸 수가 바뀌면 IMGUI가 [다음]·[저장] 클릭을 잃는다

            GUILayout.FlexibleSpace();
            bool next = MenuButton(nextSlot, $"다음 스테이지 {data.stage}로", 50f, pressed);
            GUILayout.Space(6f);
            bool quit = MenuButton(quitSlot, "저장하고 시작 화면", 38f, pressed);
            GUILayout.Label(walkArea != null ? "↑↓ 고르기 · Enter 누르기 · Esc 걷기로 · 저장은 쉼터에서만" : "↑↓ 고르기 · Enter 누르기 · 저장은 쉼터에서만", small);
            GUILayout.EndArea();
            GUI.matrix = screenMatrix;

            if (next) Leave(onNext);
            else if (quit) Leave(onSaveQuit);
            else if (pressed == EscapePressed && walkArea != null) menuOpen = false; // 그리기가 끝난 뒤 닫는다 (Layout과 KeyDown 모양이 같게)
        }

        private void Leave(Action<RunSave.Data> callback)
        {
            if (done) return;
            done = true;
            TeardownArea(); // 다음 판 플레이어·카메라를 만들기 전에 쉼터 몸을 끈다
            Destroy(this);
            callback?.Invoke(data);
        }

        // 남은 샘 횟수: 저장에 남겨 "저장하고 시작 화면" → 이어하기로 다시 열어도 또 마실 수 없다 (버그 점검 2026-11-29)
        private int SpringLeft => RestRule.SpringUses - data.springDrunk;

        private void DrinkSpring(float max)
        {
            if (SpringLeft <= 0 || data.health >= max)
            {
                feedback = SpringLeft <= 0 ? "샘이 말랐다." : "체력이 이미 가득하다."; // 창 버튼·Enter도 걷는 쉼터처럼 알려 준다 (버그 점검 2026-12-06)
                GameAudio.PlaySfx("Switch_Tick", 0.5f);
                return;
            }
            data.springDrunk++;
            data.health = RestRule.SpringHeal(data.health, max);
            feedback = "<color=#9fe8ff>샘물을 마셨다. 몸이 가볍다.</color>";
            RunSave.Save(data); // 쉼터 안에서 바뀐 것도 바로 남긴다 (앱을 꺼도)
            GameAudio.PlaySfx("Pickup", 0.7f, 0.05f);
            if (walkArea != null) walkArea.ShowHealth(data.health, MaxHealth);
        }

        // 산 칸은 빠지고 뒤 장비가 당겨지므로 연타·더블클릭으로 다른 장비까지 사지 않게 잠깐 쉰다 (버그 점검 2026-11-24)
        private const float BuyGap = 0.35f;
        private float buyReadyAt;

        private void Buy(int index)
        {
            if (Time.unscaledTime < buyReadyAt) return;
            var item = shop.Stock[index];
            var current = Equipped(item.Slot);
            if (current != null && current.Id == item.Id)
            {
                feedback = "<color=#ffd84d>이미 끼고 있다.</color>"; // 이어하기로 진열이 처음으로 돌아와도 같은 장비를 또 사지 않게 (버그 점검 2026-11-24)
                GameAudio.PlaySfx("UiClick", 0.4f, 0.02f);
                return;
            }
            var got = shop.Buy(index, current, data.gold, out int cost, priceRate);
            if (got == null)
            {
                feedback = "<color=#ff8080>골드가 모자라다.</color>";
                GameAudio.PlaySfx("UiClick", 0.4f, 0.02f);
                return;
            }
            if (keySelection > SlotShop(index)) keySelection--; // 산 칸이 빠지며 아래 칸이 당겨진다: Enter가 [다음] 대신 [저장하고 시작 화면]을 누르지 않게
            data.gold -= cost;
            buyReadyAt = Time.unscaledTime + BuyGap;
            data.goldSpent += cost;
            var ids = new List<int>();
            if (data.equipment != null)
                foreach (int id in data.equipment)
                    if (!Enum.IsDefined(typeof(EquipmentId), id) || new EquipmentItem((EquipmentId)id).Slot != got.Slot) ids.Add(id);
            ids.Add((int)got.Id);
            data.equipment = ids.ToArray();
            SaveData.RecordGear((int)got.Id); // 장비 도감 (쉼터에서 산 장비도 바로 오른다)
            data.maxHealth += MaxHealthOf(got) - MaxHealthOf(current); // 샘이 새 최대 체력까지 채우게 (체력 자체는 판에서 다시 맞춘다)
            data.health = Mathf.Min(data.health, data.maxHealth);     // 최대 체력이 낮은 장비로 바꾸면 창의 체력도 맞춘다
            feedback = $"{got.Name}을(를) 꼈다" + (current != null ? $" ({current.Name}은(는) 상인에게)" : "") + $" · -{cost}G";
            GameAudio.PlaySfx("Coin", 0.7f, 0.05f);
            RunSave.Save(data);
            if (walkArea != null) walkArea.ShowHealth(data.health, MaxHealth);
            keySelection = Mathf.Min(keySelection, SlotCount - 1);
        }

        private static float MaxHealthOf(EquipmentItem item)
        {
            if (item == null) return 0f;
            float sum = 0f;
            foreach (var stat in item.Stats())
                if (stat.Stat == EquipStat.MaxHealth) sum += stat.Value;
            return sum;
        }

        private EquipmentItem Equipped(EquipSlot slot)
        {
            if (data.equipment == null) return null;
            foreach (int id in data.equipment)
            {
                if (!Enum.IsDefined(typeof(EquipmentId), id)) continue;
                var item = new EquipmentItem((EquipmentId)id);
                if (item.Slot == slot) return item;
            }
            return null;
        }

        private string EquippedText()
        {
            var names = new List<string>();
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
            {
                var item = Equipped(slot);
                if (item != null) names.Add(item.Name);
            }
            return names.Count > 0 ? "낀 장비: " + string.Join(", ", names) : "낀 장비 없음";
        }

        // ↑↓·W/S 고르기, Enter·Space 누르기 → 눌린 칸 번호. 없으면 -1.
        private int HandleKeys(Event e)
        {
            if (e.type == EventType.KeyUp && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space))
                activateKeyHeld = false;
            if (e.type != EventType.KeyDown) return -1;
            if (e.keyCode == KeyCode.Escape && walkArea != null)
            {
                e.Use();
                return EscapePressed;
            }
            int step = 0;
            if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.W) step = -1;
            else if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.S) step = 1;
            if (step != 0)
            {
                if (keyboardUsed) keySelection = (keySelection + step + SlotCount) % SlotCount;
                keyboardUsed = true;
                GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
                e.Use();
                return -1;
            }
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space)
            {
                e.Use();
                if (activateKeyHeld) return -1; // 결과 창에서 누르던 키가 바로 새지 않게
                activateKeyHeld = true;
                keyboardUsed = true;
                GameAudio.PlaySfx("UiClick", 0.7f, 0.04f);
                return keySelection;
            }
            return -1;
        }

        private bool MenuButton(int slot, string label, float height, int keyPressed)
        {
            bool pressed = CuteButton.LayoutButton(label, button, GUILayout.Height(height));
            if (keyboardUsed && slot == keySelection) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            return pressed || keyPressed == slot;
        }
    }
}
