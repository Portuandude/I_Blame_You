using System;

namespace IBlameYou.Systems
{
    // 숲 정예 "코볼트 주술사" 규칙 (2026-12-07 가안, 순수 C#, EditMode 테스트 대상). 수치는 모두 가안 — 플레이테스트 뒤 조정.
    // 숲(스테이지 2+)의 정예 자리(스테이지 1의 마더 슬라임 자리)는 지금 늘 고블린 대전사였다. 그 절반을 주술사로 바꿔 정예 싸움을 두 가지로 만든다.
    // 주술사는 멀리 서서(거리 MinRange~MaxRange를 지킴) 싸운다:
    //  - 코볼트 부르기: SummonInterval마다, 살아 있는 부하가 MaxAlive보다 적으면 하나 (한 마리당 MaxTotal까지). 부하도 다 잡아야 문이 열린다.
    //  - 치유의 북: HealInterval마다 HealRadius 안 다친 다른 적을 최대 체력의 HealFraction만큼 (자기는 안 됨).
    //  - 가시 씨앗: BoltInterval마다 플레이어 발밑에 경고 원 → SpikeDelay 뒤 가시 (피해 = 공격력 × SpikeDamageMultiplier).
    //  - 가까이 붙으면 BlinkCooldown마다 BlinkDistance 떨어진 곳으로 순간이동 — 아루(이동·근접)가 몰아붙이고, 벨(마법)이 부하를 치우는 2인 협동.
    // 불 마법에 맞으면 북 치기(치유)가 한 번 끊긴다 (다음 치유까지 처음부터 다시 셈) — 상성 힌트.
    public static class KoboldShamanRule
    {
        public const float ShamanChance = 0.5f;   // 숲 정예 자리가 주술사일 확률 (나머지는 고블린 대전사)

        public const float MinRange = 3.5f;       // 이보다 가까우면 물러선다
        public const float MaxRange = 7f;         // 이보다 멀면 다가간다
        public const float NoticeRange = 11f;

        public const float BlinkRange = 2f;       // 이 안으로 붙으면 순간이동
        public const float BlinkDistance = 5f;
        public const float BlinkCooldown = 5f;

        public const float FirstSummonDelay = 1.5f; // 알아챈 뒤 첫 부하까지
        public const float SummonInterval = 8f;
        public const int MaxAlive = 2;
        public const int MaxTotal = 6;

        public const float HealInterval = 5f;
        public const float HealRadius = 6f;
        public const float HealFraction = 0.15f;

        public const float BoltInterval = 3.2f;
        public const float SpikeDelay = 0.9f;     // 경고 원이 보이는 시간
        public const float SpikeRadius = 0.9f;
        public const float SpikeDamageMultiplier = 1.1f;

        public const int FireElement = 0;

        // 숲 정예 자리: roll(적마다 고정 0~1) < ShamanChance면 주술사
        public static StageEnemy ForestElite(double roll) => roll < ShamanChance ? StageEnemy.KoboldShaman : StageEnemy.GoblinWarrior;

        // 거리 띠를 지키는 이동 방향 (-1·0·+1). dx = 플레이어 x - 주술사 x
        public static int MoveDirection(float dx)
        {
            float distance = Math.Abs(dx);
            if (distance < 0.01f) return 1; // 바로 겹치면 아무 쪽으로나 물러선다
            int toward = dx > 0f ? 1 : -1;
            if (distance < MinRange) return -toward;
            if (distance > MaxRange) return toward;
            return 0;
        }

        public static bool ShouldBlink(float distance, float now, float lastBlink) =>
            distance <= BlinkRange && now - lastBlink >= BlinkCooldown;

        // 순간이동할 x: 플레이어 반대쪽으로 BlinkDistance, 구역 [minX, maxX] 안으로. 그쪽이 막혀(벽 쪽) 거의 못 가면 플레이어 너머 반대쪽으로.
        public static float BlinkTarget(float shamanX, float playerX, float minX, float maxX)
        {
            float away = shamanX >= playerX ? 1f : -1f;
            float target = Clamp(shamanX + away * BlinkDistance, minX, maxX);
            if (Math.Abs(target - playerX) >= MinRange) return target;
            float other = Clamp(playerX - away * BlinkDistance, minX, maxX);
            return Math.Abs(other - playerX) > Math.Abs(target - playerX) ? other : target;
        }

        public static bool CanSummon(int alive, int total, float now, float nextSummonAt) =>
            alive < MaxAlive && total < MaxTotal && now >= nextSummonAt;

        public static float HealAmount(float maxHealth, float current) =>
            current <= 0f ? 0f : Math.Min(maxHealth - current, maxHealth * HealFraction);

        // 불 마법이면 치유 박자가 처음부터 (다음 치유 = 지금 + HealInterval)
        public static bool InterruptsHeal(int element, bool magic) => magic && element == FireElement;

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
