namespace IBlameYou.Systems
{
    // 되밀리는 바람 상자 (가안, 2026-12-07 자동 개발): 스테이지 3부터 바람 상자 퍼즐의 상자가, 디딤 자리에 닿기 전에 바람이 끊기면
    // 처음 자리 쪽으로 한 칸씩 되밀린다 (마지막으로 민 뒤 DriftSeconds마다). 디딤 자리에 닿은 상자는 그대로 있다.
    // 등불(LanternFadeRule)·상성 금고·정령처럼 뒤 스테이지 퍼즐을 조금 서두르게 하는 장치. 끝나기 WarnSeconds 전부터 문양이 깜빡인다.
    // 스테이지 1·2는 그대로. 사람 확인 전 가안이라 Seconds를 0으로 두면 꺼진다.
    public static class WindBoxDriftRule
    {
        public const int FirstStage = 3;
        public const float WarnSeconds = 1.5f;
        private static readonly float[] Seconds = { 7f, 6f, 5f }; // 스테이지 3 · 4 · 5 (5 이상은 마지막 값)

        public static float DriftSeconds(int stage)
        {
            if (stage < FirstStage || !DraftFeatures.On(DraftFeature.WindBoxDrift)) return 0f;
            int i = stage - FirstStage;
            return Seconds[i < Seconds.Length ? i : Seconds.Length - 1];
        }

        // 마지막으로 민 뒤 idle초가 지났을 때 한 칸 되밀릴 차례인지. 처음 자리에 있거나 디딤 자리면 아니다.
        public static bool ShouldDrift(float driftSeconds, int column, int home, bool onStep, float idle) =>
            driftSeconds > 0f && !onStep && column != home && idle >= driftSeconds;

        public static bool Warning(float driftSeconds, int column, int home, bool onStep, float idle) =>
            driftSeconds > 0f && !onStep && column != home && idle >= driftSeconds - WarnSeconds && idle < driftSeconds;

        // 되밀리는 방향 (처음 자리 쪽)
        public static int DirectionHome(int column, int home) => home > column ? 1 : home < column ? -1 : 0;
    }
}
