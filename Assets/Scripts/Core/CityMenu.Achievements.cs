using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUILayout = IBlameYou.Net.NetGUILayout;

namespace IBlameYou.Core
{
    // 도시 메뉴 "업적" 창 (2026-12-06, 사람 결정 I4 업적 — 목록은 가안 Chunks/AchievementRule).
    // 줄마다 달성 여부(금별/빈 별)·이름·설명·진행(37/100). 목록은 스크롤(마우스 휠·↑↓), 돌아가기 하나.
    public partial class CityMenu
    {
        private const float AchievementRowHeight = 52f;
        private bool achievementsOpen;
        private Vector2 achievementScroll;
        private readonly DerivedStyle achievementName = new DerivedStyle();
        private readonly DerivedStyle achievementNote = new DerivedStyle();
        private readonly DerivedStyle achievementProgress = new DerivedStyle();

        private void OpenAchievements()
        {
            towerOpen = false;
            academyOpen = false;
            achievementsOpen = true;
            towerSelection = 0;
            achievementScroll = Vector2.zero;
            Achievements.SyncSaved();
        }

        private void DrawAchievements(int pressed, bool dev)
        {
            var nameStyle = achievementName.Get(body, s => { s.alignment = TextAnchor.MiddleLeft; s.wordWrap = false; });
            var note = achievementNote.Get(small, s => { s.alignment = TextAnchor.UpperLeft; s.wordWrap = false; }); // 한 줄 (줄 높이가 고정이라 넘쳐 겹치지 않게)
            var progress = achievementProgress.Get(small, s => s.alignment = TextAnchor.MiddleRight);
            int unlocked = Achievements.UnlockedCount(dev);
            GUILayout.Label($"<color=#ffd98a><b>달성 {AchievementRule.Summary(unlocked)}</b></color>  <size=12>({(dev ? "개발자 모드" : "일반 모드")} 기록)</size>", body);
            GUILayout.Label(AchievementRule.RecordLine(Achievements.Stat(AchievementStat.Kills, dev), Achievements.Stat(AchievementStat.EliteKills, dev),
                Achievements.Stat(AchievementStat.MidBossKills, dev), Achievements.Stat(AchievementStat.TreasureGoblins, dev),
                Achievements.Stat(AchievementStat.SplitChoices, dev), Achievements.Stat(AchievementStat.SoulStones, dev)), small); // 누적 기록 (길면 두 줄로 접힘)
            GUILayout.Space(4f);

            float viewHeight = 640f - 354f; // 창 높이는 고정 640 (낮은 화면은 창 전체를 줄인다, OnGUI의 fit)
            float maxScroll = Mathf.Max(0f, AchievementRule.Count * AchievementRowHeight - viewHeight);
            achievementScroll.y = Mathf.Min(achievementScroll.y, maxScroll); // ↑↓로 끝을 넘겨 내려가지 않게
            achievementScroll = GUILayout.BeginScrollView(achievementScroll, GUILayout.Height(viewHeight));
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
