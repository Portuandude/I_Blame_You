namespace IBlameYou.Systems
{
    // 뒤 스테이지 중간보스 박자 (가안, 2026-12-07 자동 개발). 스테이지 3~5는 테마가 정해지기 전이라 중간보스도 스테이지 1 것
    // (쌍둥이 슬라임 기사·프리즘 젤리)에 체력·공격 배율만 붙는다. 그래서 패턴 사이 간격을 스테이지마다 조금씩 줄여 더 바쁘게 한다.
    // 공격 속도 배율(CombatStats.AttackSpeedMultiplier)로 넣는다: 기사 돌진·방패 쿨다운은 이미 이 값으로 나누고,
    // 프리즘 젤리는 패턴 간격·색 바뀜 간격을 이 값으로 나눈다. 스테이지 1·2는 1배.
    public static class MidBossTempoRule
    {
        public const int FirstStage = 3;
        public const float StepPerStage = 0.12f; // 3 = 1.12배, 4 = 1.24배, 5 = 1.36배
        public const float MinColorInterval = 6f; // 프리즘 젤리 색 바뀜은 이보다 짧아지지 않는다 (상성을 읽을 틈)

        public static float AttackSpeed(int stage) =>
            stage < FirstStage || !DraftFeatures.On(DraftFeature.MidBossTempo) ? 1f : 1f + StepPerStage * (StageRoster.Clamp(stage) - FirstStage + 1);

        public static float ColorInterval(float baseInterval, float attackSpeed)
        {
            float scaled = baseInterval / (attackSpeed > 0.1f ? attackSpeed : 0.1f);
            return scaled < MinColorInterval && baseInterval >= MinColorInterval ? MinColorInterval : scaled;
        }
    }
}
