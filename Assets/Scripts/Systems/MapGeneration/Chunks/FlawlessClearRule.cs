using System;

namespace IBlameYou.Systems
{
    // 무피해 돌파 (2026-12-08 자동 개발 가안): 전투 구역 문이 닫힌 뒤 피해를 한 번도 받지 않고 돌파하면 골드를 조금 더 준다.
    // 한 몸을 둘이 나눠 조작하는 게임이라 "둘이 손발이 맞았다"는 보상. 보스·중간보스 구역은 빼고(보상이 따로 크게 있음),
    // 양은 스테이지가 오를수록 늘린다 (골드 드롭 배율과 같은 생각: 1 = 6 · 2 = 9 · 3 = 12 · 4 = 15 · 5 = 18).
    // 피해는 구역이 닫힌 순간과 돌파 순간의 받은 피해 합(RunStats.DamageTaken) 차이로 본다 (낙사 피해도 피해).
    public static class FlawlessClearRule
    {
        public const int BaseGold = 6;
        public const int GoldPerStage = 3;
        public const float DamageEpsilon = 0.01f; // 이만큼 이하는 피해 없음으로 친다 (부동소수 찌꺼기)

        public static int GoldFor(int stage) => BaseGold + GoldPerStage * (Math.Max(1, Math.Min(5, stage)) - 1);

        // damageTakenDuring: 문이 닫힌 뒤 받은 피해. 보스 구역·적이 없던 구역은 받지 않는다.
        public static bool Earns(float damageTakenDuring, bool bossFight, int enemyCount) =>
            DraftFeatures.On(DraftFeature.FlawlessGold) && !bossFight && enemyCount > 0 && !(damageTakenDuring > DamageEpsilon) && !float.IsNaN(damageTakenDuring);
    }
}
