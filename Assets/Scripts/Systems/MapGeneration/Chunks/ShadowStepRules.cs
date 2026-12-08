using System;

namespace IBlameYou.Systems
{
    // 퍼즐 방 "숨은 발판" (2026-12-08 자동 개발 가안, 순수 C#, EditMode 테스트 대상. Docs/PuzzleRoomDesign.md 2절 7번).
    // 어두운 방 한쪽 높은 선반(서는 칸 = 바닥 + LedgeRise) 위에 유물 상자가 보인다. 그리로 오르는 계단 발판 셋은 보이지 않는다.
    // B의 마법(투사체)이 가까이 지나가면 그 둘레 발판이 잠깐 빛나 드러난다 (불은 더 넓고 오래 — 빛). 밟고 있는 발판도 희미하게 보인다.
    // → B가 어둠을 비추고, A가 드러난 발판을 기억해 오르는 협동 퍼즐. 발판은 늘 밟히므로 기억만 하면 어둠 속에서도 오를 수 있다.
    // 선반과 마지막 발판 둘레는 마력 안개라 순간이동·대시로 건너뛰지 못한다. 선반에 오르면 푼 것으로 친다.
    public static class ShadowStepRules
    {
        public const int StepCount = 3;
        public const int StepWidth = 3;
        public const int StepRise = 2;      // 발판마다 서는 칸 +2 (걷기 점프 약 2.45칸 안)
        public const int LedgeRise = 8;     // 선반 서는 칸 = 바닥 + 8 (마지막 발판 + 2)
        public const int LedgeWidth = 6;
        public const int LedgeRightX0 = 24; // 오른쪽 선반의 왼쪽 열 (왼쪽 선반은 좌우 거울 자리)
        public const int LastStepRightX0 = 20; // 마지막 발판은 늘 선반 바로 앞 (사이 한 칸)
        public const int WardMargin = 1;    // 마력 안개: 마지막 발판 왼쪽 한 칸 ~ 선반 오른쪽 한 칸

        // 발판 모양 둘 (오른쪽 선반 기준 왼쪽 열, 아래 발판부터): 오른쪽으로 오르는 계단 / 지그재그
        private static readonly int[][] Patterns =
        {
            new[] { 13, 17, LastStepRightX0 },
            new[] { 19, 15, LastStepRightX0 },
        };

        public static int PatternCount => Patterns.Length;

        // i번째 발판 왼쪽 열 (오른쪽 선반이 아니면 좌우 거울). width = 방 폭.
        public static int StepX0(int pattern, int i, bool right, int width)
        {
            int x = Patterns[Math.Abs(pattern) % Patterns.Length][i];
            return right ? x : width - x - StepWidth;
        }

        public static int LedgeX0(bool right, int width) => right ? LedgeRightX0 : width - LedgeRightX0 - LedgeWidth;

        public static int StepRow(int ground, int i) => ground + StepRise * (i + 1); // 서는 칸

        // 드러나는 반경·시간: 마법이 지나가면. 불은 빛이라 더 넓고 오래.
        public const float RevealRadius = 2.6f;
        public const float FireRevealRadius = 4f;
        public const float RevealSeconds = 2.5f;
        public const float FireRevealSeconds = 4f;
        public const float FadeSeconds = 0.6f; // 마지막 이만큼 동안 흐려진다
        public const float HiddenAlpha = 0.04f; // 안 보일 때도 아주 희미하게 (눈 좋은 사람만)
        public const float StandAlpha = 0.35f;  // 위에 서 있는 동안

        public static float RadiusFor(bool fire) => fire ? FireRevealRadius : RevealRadius;
        public static float SecondsFor(bool fire) => fire ? FireRevealSeconds : RevealSeconds;

        // 드러난 뒤 지난 시간 → 보이는 정도 (0 = 숨음, 1 = 다 보임). seconds: 이번에 드러난 길이.
        public static float Alpha(float sinceReveal, float seconds, bool standing)
        {
            float shown = HiddenAlpha;
            if (sinceReveal >= 0f && sinceReveal < seconds)
            {
                float left = seconds - sinceReveal;
                shown = left >= FadeSeconds ? 1f : Math.Max(HiddenAlpha, left / FadeSeconds);
            }
            return standing ? Math.Max(shown, StandAlpha) : shown;
        }
    }
}
