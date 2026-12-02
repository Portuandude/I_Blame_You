using System;

namespace IBlameYou.Player
{
    // 아루(P1) 근접 베기·마우스 대시 수치 (2026-12-02 사람 결정 "아루는 이동 + 근접 베기 + 마우스 대시", Docs/TwoPlayerControls.md).
    // 순수 C#, EditMode 테스트 대상.
    public static class AruActionRules
    {
        // ---- 근접 베기 ----
        public const float MeleeCooldown = 0.38f;   // 초당 약 2.6번
        public const float MeleeMultiplier = 0.8f;  // 물리 공격력 × (벨 마법보다 약하게, 마나는 들지 않음)
        public const float MeleeReach = 0.95f;      // 캐릭터 앞 판정 원 중심까지
        public const float MeleeRadius = 0.85f;
        public const float MeleeManaGain = 3f;      // 한 번 휘둘러 하나라도 맞히면 공용 마나 + (벨의 마법 연료)

        public static bool MeleeReady(float now, float lastSwing) => now - lastSwing >= MeleeCooldown;

        // 맞힌 적 수와 상관없이 휘두르기 한 번에 한 번만 마나를 준다
        public static float ManaFor(int enemiesHit) => enemiesHit > 0 ? MeleeManaGain : 0f;

        // ---- 벨 마력 도약 (2026-12-02 제안, 결정 대기 — 이동 구간에 벨이 할 일) ----
        // 아루가 공중에 있을 때(코요테 시간이 지난 뒤) 벨이 한 번 더 띄운다. 땅에 닿으면 다시 쓸 수 있다.
        // 높이는 보통 점프의 LeapRatio배 속도, 마나 LeapMana. 마력 안개(BlinkWard) 근처에서는 안 된다 (퍼즐 선반을 건너뛰지 못하게).
        public const float LeapRatio = 0.75f;
        public const float LeapMana = 5f;

        public static bool CanLeap(bool grounded, bool coyote, bool used, bool dashing) => !grounded && !coyote && !used && !dashing;

        // ---- 마우스 대시 ----
        // 던그리드처럼 마우스 쪽으로 대시하되, 위·아래로는 MaxDashAngle도까지만 기운다 (방·퍼즐의 높이 검증이 가로 대시 기준이라 벽 오르기 수단이 되지 않게).
        public const float MaxDashAngle = 30f;

        // (dx, dy) = 캐릭터 → 마우스. 돌려주는 값: 길이 1 방향 (x, y). 마우스가 거의 캐릭터 위면 facing 쪽 가로.
        public static void DashDirection(float dx, float dy, float facing, out float x, out float y)
        {
            if (dx * dx + dy * dy < 0.01f)
            {
                x = facing < 0f ? -1f : 1f;
                y = 0f;
                return;
            }
            double angle = Math.Atan2(dy, Math.Abs(dx)); // 위 +, 아래 -
            double max = MaxDashAngle * Math.PI / 180.0;
            if (angle > max) angle = max;
            if (angle < -max) angle = -max;
            float side = dx < 0f ? -1f : dx > 0f ? 1f : (facing < 0f ? -1f : 1f);
            x = (float)Math.Cos(angle) * side;
            y = (float)Math.Sin(angle);
        }
    }
}
