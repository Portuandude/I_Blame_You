namespace IBlameYou.Systems
{
    // 영혼석 모양 (2026-11-24 사람 결정 D4·G2): 담긴 양에 따라 색이 다르다 — 흰 1 · 파랑 5 · 빨강 10 · 황금 50.
    // 죽은 적의 머리 쪽에서 나타난다 (골드는 바닥, Core/RunGold). 그림은 아직 반짝임 그림을 색만 바꿔 쓴다 (정식 그림은 아트 사람 확인 뒤).
    public enum SoulStoneTier { White, Blue, Red, Gold }

    public static class SoulStoneRule
    {
        public static readonly int[] Values = { 50, 10, 5, 1 }; // 큰 것부터 (Gold, Red, Blue, White)
        public const int MaxStones = 12;                        // 한 번에 보이는 돌 수 상한 (넘친 몫은 안 보일 뿐 영혼석은 그대로 쌓인다)

        public static int ValueOf(SoulStoneTier tier)
        {
            switch (tier)
            {
                case SoulStoneTier.Gold: return 50;
                case SoulStoneTier.Red: return 10;
                case SoulStoneTier.Blue: return 5;
                default: return 1;
            }
        }

        public static SoulStoneTier TierOf(int value)
        {
            if (value >= 50) return SoulStoneTier.Gold;
            if (value >= 10) return SoulStoneTier.Red;
            if (value >= 5) return SoulStoneTier.Blue;
            return SoulStoneTier.White;
        }

        // amount를 돌 여러 개로 (큰 단위부터). 예: 16 = 빨강 1 + 파랑 1 + 흰 1. 0 이하면 빈 배열.
        public static SoulStoneTier[] Split(int amount)
        {
            var list = new System.Collections.Generic.List<SoulStoneTier>();
            foreach (int v in Values)
                while (amount >= v && list.Count < MaxStones)
                {
                    list.Add(TierOf(v));
                    amount -= v;
                }
            return list.ToArray();
        }

        // 색 (0~1 RGB). 흰 · 파랑 · 빨강 · 황금
        public static void Color(SoulStoneTier tier, out float r, out float g, out float b)
        {
            switch (tier)
            {
                case SoulStoneTier.Blue: r = 0.45f; g = 0.7f; b = 1f; break;
                case SoulStoneTier.Red: r = 1f; g = 0.38f; b = 0.42f; break;
                case SoulStoneTier.Gold: r = 1f; g = 0.84f; b = 0.3f; break;
                default: r = 0.95f; g = 0.95f; b = 1f; break;
            }
        }

        // 크기 배율: 큰 단위일수록 조금 크게
        public static float Scale(SoulStoneTier tier) => 0.36f + 0.06f * (int)tier;
    }
}
