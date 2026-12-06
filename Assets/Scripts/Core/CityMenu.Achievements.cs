using IBlameYou.Player;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUILayout = IBlameYou.Net.NetGUILayout;

namespace IBlameYou.Core
{
    // 도시 메뉴 "업적" 창 (2026-12-06, 사람 결정 I4 업적 — 목록은 가안 Chunks/AchievementRule).
    // 줄마다 달성 여부(금별/빈 별)·이름·설명·진행(37/100). 목록은 스크롤(마우스 휠·↑↓), 돌아가기 하나.
    // 2026-12-06: 같은 창에 "엔딩 목록" 쪽 (E7 — 엔딩을 본 뒤 새 게임, 목록만 남는다). 위 두 칸 또는 ←→·Tab으로 바꾼다.
    // 본 결말은 번호·한 줄 요약, 못 본 결말은 ??? (번호도 숨김 — 숨은 값 힌트 없음).
    // 2026-12-06: 셋째 쪽 "장비 도감" (GearCodex) — 부위마다 머리줄 "로브 3/8", 낀 적 있는 장비는 이름·능력치, 없으면 ???.
    // 2026-12-06: 넷째 쪽 "몬스터 도감" (MonsterCodexRule·MonsterCodexLog) — 스테이지마다 머리줄 "초원 7/11", 쓰러뜨린 적은 이름·등급·수·한 줄 설명, 아니면 ???.
    // 2026-12-06: 다섯째 쪽 "기록" (PlayRecordRule) — 업적이 세는 누적 값을 묶음별로 (숨은 능력치는 보이지 않음).
    public partial class CityMenu
    {
        private const float AchievementRowHeight = 52f;
        private const float EndingRowHeight = 30f;
        private const float GearRowHeight = 26f;
        private const float MonsterRowHeight = 22f;
        private const float RecordRowHeight = 24f;
        private const int AchievementTabCount = 5; // 0 업적 · 1 엔딩 목록 · 2 장비 도감 · 3 몬스터 도감 · 4 기록
        private bool achievementsOpen;
        private int achievementTab; // 업적 창의 쪽
        private int pendingAchievementTab = -1; // 바꿀 쪽. 그리기가 끝난 뒤 바꾼다 (같은 이벤트 안에서 줄 수가 바뀌면 IMGUI 레이아웃이 어긋남)
        private bool EndingsTab => achievementTab == 1;
        private bool GearTab => achievementTab == 2;
        private bool MonsterTab => achievementTab == 3;
        private bool RecordTab => achievementTab == 4;
        private Vector2 achievementScroll;
        private readonly DerivedStyle achievementName = new DerivedStyle();
        private readonly DerivedStyle achievementNote = new DerivedStyle();
        private readonly DerivedStyle achievementProgress = new DerivedStyle();
        private readonly DerivedStyle achievementTabButton = new DerivedStyle(); // 쪽 칸 5개가 한 줄에 들어가게 글자를 조금 작게
        private readonly DerivedStyle recordValue = new DerivedStyle();

        private void OpenAchievements()
        {
            towerOpen = false;
            academyOpen = false;
            achievementsOpen = true;
            achievementTab = 0;
            pendingAchievementTab = -1;
            towerSelection = 0;
            achievementScroll = Vector2.zero;
            Achievements.SyncSaved();
        }

        private string AchievementTabTitle => EndingsTab ? "엔딩 목록" : GearTab ? "장비 도감" : MonsterTab ? "몬스터 도감" : RecordTab ? "기록" : "업적";

        private string AchievementTabSubtitle => EndingsTab ? "둘이 지나온 끝들. 세계는 처음으로 돌아가도 기억은 남는다."
            : GearTab ? "한 번이라도 껴 본 장비. 판이 끝나면 사라져도 기억은 남는다."
            : MonsterTab ? "둘이 쓰러뜨린 것들. 원망은 받아도 기록은 남긴다."
            : RecordTab ? "둘이 함께 쌓아 온 숫자들. 누가 더 했는지는 적혀 있지 않다."
            : "둘이 함께 해낸 일들. 누구 덕인지는 묻지 말자.";

