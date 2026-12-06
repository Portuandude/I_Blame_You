namespace IBlameYou.Systems
{
    // 걸어 다니는 쉼터 (2026-11-24 사람 결정 C2: 스테이지 사이 짧은 쉼터 — 회복 샘·떠돌이 상인·다음 스테이지 문, 3~5분 안에 지나감).
    // 도시 광장(CityPlazaRule)보다 짧은 한 화면 반 방: 왼쪽 샘 · 가운데 상인 · 오른쪽 끝 다음 스테이지 문.
    // 샘 앞 W = 한 모금(쉼터마다 RestRule.SpringUses번), 상인 앞 W = 쉼터 창(상인 진열·샘·다음·저장), 문 앞 W = 다음 스테이지.
    public enum RestAreaSpot { None = -1, Spring = 0, Merchant = 1, Door = 2 }

    public static class RestAreaRule
    {
        public const int Cols = 36;
        public const int FloorTop = 4;
        public const int WallWidth = 2;
        public const float ViewHeight = 14f;
        public const float InteractHalfWidth = 1.4f;
        public const int SpotCount = 3;

        // 도시 광장과 다른 먼 자리 (둘이 같이 있을 일은 없지만 섞여 보이지 않게)
        public const float OriginX = -600f;
        public const float OriginY = -320f;

        public static float SpotX(RestAreaSpot spot)
        {
            switch (spot)
            {
                case RestAreaSpot.Spring: return 9f;
                case RestAreaSpot.Merchant: return 19f;
                case RestAreaSpot.Door: return Cols - WallWidth - 3f;
                default: return -100f;
            }
        }

        public static float[] SpotXs()
        {
            var xs = new float[SpotCount];
            for (int i = 0; i < SpotCount; i++) xs[i] = SpotX((RestAreaSpot)i);
            return xs;
        }

        public static RestAreaSpot SpotAt(float localX) => (RestAreaSpot)HubRoomRule.SpotAt(localX, SpotXs(), InteractHalfWidth);

        public static string Prompt(RestAreaSpot spot)
        {
            switch (spot)
            {
                case RestAreaSpot.Spring: return "[W] 샘";
                case RestAreaSpot.Merchant: return "[W] 상인";
                case RestAreaSpot.Door: return "[W] 다음 스테이지";
                default: return "";
            }
        }

        // 왼쪽 벽 가까이에서 걸어 들어온다 (샘 앞이 아니게)
        public static float StartX => WallWidth + 2.5f;

        public const string Hint = "A: 걸어서 W — 샘(체력)·상인(장비)·오른쪽 문(다음 스테이지) · Esc 쉼터 창(저장하고 시작 화면)";
    }
}
