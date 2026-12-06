using System;

namespace IBlameYou.Systems
{
    // 상성 금고 퍼즐 규칙 (2026-12-06, 순수 C#, EditMode 테스트 대상). 속성은 Element 순서의 정수: 0 불, 1 물, 2 바람, 3 땅, 4 무.
    // 상성(ElementAffinity, 2026-10-16 확정): 물 > 불 > 무 > 바람 > 땅 > 물. 문에 보이는 속성 X를 여는 것은 X를 이기는 속성.
    // 봉인문은 투사체 마법(불·물·바람)으로만 맞히므로, 보이는 속성은 여는 속성이 불·물·바람인 것만 고른다:
    // 불(→ 물로 연다) · 무(→ 불) · 땅(→ 바람).
    public static class CounterPuzzleRules
    {
        public const int Fire = 0, Water = 1, Wind = 2, Earth = 3, Neutral = 4;
        public static readonly int[] ShownPool = { Fire, Neutral, Earth };
        public const int Steps = 2;
        public const int HintAfterWrong = 3; // 한 단계에서 틀린 속성 마법을 이만큼 맞히면 벽화의 답 문양이 깜빡인다 (스테이지 1·2)
        public const int HintStageStart = 3; // 이 스테이지부터 힌트가 늦게 나온다 (가안, 2026-12-06 — 뒤 스테이지 퍼즐은 조금 더 어렵게)

        // 그 스테이지에서 힌트가 나올 때까지 틀릴 수 있는 횟수: 1·2 = 3, 3 = 4, 4 = 5, 5 이상 = 6.
        public static int HintAfterWrongFor(int stage) =>
            stage < HintStageStart ? HintAfterWrong : HintAfterWrong + Math.Min(3, stage - HintStageStart + 1);

        // shown을 이기는 속성.
        public static int Counter(int shown)
        {
            switch (shown)
            {
                case Fire: return Water;
                case Neutral: return Fire;
                case Wind: return Neutral;
                case Earth: return Wind;
                default: return Earth; // 물
            }
        }

        // 문에 보일 서로 다른 두 속성 (아래 문양부터 순서대로 연다).
        public static int[] PickShown(Random rng)
        {
            int a = rng.Next(ShownPool.Length);
            int b = (a + 1 + rng.Next(ShownPool.Length - 1)) % ShownPool.Length;
            return new[] { ShownPool[a], ShownPool[b] };
        }

        // 벽화 고리 순서 (시계 방향, 화살 = 이김): 물 → 불 → 무 → 바람 → 땅 → 물.
        public static readonly int[] Ring = { Water, Fire, Neutral, Wind, Earth };

        // 고리 위 자리 (0~4) → 각도(도, 위가 90, 시계 방향).
        public static float RingAngle(int slot) => 90f - 72f * slot;

        public static int RingSlot(int element) => Array.IndexOf(Ring, element);
    }
}