        // 쪽 바꾸기 (←→·Tab·위 칸 누르기). 여기서는 적어 두기만 하고 OnGUI 끝의 ApplyPendingAchievementTab이 바꾼다.
        private void SelectAchievementTab(int tab)
        {
            pendingAchievementTab = Mathf.Clamp(tab, 0, AchievementTabCount - 1);
        }

        private void ApplyPendingAchievementTab()
        {
            if (pendingAchievementTab < 0) return;
            int tab = pendingAchievementTab;
            pendingAchievementTab = -1;
            if (!achievementsOpen || achievementTab == tab) return;
            achievementTab = tab;
            achievementScroll = Vector2.zero;
            GameAudio.PlaySfx("UiClick", 0.45f, 0.04f);
        }

        // 장비 도감 줄 수: 부위 머리줄 3 + 장비 수
        private static int GearRowCount => 3 + EquipmentBook.All.Count;

        // 몬스터 도감 줄 수: 스테이지 머리줄 + 종류마다 이름·설명 두 줄
        private static int MonsterRowCount
        {
            get
            {
                int stages = 0;
                foreach (int _ in MonsterCodexRule.Stages()) stages++;
                return stages + MonsterCodexRule.Total * 2;
            }
        }

        private float AchievementListHeight => EndingsTab ? EndingRule.DistinctEndingCount * EndingRowHeight
            : GearTab ? GearRowCount * GearRowHeight
            : MonsterTab ? MonsterRowCount * MonsterRowHeight
            : RecordTab ? PlayRecordRule.LineCount * RecordRowHeight
            : AchievementRule.Count * AchievementRowHeight;
        private float AchievementScrollStep => EndingsTab ? EndingRowHeight * 2f : GearTab ? GearRowHeight * 2f : MonsterTab ? MonsterRowHeight * 2f : RecordTab ? RecordRowHeight * 2f : AchievementRowHeight;

