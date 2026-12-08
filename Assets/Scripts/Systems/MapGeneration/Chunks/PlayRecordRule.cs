using System;
using System.Collections.Generic;
using System.Globalization;

namespace IBlameYou.Systems
{
    // 도시 업적 창 다섯째 쪽 "기록" (2026-12-06 자동 개발, I4 업적 곁가지 — 글 가안).
    // 업적이 이미 세는 누적 값(AchievementStat)을 묶음별로 보여 준다. 새로 세는 값은 없다.
    // 숨은 능력치(인과율·선악도·부활 횟수)는 보이지 않는다 (2026-11-24 사람 결정 "숫자도 힌트도 없다").
    public struct PlayRecordLine
    {
        public bool Header;  // 묶음 머리줄 (Value 없음)
        public string Label;
        public string Value;
    }

    public static class PlayRecordRule
    {
        private static readonly string[] Groups = { "싸움", "탐험", "한 판 최고", "모은 것" };

        // 묶음 번호, 값, 이름 (화면 순서)
        private static readonly int[] GroupOf = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 3, 3, 3 };
        private static readonly AchievementStat[] Stats =
        {
            AchievementStat.Kills, AchievementStat.EliteKills, AchievementStat.MidBossKills, AchievementStat.TreasureGoblins,
            AchievementStat.BombsDefused, AchievementStat.NetEscapes,
            AchievementStat.ShamanDrumsStopped, AchievementStat.BurrowsFlushed, AchievementStat.AffixElitesKilled, // 2026-12-07
            AchievementStat.FlawlessClears, AchievementStat.TrapCrushes, AchievementStat.ArrowsParried, AchievementStat.TrapsTamed, // 2026-12-08
            AchievementStat.BountiesClaimed, AchievementStat.ElementReactions, // 2026-12-09
            AchievementStat.StageCleared, AchievementStat.PuzzlesSolved, AchievementStat.CursedChests, AchievementStat.Ambushes, AchievementStat.TwinCrystals, AchievementStat.BloodOfferings, AchievementStat.ChallengesWon, AchievementStat.WishesMade,
            AchievementStat.RunGold, AchievementStat.Level,
            AchievementStat.SoulStones, AchievementStat.Choices, AchievementStat.SplitChoices,
        };
        private static readonly string[] Labels =
        {
            "쓰러뜨린 적", "쓰러뜨린 정예", "쓰러뜨린 중간보스", "잡은 보물 고블린",
            "물로 끈 폭탄 도화선", "빠져나온 코볼트 그물",
            "불로 멎게 한 주술사 북", "물로 끌어낸 땅굴 코볼트", "쓰러뜨린 변이 정예",
            "피해 없이 돌파한 구역", "종유석·통나무로 쓰러뜨린 적", "쳐낸 화살·그물", "끄고 막은 함정",
            "제때 쓰러뜨린 현상금 표적", "터뜨린 속성 반응",
            "가장 멀리 돌파한 곳", "푼 퍼즐 방", "이긴 저주 상자", "돌파한 매복 방", "공명시킨 쌍둥이 수정", "피의 제단에 바친 피", "이긴 도전 석판 싸움", "소원 우물에 빈 소원",
            "모은 골드", "오른 레벨",
            "쌓은 영혼석", "둘이 끝까지 고른 선택지", "그중 룰렛이 정한 것",
        };

        public static int StatCount => Stats.Length;
        public static int GroupCount => Groups.Length;
        public static int LineCount => Stats.Length + Groups.Length;

        public static AchievementStat StatAt(int i) => Stats[i];

        public static string Value(AchievementStat stat, int value)
        {
            if (value < 0) value = 0;
            switch (stat)
            {
                case AchievementStat.StageCleared: return value <= 0 ? "아직 없음" : $"스테이지 {value}";
                case AchievementStat.RunGold: return Number(value) + " G";
                case AchievementStat.Level: return value <= 0 ? "-" : $"Lv {value}";
                case AchievementStat.SoulStones: return Number(value) + "개";
                default: return Number(value);
            }
        }

        public static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        // 화면에 그릴 줄 (머리줄 포함). stat: 그 값의 누적 기록 (모드별은 부르는 쪽이 고른다).
        public static List<PlayRecordLine> Lines(Func<AchievementStat, int> stat)
        {
            var lines = new List<PlayRecordLine>(LineCount);
            int group = -1;
            for (int i = 0; i < Stats.Length; i++)
            {
                if (GroupOf[i] != group)
                {
                    group = GroupOf[i];
                    lines.Add(new PlayRecordLine { Header = true, Label = Groups[group] });
                }
                lines.Add(new PlayRecordLine { Label = Labels[i], Value = Value(Stats[i], stat != null ? stat(Stats[i]) : 0) });
            }
            return lines;
        }
    }
}
