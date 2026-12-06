using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 영혼석 경제 잣대 (Chunks/MetaEconomyRule, 사람 결정 D1 약 10시간). 실제 방 생성 결과(스테이지 1·2, 시드 0~59)로 센다.
    public class MetaEconomyTests
    {
        private static float AverageStageIncome(int stage, out float normals, out float elites)
        {
            const int seeds = 60;
            int n = 0, e = 0, puzzles = 0;
            for (int seed = 0; seed < seeds; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f, stage).Rooms)
                {
                    if (room.Kind == RoomKind.Puzzle) puzzles++;
                    foreach (var f in RoomShaper.Build(seed, room).Chunk.Features)
                    {
                        if (f.Kind != FeatureKind.Enemy) continue;
                        switch (f.Enemy)
                        {
                            case StageEnemy.MotherSlime:
                            case StageEnemy.GoblinWarrior:
                            case StageEnemy.KoboldShaman:
                            case StageEnemy.Warg: e++; break;
                            case StageEnemy.SlimeKing:
                            case StageEnemy.KoboldChief:
                            case StageEnemy.SlimeKnightFire:
                            case StageEnemy.SlimeKnightWater:
                            case StageEnemy.PrismJelly: break; // 중간보스·보스는 StageIncome이 따로 센다
                            default: n++; break;
                        }
                    }
                }
            normals = n / (float)seeds;
            elites = e / (float)seeds;
            return MetaEconomyRule.StageIncome(normals, elites, puzzles / seeds);
        }

        [Test]
        public void CityTakesAFewFullRunsToFinish()
        {
            Assert.AreEqual(1900, MetaEconomyRule.TowerTotalCost, "수정 탑 값이 바뀌면 CityDesign.md 4절 합계도 고친다");
            Assert.AreEqual(600, MetaEconomyRule.AcademyTotalCost);

            float one = AverageStageIncome(1, out float n1, out float e1);
            float two = AverageStageIncome(2, out float n2, out float e2);
            Assert.That(one, Is.InRange(90f, 180f), $"스테이지 1 영혼석 {one:F0} (일반 {n1:F1}, 정예 {e1:F1})");
            Assert.That(two, Is.InRange(90f, 200f), $"스테이지 2 영혼석 {two:F0} (일반 {n2:F1}, 정예 {e2:F1})");

            float perStage = (one + two * (StageRoster.LastStage - 1)) / StageRoster.LastStage; // 3~5는 숲 구성
            float runs = MetaEconomyRule.FullRunsToFinish(perStage, StageRoster.LastStage);
            Assert.That(runs, Is.InRange(MetaEconomyRule.FullRunsToFinishMin, MetaEconomyRule.FullRunsToFinishMax),
                $"끝까지 깬 판 기준 {runs:F1}판 (스테이지당 {perStage:F0})");
        }
    }
}
