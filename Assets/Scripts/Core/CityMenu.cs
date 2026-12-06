using System;
using IBlameYou.Player;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // HUD를 온라인 친구 화면에도 (Net/NetGUI)
using GUILayout = IBlameYou.Net.NetGUILayout;

namespace IBlameYou.Core
{
    // 런 사이 도시 클라리온 — 메뉴 창 (Docs/CityDesign.md 6절 2단계, 2026-11-15 사람 결정 "도시 방식은 C": 메뉴 먼저, 걸어 다니는 광장은 베타 뒤).
    // 2026-12-05 걸어 다니는 광장 (CityPlaza, 사람 결정 D1·A2): 도시에 오면 광장을 걷고, 건물 앞 W로 수정 탑·아카데미 창, 성문에서 출발.
    // 광장에서는 메뉴 창을 감추고 위쪽에 영혼석·한마디만 보인다. Esc = 이 메뉴 창(예전과 같은 버튼, 시작 화면 포함), 다시 Esc = 광장.
    // 광장을 만들 수 없으면(그림·카메라 문제 등) 예전처럼 메뉴 창만 쓴다.
    // 시작 화면 "시작" → 스토리 소개 → 이 창 → 출발 → 판. 판이 끝나면 결과 창 "도시로 (R)" → 이 창.
    // 수정 탑(영구 능력치, 3단계)·아카데미(새 마법, 4단계)는 자리만 있고 아직 닫혀 있다. 기능 테스트는 이 창을 거치지 않는다.
    // IMGUI로 그린다 (시작 화면과 같은 둥근 패널·젤리 버튼).
    public partial class CityMenu : MonoBehaviour
    {
        private Action onDepart;
        private Action onBack;
        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle small;
        private GUIStyle button;
        private GUIStyle panel;
        private readonly DerivedStyle bodyLeft = new DerivedStyle();  // 탑·아카데미 줄 (OnGUI마다 새로 만들지 않게)
        private readonly DerivedStyle noteLeft = new DerivedStyle();
        private int keySelection = SlotDepart; // 0 수정 탑 · 1 아카데미 · 2 업적 · 3 출발 · 4 시작 화면
        private bool keyboardUsed;
        private bool activateKeyHeld; // 스토리 소개를 Space로 넘기고 누르고 있으면 그 키가 바로 출발로 새지 않게
        private bool firstFrame = true;
        private bool done;
        private float openedAt = -1f;
        private const int SlotTower = 0;
        private const int SlotAcademy = 1;
        private const int SlotAchievements = 2; // 업적 목록 (CityMenu.Achievements.cs)
        private const int SlotDepart = 3;
        private const int SlotBack = 4;
        private const int SlotCount = 5;
        private const int EscapePressed = 100;
        private const int CloseSubPressed = 101; // 수정 탑·아카데미에서 Esc: 그리기가 끝난 뒤 닫는다 (같은 이벤트 안에서 레이아웃이 바뀌지 않게)
        private bool towerOpen;       // 수정 탑 창 (도시 3단계)
        private int towerSelection;   // 0~5 항목 · 6 돌아가기 (CrystalTowerRule.StatCount)
        private float towerFlashAt = -10f; // 바친 순간 (창 반짝)
        private int towerFlashRow = -1;
        private Vector2 academyScroll; // 마법 8개가 창에 다 안 들어가서 줄 목록은 스크롤 (리뷰 LOW)
        private bool academyOpen;     // 아카데미 창 (도시 4단계). 칸 고르기는 towerSelection을 같이 쓴다
        private bool SubOpen => towerOpen || academyOpen || achievementsOpen;
        private int SubSlotCount => towerOpen ? CrystalTowerRule.StatCount + 1 : achievementsOpen ? 1 : SpellBook.Academy.Length + 1; // 업적은 돌아가기 하나 (↑↓는 목록 스크롤)

