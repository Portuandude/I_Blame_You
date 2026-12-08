namespace IBlameYou.Systems
{
    // 꺼지는 등불 (가안, 2026-12-06 자동 개발): 스테이지 3부터 등불 순서·거울 룬 퍼즐의 켜진 등불이 시간이 지나면 모두 꺼진다.
    // 첫 등불을 켠 때부터 잰다. 다 켜기 전에 시간이 다 되면 처음부터 (틀린 등불을 켠 것과 같은 꺼짐).
    // 스테이지 1·2는 그대로(시간 제한 없음). 뒤 스테이지일수록 짧다. 끝나기 WarnSeconds 전부터 초마다 똑딱 소리.
    // 플레이어가 퍼즐 방 밖에 있는 동안은 시간이 멈춘다 (PausedStart).
    // 사람 확인 전 가안이라 Seconds를 0으로 두면 꺼진다 (FirstStage를 크게 해도 됨).
    public static class LanternFadeRule
    {
        public const int FirstStage = 3;
        public const float WarnSeconds = 4f;
        private static readonly float[] Seconds = { 20f, 17f, 15f }; // 스테이지 3 · 4 · 5 (5 이상은 마지막 값)

        // 이 스테이지의 꺼지는 시간. 0 = 꺼지지 않음.
        public static float FadeSeconds(int stage)
        {
            if (stage < FirstStage) return 0f;
            int i = stage - FirstStage;
            return Seconds[i < Seconds.Length ? i : Seconds.Length - 1];
        }

        // 첫 등불을 켠 뒤 elapsed초가 지났을 때 모두 꺼야 하나.
        public static bool ShouldFade(float fadeSeconds, int litCount, bool solved, float elapsed) =>
            fadeSeconds > 0f && !solved && litCount > 0 && elapsed >= fadeSeconds;

        // 플레이어가 퍼즐 방 밖에 있으면 시간을 멈춘다: 잰 시작 시각을 이번 프레임만큼 뒤로 민다.
        // 켠 등불이 없거나 이미 풀었으면 그대로.
        public static float PausedStart(float firstLitAt, float deltaTime, bool playerInRoom, int litCount, bool solved) =>
            playerInRoom || solved || litCount <= 0 ? firstLitAt : firstLitAt + deltaTime;

        // 경고 똑딱 몇 번째인지 (경고 구간 밖이면 -1). 같은 값이 나오는 동안은 한 번만 소리 낸다.
        public static int WarnTick(float fadeSeconds, int litCount, bool solved, float elapsed)
        {
            if (fadeSeconds <= 0f || solved || litCount <= 0) return -1;
            float left = fadeSeconds - elapsed;
            if (left > WarnSeconds || left <= 0f) return -1;
            return (int)(WarnSeconds - left);
        }
    }
}
