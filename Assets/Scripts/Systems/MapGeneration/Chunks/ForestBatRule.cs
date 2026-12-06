using System;

namespace IBlameYou.Systems
{
    // 숲 "덤불 박쥐" 규칙 (2026-12-07 가안, 순수 C#, EditMode 테스트 대상). 수치는 모두 가안 — 플레이테스트 뒤 조정.
    // 숲의 첫 나는 적. 플레이어 머리 위 HoverHeight 높이에서 맴돌다(벨의 마법은 가로로만 나가므로 그냥은 안 닿는다)
    // SwoopEvery초마다 끽 소리와 깜빡임 예고(SwoopWarn) 뒤 그때 플레이어 자리로 내리꽂는다. 내리꽂은 뒤 RestTime 동안 낮게 헐떡인다 — 때릴 틈.
    // 협동 포인트: 아루가 뛰어오르거나 위로 순간이동해 높이를 맞추면 벨이 맴도는 박쥐도 맞힐 수 있고, 내리꽂을 때 비켜서면 둘 다 칠 틈이 생긴다.
    // 슬라임 자리(숲은 슬라임 대신 고블린·코볼트)의 일부: 코볼트가 아닌 나머지 중 깊이 MinDifficulty 이상에서 Chance만큼.
    public static class ForestBatRule
    {
        public const float MinDifficulty = 0.25f;
        public const float Chance = 0.3f;

        public const float NoticeRange = 11f;
        public const float HoverHeight = 3.6f;   // 플레이어 머리(몸 가운데) 위
        public const float HoverSway = 2.2f;     // 맴돌 때 좌우로 흔들리는 폭
        public const float HoverSpeed = 3.2f;    // 맴도는 자리로 따라가는 최고 속도
        public const float SwoopEvery = 3f;      // 맴돌기 시작한 뒤 다음 내리꽂기까지
        public const float SwoopWarn = 0.55f;
        public const float SwoopSpeed = 9.5f;
        public const float SwoopMaxTime = 0.8f;
        public const float SwoopDamageMultiplier = 1f;
        public const float RestTime = 1.3f;      // 내리꽂은 뒤 낮게 헐떡임
        public const float ClimbSpeed = 4f;

        public static bool IsSlimeSlotBat(double rest, float difficulty) => difficulty >= MinDifficulty && rest < Chance;

        // 맴돌 자리 (플레이어 기준 오프셋). t = 시간(초), phase = 박쥐마다 다른 값
        public static float SwayOffset(float t, float phase) => (float)Math.Sin(t * 1.3 + phase) * HoverSway;

        // 지금 자리에서 목표로 가는 속도 (최고 maxSpeed, 가까우면 느리게)
        public static void Steer(float dx, float dy, float maxSpeed, out float vx, out float vy)
        {
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance < 1e-4f) { vx = 0f; vy = 0f; return; }
            float speed = Math.Min(maxSpeed, distance * 3f);
            vx = dx / distance * speed;
            vy = dy / distance * speed;
        }
    }
}
