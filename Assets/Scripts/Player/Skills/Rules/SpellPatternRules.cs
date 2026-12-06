using System;
using System.Collections.Generic;

namespace IBlameYou.Player
{
    // 벨(P2) 마법 발동 = 왼손 W/A/S/D 패턴 입력 → (단계에 따라) 오른손 마우스 한붓그리기 (2026-12-02 사람 결정, Docs/TwoPlayerControls.md).
    //   "벨은 wasd 랜덤 조작으로 기본 마법은 패턴 4개, 중급 마법은 패턴 4개 + 마우스 한붓그리기 쉬움,
    //    대마법은 패턴 8개 + 마우스 한붓그리기 중급, (극대마법은) 패턴 12개 + 마우스 한붓그리기 고급"
    // 마법 단계(랭크)는 같은 속성 안 마나 코스트 순위: 0 기본 · 1 중급 · 2 대마법 · 3 극대마법 (지금 속성마다 마법이 3개라 극대마법은 빈 칸).
    // 순수 C#, EditMode 테스트 대상.
    public enum PatternKey { Up = 0, Left = 1, Down = 2, Right = 3 } // W · A · S · D

    public static class SpellPatternRules
    {
        public const int RankCount = 4;
        private static readonly int[] PatternLength = { 4, 4, 8, 12 };
        private static readonly int[] CircleTier = { -1, 0, 1, 2 }; // 마법진 단계 (MagicCircleRules: 0 쉬움 · 1 중급 · 2 고급), -1 = 없음
        private static readonly string[] RankNames = { "기본", "중급", "대마법", "극대마법" };

        public const float SecondsPerKey = 0.55f;  // 패턴 제한 시간 = 기본 + 키마다
        public const float BaseSeconds = 1.2f;
        public const float MistakePenalty = 0.1f;  // 틀린 키 하나마다 위력 -10%
        public const float MinPower = 0.5f;

        public static int ClampRank(int rank) => rank < 0 ? 0 : rank >= RankCount ? RankCount - 1 : rank;

        // 같은 속성 안에서 더 싼 마법 수 = 랭크
        public static int RankFor(float cost, IList<float> costs)
        {
            int rank = 0;
            if (costs != null)
                foreach (float c in costs)
                    if (c < cost) rank++;
            return ClampRank(rank);
        }

        public static int LengthOf(int rank) => PatternLength[ClampRank(rank)];
        public static string RankName(int rank) => RankNames[ClampRank(rank)];
        public static bool UsesCircle(int rank) => CircleTier[ClampRank(rank)] >= 0;

        // 마법진 단계. 순풍이면 한 단계 쉬워진다 (쉬움 아래로는 안 내려가고, 마법진을 없애지는 않는다). 마법진이 없으면 -1.
        public static int CircleTierOf(int rank, bool tailwind = false)
        {
            int tier = CircleTier[ClampRank(rank)];
            if (tier < 0) return -1;
            return tailwind ? Math.Max(0, tier - 1) : tier;
        }

        public static float TimeLimitOf(int length) => BaseSeconds + SecondsPerKey * Math.Max(0, length);

        // 틀린 키를 이만큼 넘게 누르면 실패 (마나만 날림): 4개는 1번까지, 8개는 2번, 12개는 3번까지 봐준다
        public static int AllowedMistakes(int length) => Math.Max(1, length / 4);

        public static bool FailedBy(int mistakes, int length) => mistakes > AllowedMistakes(length);

        // 패턴만 끝낸 위력 배율 (마법진이 있으면 거기에 마법진 배율을 곱한다)
        public static float PowerOf(int mistakes) => Math.Max(MinPower, 1f - MistakePenalty * Math.Max(0, mistakes));

        // 무작위 패턴. 같은 키가 세 번 잇따르지 않게 (눈으로 세기 어렵다).
        public static PatternKey[] Generate(int length, Random rng)
        {
            var keys = new PatternKey[Math.Max(0, length)];
            for (int i = 0; i < keys.Length; i++)
            {
                PatternKey k;
                do k = (PatternKey)rng.Next(4);
                while (i >= 2 && keys[i - 1] == k && keys[i - 2] == k);
                keys[i] = k;
            }
            return keys;
        }

        public static string Glyph(PatternKey key)
        {
            switch (key)
            {
                case PatternKey.Up: return "W";
                case PatternKey.Left: return "A";
                case PatternKey.Down: return "S";
                default: return "D";
            }
        }
    }

    // 패턴 하나를 입력하는 상태 (SpellCaster가 들고 있고, HUD가 그린다)
    public sealed class PatternState
    {
        public PatternKey[] Keys { get; private set; } = new PatternKey[0];
        public int Index { get; private set; }
        public int Mistakes { get; private set; }
        public float TimeLimit { get; private set; }
        public float TimeLeft { get; private set; }
        public bool Done => Keys.Length > 0 && Index >= Keys.Length;
        public bool Failed => SpellPatternRules.FailedBy(Mistakes, Keys.Length);
        public bool TimedOut => TimeLeft <= 0f && !Done;
        public float LastMistakeAt { get; private set; } = -10f; // HUD 흔들림
        public float LastHitAt { get; private set; } = -10f;

        public void Begin(PatternKey[] keys)
        {
            Keys = keys ?? new PatternKey[0];
            Index = 0;
            Mistakes = 0;
            TimeLimit = TimeLeft = SpellPatternRules.TimeLimitOf(Keys.Length);
            LastMistakeAt = LastHitAt = -10f;
        }

        public void Tick(float dt) { if (!Done) TimeLeft -= dt; }

        // 누른 키 하나. 맞으면 다음 칸, 틀리면 그 칸에 머물고 틀린 수 +1. 돌려주는 값: 맞았는지
        public bool Press(PatternKey key, float now)
        {
            if (Done || Failed) return false;
            if (Keys[Index] == key)
            {
                Index++;
                LastHitAt = now;
                return true;
            }
            Mistakes++;
            LastMistakeAt = now;
            return false;
        }
    }
}