        private CityArrival arrival;
        private int talkIndex;        // 처음 방문은 선생님 세 줄을 말풍선을 눌러 넘긴다
        private int talkSeed;
        private int lastScrollSelection = -1;
        // 아카데미 줄마다 실제로 그려진 위·아래 (스크롤 안 좌표, Repaint 때 잰다). 설명이 길어 줄 높이가 달라도 키보드로 고른 줄이 가려지지 않게 (버그 점검 2026-12-04)
        private float[] academyRowTop, academyRowBottom;
        private int runDust;          // 방금 끝난 판에 얻은 영혼석 (말풍선 아래)
        private CityPlaza plaza;      // 걸어 다니는 광장 (없으면 메뉴 창만)
        private bool menuOpen;        // 광장에서 Esc로 연 메뉴 창
        private bool PanelVisible => plaza == null || menuOpen || SubOpen;

        public void Initialize(Action departCallback, Action backCallback, CityArrival cameFrom = CityArrival.FromStart)
        {
            onDepart = departCallback;
            onBack = backCallback;
            arrival = SaveData.CityVisited() ? cameFrom : CityArrival.FirstVisit;
            SaveData.MarkCityVisited();
            talkSeed = UnityEngine.Random.Range(0, 1000);
            runDust = cameFrom == CityArrival.AfterRun ? RunStats.HeartDust : 0;
            GameAudio.PlayMusic("Menu");
            Achievements.SyncSaved(); // 업적: 도감·도시·기록에서 이미 넘은 목표를 맞춰 본다 (업적이 생기기 전 저장도)
            plaza = CityPlaza.Create(cameFrom, TotalTowerLevels(GameSession.DevMode));
            if (plaza != null) plaza.SpotChosen += OnPlazaSpot;
        }

        private static int TotalTowerLevels(bool dev)
        {
            int total = 0;
            for (int i = 0; i < CrystalTowerRule.StatCount; i++) total += SaveData.TowerLevel((TowerStat)i, dev);
            return total;
        }

        // 광장 건물 앞 W: 수정 탑·아카데미 창을 열고, 성문이면 출발
        private void OnPlazaSpot(int index)
        {
            if (done || PanelVisible) return;
            switch ((CityPlazaSpot)index)
            {
                case CityPlazaSpot.Tower: OpenSub(true); break;
                case CityPlazaSpot.Academy: OpenSub(false); break;
                case CityPlazaSpot.Monument: OpenAchievements(); break;
                case CityPlazaSpot.Gate: Depart(); return;
                default: return;
            }
            activateKeyHeld = false;
            keyboardUsed = false; // W 톡으로 열었다: 첫 화살표·Enter는 고른 칸을 보여 주기만
            openedAt = -1f;       // 창이 톡 튀어나오게
        }

        private void OnDestroy()
        {
            // 온라인 친구로 들어가며 이 창이 치워질 때 등: 광장·광장 플레이어도 같이
            if (plaza != null) plaza.Teardown();
            plaza = null;
        }

        private void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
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
            button = CuteButton.Create(20);
        }

        private void OnGUI()
        {
            if (done) return;
            EnsureStyles();
            if (firstFrame)
            {
                firstFrame = false;
                activateKeyHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.Space);
            }
            if (plaza != null) plaza.Lock(PanelVisible);
            if (!PanelVisible)
            {
                DrawPlazaHud();
                return;
            }
            if (openedAt < 0f) openedAt = Time.unscaledTime;

