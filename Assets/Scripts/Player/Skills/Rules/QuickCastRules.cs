using System;

namespace IBlameYou.Player
{
    // 빠른 마법 (2026-12-02 조작 분담 재설계, Docs/TwoPlayerControls.md): 벨(P2)이 게임 내내 마법진만 그리면 피로하므로
    // 견습·숙련 단계 마법은 마법진 없이 바로 나가고(위력 낮춤 + 속성마다 재사용 대기), 대마법만 마법진을 그린다.
    // 단계는 순풍 없이 본 원래 단계 (순풍은 마법진을 쉽게 할 뿐, 대마법을 빠른 마법으로 바꾸지 않는다).
    public static class QuickCastRules
    {
        public const int CircleFromTier = 2;      // 이 단계(0 견습 · 1 숙련 · 2 대마법)부터 마법진
        public const float Power = 0.7f;          // 빠른 마법 피해 배율 (마법진 75% = ×1)
        public const float CooldownPerMana = 0.1f; // 마나 10당 1초
        public const float MinCooldown = 1f;
        public const float MaxCooldown = 5f;

        public static bool UsesCircle(int baseTier) => baseTier >= CircleFromTier;

        // 같은 속성 빠른 마법을 다시 쓰기까지 (초)
        public static float Cooldown(float manaCost) => Math.Min(MaxCooldown, Math.Max(MinCooldown, manaCost * CooldownPerMana));

        // readyAt: 그 속성을 다시 쓸 수 있는 시각. 남은 초 (0 = 바로)
        public static float Remaining(float readyAt, float now) => Math.Max(0f, readyAt - now);
    }
}
