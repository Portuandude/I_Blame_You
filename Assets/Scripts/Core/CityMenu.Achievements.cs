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
    public partial class CityMenu
    {
        private const float AchievementRowHeight = 52f;
        private const float EndingRowHeight = 30f;
        private bool achievementsOpen;
        private bool endingsTab; // 업적 창의 "엔딩 목록" 쪽
        private int pendingEndingsTab = -1; // 바꿀 쪽 (0 업적 · 1 엔딩). 그리기가 끝난 뒤 바꾼다 (같은 이벤트 안에서 줄 수가 바뀌면 IMGUI 레이아웃이 어긋남)
        private Vector2 achievementScroll;
        private readonly DerivedStyle achievementName = new DerivedStyle();
        private readonly DerivedStyle achievementNote = new DerivedStyle();
        private readonly DerivedStyle achievementProgress = new DerivedStyle();

        private void OpenAchievements()
        {
            towerOpen = false;
            academyOpen = false;
            achievementsOpen = true;
            endingsTab = false;
            pendingEndingsTab = -1;
            towerSelection = 0;
            achievementScroll = Vector2.zero;
            Achievements.SyncSaved();
        }

        // 업적 ↔ 엔딩 목록 (←→·Tab·위 칸 누르기). 여기서는 적어 두기만 하고 OnGUI 끝의 ApplyPendingEndingsTab이 바꾼다.
        private void ToggleEndingsTab(bool endings)
        {
            pendingEndingsTab = endings ? 1 : 0;
        }

        private void ApplyPendingEndingsTab()
        {
            if (pendingEndingsTab < 0) return;
            bool endings = pendingEndingsTab == 1;
            pendingEndingsTab = -1;
            if (!achievementsOpen || endingsTab == endings) return;
            endingsTab = endings;
            achievementScroll = Vector2.zero;
            GameAudio.PlaySfx("UiClick", 0.45f, 0.04f);
        }

        private float AchievementListHeight => endingsTab ? EndingRule.DistinctEndingCount * EndingRowHeight : AchievementRule.Count * AchievementRowHeight;
        private float AchievementScrollStep => endingsTab ? EndingRowHeight * 2f : AchievementRowHeight;

        private void DrawAchievementTabs(bool dev)
        {
            int seen = EndingRule.SeenCount(SaveData.EndingsMask(dev));
            GUILayout.BeginHorizontal();
            string left = endingsTab ? "업적" : "<b>▶ 업적</b>";
            string right = endingsTab ? $"<b>▶ 엔딩 목록 {seen}/{EndingRule.DistinctEndingCount}</b>" : $"엔딩 목록 {seen}/{EndingRule.DistinctEndingCount}";
            if (CuteButton.LayoutButton(left, button, GUILayout.Height(34f))) ToggleEndingsTab(false);
            GUILayout.Space(8f);
            if (CuteButton.LayoutButton(right, button, GUILayout.Height(34f))) ToggleEndingsTab(true);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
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
            if (endingsTab)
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
            if (endingsTab) DrawEndingRows(dev);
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