            float height = SubOpen ? 640f : 580f; // 수정 탑 6항목 (2026-11-24), 업적 버튼 한 줄 (2026-12-06)
            // 낮은 창: 높이를 자르면 BeginArea가 아래 "돌아가기"·"출발"을 잘라 마우스로 못 눌렀다 → 창 전체를 줄인다 (쉼터 창의 fit과 같음)
            float fit = Mathf.Clamp(Mathf.Min(1f, (Screen.height - 20f) / height), 0.5f, 1f);
            float width = Mathf.Min(560f, (Screen.width - 20f) / fit); // 좁은 창에서도 화면 안에 (줄인 뒤 기준)
            var area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.3f);
            var screenMatrix = GUI.matrix;
            float pop = (t >= 1f ? 1f : Mathf.Lerp(0.88f, 1f, Mathf.SmoothStep(0f, 1f, t))) * fit;
            if (pop != 1f) GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), area.center);
            GUI.Box(area, GUIContent.none, panel);
            GUI.Box(area, GUIContent.none, panel); // 두 겹으로 덜 비치게 (시작 화면과 같은 방식)

            int pressed = HandleKeys(Event.current);
            bool dev = GameSession.DevMode;

            GUILayout.BeginArea(new Rect(area.x + 28f, area.y + 18f, width - 56f, height - 36f));
            GUILayout.Label(towerOpen ? "수정 탑" : academyOpen ? "아카데미" : achievementsOpen ? AchievementTabTitle : "마법 도시 클라리온", title, GUILayout.Height(52f));
            GUILayout.Label(towerOpen ? "영혼석을 바치면 몸이 튼튼해진다. 바칠수록 수정의 금이 메워진다."
                : academyOpen ? "\"역사상 가장 시끄러운 입학생들이군.\" 영혼석을 내면 이 세계의 주문을 가르쳐 준다."
                : achievementsOpen ? AchievementTabSubtitle
                : "금이 간 수정 탑 아래 광장. 성문 밖에는 괴물이 다가오고 있다.", small);
            GUILayout.Space(10f);
            string mode = dev ? "개발자 모드" : "일반 모드";
            GUILayout.Label($"<color=#f0b8ff><b>영혼석 {SaveData.HeartDust(dev)}</b></color>  <size=12>({mode}{(dev ? " · F1 +100" : "")})</size>", body);
            if (!SubOpen) DrawTalk();
            GUILayout.Space(14f);

            bool depart = false, back = false;
            if (towerOpen) DrawTower(pressed, dev);
            else if (academyOpen) DrawAcademy(pressed, dev);
            else if (achievementsOpen) DrawAchievements(pressed, dev);
            else
            {
                if (MenuButton(SlotTower, $"수정 탑 — 영구 능력치 ({TowerSummary(dev)})", 46f, pressed)) OpenSub(true);
                GUILayout.Space(6f);
                if (MenuButton(SlotAcademy, $"아카데미 — 새 마법 배우기 ({AcademySummary(dev)})", 46f, pressed)) OpenSub(false);
                GUILayout.Space(6f);
                if (MenuButton(SlotAchievements, $"업적 · 엔딩 목록 ({AchievementRule.Summary(Achievements.UnlockedCount(dev))})", 40f, pressed)) OpenAchievements();
                GUILayout.Space(14f);
                depart = MenuButton(SlotDepart, "출발 — 성문 밖 스테이지 1로", 54f, pressed);
                GUILayout.Space(6f);
                back = MenuButton(SlotBack, plaza != null ? "시작 화면" : "시작 화면 (Esc)", 40f, pressed);
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label(towerOpen ? "↑↓ 고르기 · Enter 바치기 · Esc 돌아가기" : achievementsOpen ? "←→·Tab 쪽 바꾸기 · ↑↓ 넘겨 보기 · Enter·Esc 돌아가기" : academyOpen ? "↑↓ 고르기 · Enter 배우기 · Esc 돌아가기" : plaza != null ? "↑↓ 고르기 · Enter 누르기 · Esc 광장으로" : "↑↓ 고르기 · Enter 누르기", small);
            GUILayout.EndArea();
            GUI.matrix = screenMatrix;
            ApplyPendingAchievementTab(); // 업적 · 엔딩 목록 · 장비 도감 쪽은 그리기가 끝난 뒤 바꾼다

            if (pressed == CloseSubPressed)
            {
                // IMGUI는 Layout 단계와 KeyDown 단계가 같은 모양이어야 한다. Esc를 받자마자 닫으면 KeyDown 단계가 탑·아카데미 대신
                // 시작 메뉴를 그려 Layout 기록과 어긋났다 (버그 점검 2026-11-24). 그리기가 끝난 뒤 닫는다.
                CloseSub();
                return;
            }
            if (SubOpen) return;
            if (depart) Depart();
            else if (back) Back();
            else if (pressed == EscapePressed)
            {
                if (plaza != null) menuOpen = false; // 광장으로 돌아가 걷기
                else Back();
            }
        }

        // 광장을 걷는 동안: 위쪽 가운데에 도시 이름·영혼석·한마디, 아래에 안내 한 줄. Esc = 메뉴 창.
        private void DrawPlazaHud()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                e.Use();
                menuOpen = true;
                keyboardUsed = false;
                activateKeyHeld = false; // 걷는 동안 Enter·Space를 뗀 것은 못 봤다 (도시에 올 때 누르고 있던 Enter가 첫 누르기를 삼키지 않게, 리뷰 LOW)
                keySelection = SlotDepart;
                openedAt = -1f;
                GameAudio.PlaySfx("UiClick", 0.5f, 0.04f);
                return;
            }
            bool dev = GameSession.DevMode;
            float width = Mathf.Min(620f, Screen.width - 20f);
            var area = new Rect((Screen.width - width) / 2f, 10f, width, 118f);
            GUI.Box(area, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(area.x + 16f, area.y + 8f, width - 32f, area.height - 16f));
            string mode = dev ? "개발자 모드" : "일반 모드";
            GUILayout.Label($"<b>마법 도시 클라리온</b>   <color=#f0b8ff><b>영혼석 {SaveData.HeartDust(dev)}</b></color>  <size=12>({mode})</size>", body);
            DrawTalk();
            GUILayout.EndArea();
            var hint = new Rect(10f, Screen.height - 34f, Screen.width - 20f, 26f);
            GUI.Label(hint, CityPlazaRule.Hint, small);
        }

        // ↑↓·W/S 고르기, Enter·Space 누르기 → 눌린 칸 번호, Esc → EscapePressed. 없으면 -1. 수정 탑 창이 열려 있으면 그 창의 칸.
        private int HandleKeys(Event e)
        {
            if (e.type == EventType.KeyUp && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space))
                activateKeyHeld = false;
            if (e.type != EventType.KeyDown) return -1;
            if (e.keyCode == KeyCode.F1 && GameSession.DevMode) // 개발자 모드 치트: 수정 탑·아카데미 시험용 영혼석 (개발자 모드 저장에만)
            {
                e.Use();
                SaveData.AddHeartDust(100);
                PlayerPrefs.Save();
                GameAudio.PlaySfx("UiClick", 0.7f, 0.04f);
                return -1;
            }
            if (e.keyCode == KeyCode.Escape)
            {
                e.Use();
                return SubOpen ? CloseSubPressed : EscapePressed;
            }
            if (achievementsOpen && (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.Tab
                || e.keyCode == KeyCode.A || e.keyCode == KeyCode.D))
            {
                // 업적 · 엔딩 목록 · 장비 도감 (←·A = 왼쪽 쪽, →·D = 오른쪽 쪽, Tab = 다음 쪽으로 돌기)
                e.Use();
                int next = e.keyCode == KeyCode.Tab ? (achievementTab + 1) % AchievementTabCount
                    : e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.D ? Mathf.Min(achievementTab + 1, AchievementTabCount - 1)
                    : Mathf.Max(achievementTab - 1, 0);
                SelectAchievementTab(next);
                return -1;
            }
            int step = 0;
            if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.W) step = -1;
            else if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.S) step = 1;
            if (step != 0)
            {
                // 첫 화살표는 지금 고른 칸을 보여 주기만 한다 (리뷰 LOW: 마우스로 연 창에서 첫 칸을 건너뛰지 않게)
                if (achievementsOpen) achievementScroll.y = Mathf.Max(0f, achievementScroll.y + step * AchievementScrollStep); // 업적·엔딩 목록은 스크롤 (돌아가기 하나뿐)
                else if (keyboardUsed && SubOpen) towerSelection = (towerSelection + step + SubSlotCount) % SubSlotCount;
                else if (keyboardUsed) keySelection = (keySelection + step + SlotCount) % SlotCount;
                keyboardUsed = true;
                GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
                e.Use();
                return -1;
            }
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space)
            {
                e.Use();
                if (activateKeyHeld) return -1; // 누른 채 키 반복
                activateKeyHeld = true;
                if (SubOpen && !keyboardUsed)
                {
                    // 마우스로 연 수정 탑·아카데미에서 첫 Enter는 고른 칸을 보여 주기만 한다 (테두리 없는 첫 줄을 사 버리지 않게, 버그 점검 2026-11-24)
                    keyboardUsed = true;
                    GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
                    return -1;
                }
                keyboardUsed = true;
                GameAudio.PlaySfx("UiClick", 0.7f, 0.04f);
                return SubOpen ? towerSelection : keySelection;
            }
            return -1;
        }

        private bool MenuButton(int slot, string label, float height, int keyPressed)
        {
            bool pressed = CuteButton.LayoutButton(label, button, GUILayout.Height(height));
            if (keyboardUsed && slot == keySelection) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            return pressed || keyPressed == slot;
        }

        // ---- 수정 탑 창 (Docs/CityDesign.md 4절): 4항목 × 5단계, 줄마다 단계 점·지금/다음 값·바치기 버튼 ----

        private void OpenSub(bool tower)
        {
            towerOpen = tower;
            academyOpen = !tower;
            achievementsOpen = false;
            towerSelection = 0;
            academyScroll = Vector2.zero; // 다시 열면 첫 줄부터 (지난번 스크롤이 남아 첫 줄이 화면 밖이던 것)
            lastScrollSelection = -1;
        }

        private void CloseSub()
        {
            keySelection = towerOpen ? SlotTower : academyOpen ? SlotAcademy : SlotAchievements;
            towerOpen = false;
            academyOpen = false;
            achievementsOpen = false;
        }

        // 탑지기·선생님 한마디 말풍선 (CityTalkRule). 처음 방문은 눌러서 세 줄을 넘긴다.
        private void DrawTalk()
        {
            string speaker = CityTalkRule.Speaker(arrival);
            string line = arrival == CityArrival.FirstVisit ? CityTalkRule.Line(arrival, talkIndex) : CityTalkRule.Line(arrival, talkSeed, GloomState.Causality, ReputationState.Current); // 인과율·선악도 평판 한마디
            bool more = arrival == CityArrival.FirstVisit && talkIndex < CityTalkRule.FirstVisitLines.Length - 1;
            string text = $"<color=#ffd98a><b>{speaker}</b></color>  {line}{(more ? "  <size=11>▶ 누르기</size>" : "")}";
            if (GUILayout.Button(text, small, GUILayout.MinHeight(36f)) && more) talkIndex++;
            if (runDust > 0) GUILayout.Label($"<color=#f0b8ff>이번 판 영혼석 +{runDust}</color>", small);
        }

        // 수정 탑 그림: 가운데 수정에 남은 금(CrystalTowerRule.TotalLevels - 산 단계)이 실금으로, 단계가 오를수록 빛이 밝아진다.
        private void DrawCrystal(Rect rect, int totalLevels)
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            var matrix = GUI.matrix;
            float glow = Mathf.Lerp(0.35f, 1f, totalLevels / (float)CrystalTowerRule.TotalLevels) * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 2.5f));
            var center = rect.center;
            GUI.color = new Color(0.75f, 0.6f, 1f, 0.25f * glow); // 둘레 빛
            GUI.DrawTexture(new Rect(center.x - rect.width * 0.7f, center.y - rect.height * 0.55f, rect.width * 1.4f, rect.height * 1.1f), Texture2D.whiteTexture);
            GUIUtility.ScaleAroundPivot(new Vector2(0.62f, 1f), center); // 세로로 긴 마름모
            GUIUtility.RotateAroundPivot(45f, center);
            float side = rect.height * 0.7f;
            GUI.color = new Color(0.62f + 0.3f * glow, 0.55f + 0.3f * glow, 1f, 1f);
            GUI.DrawTexture(new Rect(center.x - side / 2f, center.y - side / 2f, side, side), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            int cracks = CityTalkRule.Cracks(totalLevels);
            var random = new System.Random(77); // 금 자리는 늘 같게
            GUI.color = new Color(0.25f, 0.15f, 0.4f, 0.85f);
            for (int i = 0; i < CrystalTowerRule.TotalLevels; i++)
            {
                float x = center.x + ((float)random.NextDouble() - 0.5f) * rect.width * 0.5f;
                float y = center.y + ((float)random.NextDouble() - 0.5f) * rect.height * 0.6f;
                float angle = (float)random.NextDouble() * 180f;
                if (i >= cracks) continue; // 메워진 금
                GUIUtility.RotateAroundPivot(angle, new Vector2(x, y));
                GUI.DrawTexture(new Rect(x - 6f, y - 0.75f, 12f, 1.5f), Texture2D.whiteTexture);
                GUI.matrix = matrix;
            }
            GUI.color = previous;
        }

        private static string TowerSummary(bool dev)
        {
            int total = 0;
            for (int i = 0; i < CrystalTowerRule.StatCount; i++) total += SaveData.TowerLevel((TowerStat)i, dev);
            return $"{total}/{CrystalTowerRule.StatCount * CrystalTowerRule.MaxLevel}단계";
        }

        private void DrawTower(int pressed, bool dev)
        {
            int total = 0;
            for (int i = 0; i < CrystalTowerRule.StatCount; i++) total += SaveData.TowerLevel((TowerStat)i, dev);
            var crystalRow = GUILayoutUtility.GetRect(10f, 70f, GUILayout.ExpandWidth(true));
            DrawCrystal(new Rect(crystalRow.center.x - 30f, crystalRow.y, 60f, 70f), total);
            for (int i = 0; i < CrystalTowerRule.StatCount; i++)
            {
                var stat = (TowerStat)i;
                int level = SaveData.TowerLevel(stat, dev);
                int cost = CrystalTowerRule.Cost(stat, level);
                bool canBuy = CrystalTowerRule.CanBuy(stat, level, SaveData.HeartDust(dev));
                string dots = new string('●', level) + new string('○', CrystalTowerRule.MaxLevel - level);
                string now = level > 0 ? CrystalTowerRule.BonusText(stat, level) : "+0";
                string next = cost < 0 ? "최대" : $"→ {CrystalTowerRule.BonusText(stat, level + 1)}";

                GUILayout.BeginHorizontal();
                var rowColor = Time.unscaledTime - towerFlashAt < 0.4f && towerFlashRow == i ? "#fff3a0" : "#ffffff";
                GUILayout.Label($"<color={rowColor}><b>{CrystalTowerRule.Name(stat)}</b>  <color=#f0b8ff>{dots}</color>  {now} {next}</color>",
                    bodyLeft.Get(body, s => s.alignment = TextAnchor.MiddleLeft), GUILayout.Height(40f));
                bool wasEnabled = GUI.enabled;
                GUI.enabled = canBuy;
                bool buy = CuteButton.LayoutButton(cost < 0 ? "완성" : $"바치기 {cost}", button, GUILayout.Width(150f), GUILayout.Height(40f));
                if (keyboardUsed && towerSelection == i) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
                GUI.enabled = wasEnabled;
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
                if (buy || pressed == i) BuyTower(stat, i, dev);
            }
            GUILayout.Space(10f);
            bool back = CuteButton.LayoutButton("돌아가기 (Esc)", button, GUILayout.Height(40f));
            if (keyboardUsed && towerSelection == CrystalTowerRule.StatCount) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            if (back || pressed == CrystalTowerRule.StatCount) CloseSub();
        }

        private void BuyTower(TowerStat stat, int row, bool dev)
        {
            if (!SaveData.BuyTowerLevel(stat, dev))
            {
                GameAudio.PlaySfx("UiClick", 0.3f, 0.02f); // 영혼석이 모자라거나 최대 (Enter로 눌렀을 때만 여기 온다)
                return;
            }
            towerFlashAt = Time.unscaledTime;
            towerFlashRow = row;
            GameAudio.PlaySfx("RunStart", 0.5f); // 맑은 "따-링" — 수정에 영혼석이 스며드는 소리
        }

        // ---- 아카데미 창 (Docs/CityDesign.md 5절): 배울 수 있는 마법 줄마다 속성 색 이름·설명·배우기 버튼 ----

        private static string AcademySummary(bool dev)
        {
            int learned = 0;
            foreach (var spell in SpellBook.Academy) if (SaveData.SpellLearned(spell.Id, dev)) learned++;
            return $"{learned}/{SpellBook.Academy.Length}";
        }

        private void DrawAcademy(int pressed, bool dev)
        {
            var left = bodyLeft.Get(body, s => s.alignment = TextAnchor.MiddleLeft);
            var note = noteLeft.Get(small, s => s.alignment = TextAnchor.UpperLeft);
            const float rowHeight = 62f;
            float viewHeight = 640f - 300f; // 창 높이는 고정 640 (낮은 화면은 창 전체를 줄인다, OnGUI의 fit)
            // 키보드로 고른 줄이 바뀔 때만 그 줄이 보이게 스크롤 (마우스 휠과 다투지 않게, 리뷰 LOW)
            if (keyboardUsed && towerSelection != lastScrollSelection && towerSelection < SpellBook.Academy.Length)
            {
                int sel = towerSelection;
                bool measured = academyRowBottom != null && sel < academyRowBottom.Length && academyRowBottom[sel] > academyRowTop[sel];
                float top = measured ? academyRowTop[sel] : sel * rowHeight;
                float bottom = measured ? academyRowBottom[sel] : (sel + 1) * rowHeight;
                academyScroll.y = Mathf.Clamp(academyScroll.y, bottom - viewHeight, top);
            }
            lastScrollSelection = towerSelection;
            academyScroll = GUILayout.BeginScrollView(academyScroll, GUILayout.Height(viewHeight));
            if (academyRowTop == null || academyRowTop.Length != SpellBook.Academy.Length)
            {
                academyRowTop = new float[SpellBook.Academy.Length];
                academyRowBottom = new float[SpellBook.Academy.Length];
            }
            for (int i = 0; i < SpellBook.Academy.Length; i++)
            {
                var spell = SpellBook.Academy[i];
                bool learned = SaveData.SpellLearned(spell.Id, dev);
                bool canLearn = !learned && SaveData.HeartDust(dev) >= spell.DustCost;
                string color = "#" + ColorUtility.ToHtmlStringRGB(ElementInfo.Color(spell.Element));
                bool flash = Time.unscaledTime - towerFlashAt < 0.4f && towerFlashRow == i;

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                GUILayout.Label($"<color={(flash ? "#fff3a0" : color)}><b>{spell.Name}</b></color>  <size=12>{ElementInfo.KoreanName(spell.Element)} · 마나 {spell.ManaCost:0}</size>", left, GUILayout.Height(24f));
                GUILayout.Label(spell.Description, note);
                GUILayout.EndVertical();
                bool wasEnabled = GUI.enabled;
                GUI.enabled = canLearn;
                bool buy = CuteButton.LayoutButton(learned ? "배움" : $"배우기 {spell.DustCost}", button, GUILayout.Width(150f), GUILayout.Height(44f));
                if (keyboardUsed && towerSelection == i) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
                GUI.enabled = wasEnabled;
                GUILayout.EndHorizontal();
                if (Event.current.type == EventType.Repaint)
                {
                    var rowRect = GUILayoutUtility.GetLastRect();
                    academyRowTop[i] = rowRect.yMin;
                    academyRowBottom[i] = rowRect.yMax;
                }
                GUILayout.Space(6f);
                if (buy || pressed == i) LearnSpell(spell, i, dev);
            }
            GUILayout.EndScrollView();
            GUILayout.Label("배운 마법은 P2 우클릭 다이얼에서 그 속성을 고르면 나온다.", small);
            GUILayout.Space(6f);
            bool back = CuteButton.LayoutButton("돌아가기 (Esc)", button, GUILayout.Height(40f));
            if (keyboardUsed && towerSelection == SpellBook.Academy.Length) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            if (back || pressed == SpellBook.Academy.Length) CloseSub();
        }

        private void LearnSpell(SpellDefinition spell, int row, bool dev)
        {
            if (!SaveData.LearnSpell(spell.Id, spell.DustCost, dev))
            {
                GameAudio.PlaySfx("UiClick", 0.3f, 0.02f);
                return;
            }
            towerFlashAt = Time.unscaledTime;
            towerFlashRow = row;
            GameAudio.PlaySfx($"Cast_{spell.Element}", 0.7f); // 그 속성 영창 소리
        }

        // 출발: 시작 화면의 출발과 같은 "따-링!" + 어두운 덮개에서 밝아지며 판 시작 (ScreenFlash.StartFade는 월드 카메라가 생긴 뒤).
        private void Depart()
        {
            done = true;
            TeardownPlaza(); // 새 판 플레이어·카메라를 만들기 전에 광장 플레이어를 끈다
            Destroy(this);
            onDepart?.Invoke();
            GameAudio.PlaySfx("RunStart", 0.8f);
            ScreenFlash.StartFade();
        }

        private void Back()
        {
            done = true;
            TeardownPlaza();
            Destroy(this);
            onBack?.Invoke();
        }

        private void TeardownPlaza()
        {
            if (plaza == null) return;
            plaza.SpotChosen -= OnPlazaSpot;
            plaza.Teardown();
            plaza = null;
        }
    }
}
