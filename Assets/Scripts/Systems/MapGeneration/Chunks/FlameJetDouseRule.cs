namespace IBlameYou.Systems
{
    // 물 마법으로 불 분출구 끄기 (2026-12-08 자동 개발 가안): B의 물 마법이 분출구(불기둥 자리)를 지나가면 불이 바로 꺼지고
    // DouseSeconds 동안 젖어서 다시 뿜지 않는다. 젖은 동안 다시 맞히면 시간이 처음부터. 함정 방을 둘이 같이 넘는 손발 맞추기.
    // 마른 뒤에는 쉬는 시간 절반(ResumeIdleFraction)부터 다시 세어, 바로 불을 뿜지 않는다.
    // 이 어셈블리는 속성 enum을 모르므로 "물이냐"만 받는다. 가안 켜기·끄기(DraftFeature.FlameDouse)로 끌 수 있다.
    public static class FlameJetDouseRule
    {
        public const float DouseSeconds = 4f;
        public const float ResumeIdleFraction = 0.5f;

        public static bool Douses(bool water) => water && DraftFeatures.On(DraftFeature.FlameDouse);

        public static bool Soaked(float soakedUntil, float now) => now < soakedUntil;

        // 젖은 동안 쉬는 시간 타이머가 넘지 못하는 값 (그만큼에서 멈춰 있다가 마르면 거기서 다시 센다)
        public static float HeldIdleTimer(float timer, float idleTime) =>
            timer < idleTime * ResumeIdleFraction ? timer : idleTime * ResumeIdleFraction;
    }
}
