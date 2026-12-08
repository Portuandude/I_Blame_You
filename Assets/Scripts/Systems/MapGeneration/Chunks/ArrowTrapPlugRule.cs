namespace IBlameYou.Systems
{
    // 땅 마법으로 화살 발사대 막기 (2026-12-08 자동 개발 가안): B의 땅 마법이 발사대 앞을 지나가면 흙으로 구멍이 막혀
    // PlugSeconds 동안 쏘지 않는다 (예고 중이면 바로 멈춤). 막힌 동안 다시 맞히면 시간이 처음부터. 뚫리면 예고부터 다시 센다.
    // 물로 불 분출구 끄기(FlameJetDouseRule)와 같은 "B의 속성 마법으로 함정 다루기". 가안 켜기·끄기(DraftFeature.PlugArrowTrap).
    public static class ArrowTrapPlugRule
    {
        public const float PlugSeconds = 5f;
        public const float ZoneReach = 1.6f;   // 발사대 칸 가운데에서 앞으로 이만큼까지 (벽 면 밖 약 1.1칸)
        public const float ZoneHeight = 1.2f;

        public static bool Plugs(bool earth) => earth && DraftFeatures.On(DraftFeature.PlugArrowTrap);

        public static bool Plugged(float pluggedUntil, float now) => now < pluggedUntil;
    }
}
