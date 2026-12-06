namespace IBlameYou.Systems
{
    // 영혼석 경제 어림 (2026-12-06, 사람 결정 D1 "엔딩 하나를 보는 데 약 10시간, 5스테이지 한 판 약 1.5~2시간이면 5~7판"에 맞는지 보는 잣대).
    // 게임 동작에는 쓰지 않는다. EditMode 테스트(MetaEconomyTests)가 실제 방 생성 결과로 스테이지 하나의 영혼석을 세어
    // "도시를 다 채우는 데 몇 판"이 정해 둔 폭 안인지 지킨다 — 영혼석 양·수정 탑 값·아카데미 값을 바꾸면 이 테스트가 알려 준다.
    public static class MetaEconomyRule
    {
        public const int AcademyTotalCost = 4 * 60 + 4 * 90; // SpellBook.Academy DustCost 합 (싼 것 60 넷, 비싼 것 90 넷). 바꾸면 같이 고친다
        public const float FullRunsToFinishMin = 3f;   // 끝까지 깬 판 기준으로 도시를 다 채우는 판 수의 허용 폭
        public const float FullRunsToFinishMax = 7f;   // (앞쪽 판은 중간에 쓰러져 덜 벌므로 실제 판 수는 이보다 많다)

        public static int TowerTotalCost
        {
            get
            {
                int total = 0;
                for (int s = 0; s < CrystalTowerRule.StatCount; s++)
                    for (int level = 0; level < CrystalTowerRule.MaxLevel; level++) total += CrystalTowerRule.Cost((TowerStat)s, level);
                return total;
            }
        }

        public static int CityTotalCost => TowerTotalCost + AcademyTotalCost;

        // 스테이지 하나를 끝까지 깼을 때의 영혼석: 일반·정예 처치 + 중간보스(둘로 나뉜 몫 2개) + 보스(반쪽 2개) + 퍼즐 방 + 클리어.
        public static float StageIncome(float normals, float elites, int puzzles) =>
            normals * HeartDustRule.Normal + elites * HeartDustRule.Elite + 2 * HeartDustRule.MidBossPart + 2 * HeartDustRule.BossPart
            + puzzles * HeartDustRule.Puzzle + HeartDustRule.StageClear;

        public static float FullRunsToFinish(float stageIncome, int stages) =>
            stageIncome <= 0f ? float.PositiveInfinity : CityTotalCost / (stageIncome * stages);
    }
}