        private void DrawAchievementTabs(bool dev)
        {
            int seen = EndingRule.SeenCount(SaveData.EndingsMask(dev));
            long gear = SaveData.GearCodexMask(dev);
            GUILayout.BeginHorizontal();
            // 칸 글은 짧게 (창 폭 560에 5칸). 쪽 이름 전체는 창 제목에 나온다.
            string[] labels =
            {
                "업적",
                $"엔딩 {seen}/{EndingRule.DistinctEndingCount}",
                $"장비 {GearCodex.Count(gear)}/{GearCodex.Total}",
                $"적 {MonsterCodexLog.FoundCount(dev)}/{MonsterCodexRule.Total}",
                "기록",
            };
            var tabStyle = achievementTabButton.Get(button, s => s.fontSize = 15);
            for (int i = 0; i < AchievementTabCount; i++)
            {
                if (i > 0) GUILayout.Space(6f);
                string label = achievementTab == i ? $"<b><color=#ffd24d>{labels[i]}</color></b>" : labels[i]; // 고른 쪽은 금색 굵게 (▶는 칸에 넘쳐 뺌, 5칸)
                if (CuteButton.LayoutButton(label, tabStyle, GUILayout.Height(34f))) SelectAchievementTab(i);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        private void DrawGearRows(bool dev)
        {
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            var line = achievementNote.Get(small, s => { s.alignment = TextAnchor.UpperLeft; s.wordWrap = false; });
            long mask = SaveData.GearCodexMask(dev);
            foreach (EquipSlot slot in new[] { EquipSlot.Robe, EquipSlot.Staff, EquipSlot.Shoes })
            {
                GUILayout.Label($"<color=#ffd98a><b>{GearCodex.SlotHeader(mask, slot)}</b></color>", nameStyle, GUILayout.Height(GearRowHeight));
                foreach (var def in EquipmentBook.OfSlot(slot))
                {
                    bool has = GearCodex.Has(mask, (int)def.Id);
                    string mark = has ? "<color=#ffd24d>◆</color>" : "<color=#7a6f90>◇</color>";
                    string text = has ? $"<color=#fff3c4>{GearCodex.Line(mask, def)}</color>" : $"<color=#8d84a3>{GearCodex.UnseenLine}</color>";
                    GUILayout.Label($"   {mark} {text}", line, GUILayout.Height(GearRowHeight));
                }
            }
        }

        private void DrawMonsterRows(bool dev)
        {
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            var line = achievementNote.Get(small, s => { s.alignment = TextAnchor.UpperLeft; s.wordWrap = false; });
            foreach (int stage in MonsterCodexRule.Stages())
            {
                GUILayout.Label($"<color=#ffd98a><b>{MonsterCodexRule.StageHeader(stage, kind => MonsterCodexLog.Kills(kind, dev))}</b></color>", nameStyle, GUILayout.Height(MonsterRowHeight));
                foreach (var entry in MonsterCodexRule.All)
                {
                    if (entry.Stage != stage) continue;
                    int kills = MonsterCodexLog.Kills(entry.Kind, dev);
                    bool has = kills > 0;
                    string mark = has ? "<color=#ffd24d>◆</color>" : "<color=#7a6f90>◇</color>";
                    string text = has ? $"<color=#fff3c4>{MonsterCodexRule.NameLine(entry, kills)}</color>" : $"<color=#8d84a3>{MonsterCodexRule.UnseenLine}</color>";
                    GUILayout.Label($"   {mark} {text}", line, GUILayout.Height(MonsterRowHeight));
                    GUILayout.Label($"<color=#b9b0cc>        {MonsterCodexRule.DescriptionLine(entry, kills)}</color>", line, GUILayout.Height(MonsterRowHeight));
                }
            }
        }

        private void DrawRecordRows(bool dev)
        {
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            var line = achievementNote.Get(small, s => { s.alignment = TextAnchor.UpperLeft; s.wordWrap = false; });
            var valueStyle = recordValue.Get(small, s => { s.alignment = TextAnchor.MiddleRight; s.wordWrap = false; });
            foreach (var l in PlayRecordRule.Lines(stat => Achievements.Stat(stat, dev)))
            {
                if (l.Header)
                {
                    GUILayout.Label($"<color=#ffd98a><b>{l.Label}</b></color>", nameStyle, GUILayout.Height(RecordRowHeight));
                    continue;
                }
                GUILayout.BeginHorizontal(GUILayout.Height(RecordRowHeight));
                GUILayout.Label($"<color=#b9b0cc>   · {l.Label}</color>", line, GUILayout.Height(RecordRowHeight));
                GUILayout.Label($"<color=#fff3c4>{l.Value}</color>", valueStyle, GUILayout.Width(140f), GUILayout.Height(RecordRowHeight));
                GUILayout.Space(12f);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawEndingRows(bool dev)
        {
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            int mask = SaveData.EndingsMask(dev);
            foreach (var id in EndingRule.Listed())
            {
                bool seen = EndingRule.HasSeen(mask, id);
                string mark = seen ? "<color=#ffd24d>◆</color>" : "<color=#7a6f90>◇</color>";
                string text = seen ? $"<color=#fff3c4>{EndingRule.ListLine(mask, id)}</color>" : $"<color=#8d84a3>{EndingRule.UnseenLine}</color>";
                GUILayout.Label($"{mark} {text}", nameStyle, GUILayout.Height(EndingRowHeight));
            }
        }

        private void DrawAchievements(int pressed, bool dev)
        {
            DrawAchievementTabs(dev);
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            var note = achievementNote.Get(small, s => { s.alignment = TextAnchor.UpperLeft; s.wordWrap = false; }); // 한 줄 (줄 높이가 고정이라 넘쳐 겹치지 않게)
            var progress = achievementProgress.Get(small, s => s.alignment = TextAnchor.MiddleRight);
            int unlocked = Achievements.UnlockedCount(dev);
            if (RecordTab)
            {
                GUILayout.Label($"<color=#ffd98a><b>둘의 기록</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록)</size>", body);
                GUILayout.Label("업적과 같은 값이다. 판이 끝나도, 새 게임을 해도 남는다.", small);
            }
            else if (MonsterTab)
            {
                GUILayout.Label($"<color=#ffd98a><b>도감에 오른 적 {MonsterCodexLog.FoundCount(dev)}/{MonsterCodexRule.Total}</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록)</size>", body);
                GUILayout.Label(MonsterCodexRule.TopLine(kind => MonsterCodexLog.Kills(kind, dev)), small);
            }
            else if (GearTab)
            {
                long gear = SaveData.GearCodexMask(dev);
                GUILayout.Label($"<color=#ffd98a><b>껴 본 장비 {GearCodex.Count(gear)}/{GearCodex.Total}</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록)</size>", body);
                GUILayout.Label("마을 상점·쉼터 상인에서 사거나 보상으로 받은 장비를 껴 보면 오른다.", small);
            }
            else if (EndingsTab)
            {
                GUILayout.Label($"<color=#ffd98a><b>본 결말 {EndingRule.SeenCount(SaveData.EndingsMask(dev))}/{EndingRule.DistinctEndingCount}</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록 · 새 게임을 해도 남는다)</size>", body);
                GUILayout.Label("결말마다 다른 길이 있다. 어떤 길이었는지는 둘이 기억할 일.", small);
            }
            else
            {
                GUILayout.Label($"<color=#ffd98a><b>달성 {AchievementRule.Summary(unlocked)}</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록)</size>", body);
                GUILayout.Label(AchievementRule.RecordLine(Achievements.Stat(AchievementStat.Kills, dev), Achievements.Stat(AchievementStat.EliteKills, dev),
                    Achievements.Stat(AchievementStat.MidBossKills, dev), Achievements.Stat(AchievementStat.TreasureGoblins, dev),
                    Achievements.Stat(AchievementStat.SplitChoices, dev), Achievements.Stat(AchievementStat.SoulStones, dev)), small); // 누적 기록 (길면 두 줄로 접힘)
            }
            GUILayout.Space(4f);

            float viewHeight = 640f - 396f; // 창 높이는 고정 640 (낮은 화면은 창 전체를 줄인다, OnGUI의 fit). 위 업적·엔딩 칸 42
            float maxScroll = Mathf.Max(0f, AchievementListHeight - viewHeight);
            achievementScroll.y = Mathf.Min(achievementScroll.y, maxScroll); // ↑↓로 끝을 넘겨 내려가지 않게
            achievementScroll = GUILayout.BeginScrollView(achievementScroll, GUILayout.Height(viewHeight));
            if (EndingsTab) DrawEndingRows(dev);
            else if (GearTab) DrawGearRows(dev);
            else if (MonsterTab) DrawMonsterRows(dev);
            else if (RecordTab) DrawRecordRows(dev);
            else
            foreach (var def in AchievementRule.All)
            {
                bool has = Achievements.Has(def.Id, dev);
                string star = has ? "<color=#ffd24d>★</color>" : "<color=#7a6f90>☆</color>";
                string nameColor = has ? "#fff3c4" : "#b9b0cc";
                GUILayout.BeginHorizontal(GUILayout.Height(AchievementRowHeight - 6f));
                GUILayout.BeginVertical();
                GUILayout.Label($"{star} <color={nameColor}><b>{def.Name}</b></color>", nameStyle, GUILayout.Height(22f));
                GUILayout.Label(def.Description, note);
                GUILayout.EndVertical();
                GUILayout.Label(AchievementRule.Progress(def, Achievements.Stat(def.Stat, dev), has), progress, GUILayout.Width(90f), GUILayout.Height(AchievementRowHeight - 6f));
                GUILayout.EndHorizontal();
                GUILayout.Space(6f);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(6f);
            bool back = CuteButton.LayoutButton("돌아가기 (Esc)", button, GUILayout.Height(40f));
            if (keyboardUsed && towerSelection == 0) CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            if (back || pressed == 0) CloseSub();
        }
    }
}
