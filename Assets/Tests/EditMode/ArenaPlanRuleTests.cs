using System.Collections.Generic;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 전투 방 모양·웨이브 (Chunks/ArenaPlanRule, 2026-12-02 레벨 디자인 1단계)
    public class ArenaPlanRuleTests
    {
        [Test]
        public void ShapesOpenWithDepth()
        {
            var shallow = new HashSet<ArenaPlanRule.Shape>();
            var deep = new HashSet<ArenaPlanRule.Shape>();
            for (int key = 0; key < 400; key++)
            {
                shallow.Add(ArenaPlanRule.PickShape(key, 0.1f));
                deep.Add(ArenaPlanRule.PickShape(key, 0.9f));
            }
            CollectionAssert.AreEquivalent(new[] { ArenaPlanRule.Shape.Twin, ArenaPlanRule.Shape.Steps }, shallow);
            Assert.AreEqual(5, deep.Count, "깊은 곳에서는 다섯 모양이 모두 나온다");
        }

        [Test]
        public void PlatformsStayReachableAndOffWallArcherLedges()
        {
            foreach (ArenaPlanRule.Shape shape in System.Enum.GetValues(typeof(ArenaPlanRule.Shape)))
            {
                var platforms = ArenaPlanRule.Platforms(shape);
                foreach (var p in platforms)
                {
                    Assert.That(p.X0, Is.GreaterThanOrEqualTo(ArenaPlanRule.MinX), shape.ToString());
                    Assert.That(p.X1, Is.LessThanOrEqualTo(ArenaPlanRule.MaxX), shape.ToString());
                    Assert.AreNotEqual(RoomShaper.WallLedgeRise - 1, p.Rise, "벽 위 궁수 선반 행은 비운다");
                    if (p.Rise == 1) continue;
                    // 2칸 아래 층 발판이 있어야 오를 수 있다 (가로 3칸 안)
                    bool step = false;
                    foreach (var q in platforms)
                        if (q.Rise == p.Rise - 2 && q.X0 <= p.X1 + 3 && q.X1 >= p.X0 - 3) step = true;
                    Assert.IsTrue(step, $"{shape}: {p.Rise}층 발판에 오를 디딤이 없음");
                }
            }
        }

        [Test]
        public void BudgetGrowsWithDepthAndSplitsIntoWaves()
        {
            Assert.AreEqual(4, ArenaPlanRule.Budget(0f));
            Assert.AreEqual(10, ArenaPlanRule.Budget(1f));

            var shallow = ArenaPlanRule.PlanWaves(0f, () => StageEnemy.Slime);
            Assert.AreEqual(4, shallow.Count);
            Assert.IsTrue(shallow.TrueForAll(e => e.Wave == 0), "얕은 곳은 한 번에");

            var deep = ArenaPlanRule.PlanWaves(0.9f, () => StageEnemy.Goblin);
            int waves = 0;
            foreach (var e in deep) waves = System.Math.Max(waves, e.Wave + 1);
            Assert.AreEqual(3, waves);
            for (int w = 0; w < waves; w++)
                Assert.GreaterOrEqual(deep.FindAll(e => e.Wave == w).Count, ArenaPlanRule.MinPerWave);
            for (int i = 1; i < deep.Count; i++) Assert.GreaterOrEqual(deep[i].Wave, deep[i - 1].Wave, "웨이브 순서대로");
        }

        [Test]
        public void ExpensiveEnemiesMeanFewerButAtLeastThree()
        {
            var soldiers = ArenaPlanRule.PlanWaves(0f, () => StageEnemy.GoblinSoldier);
            Assert.AreEqual(3, soldiers.Count, "예산 4여도 3마리는 채운다");
            var many = ArenaPlanRule.PlanWaves(1f, () => StageEnemy.Slime);
            Assert.LessOrEqual(many.Count, ArenaPlanRule.MaxEnemies);
        }

        [Test]
        public void EliteFightHasTwoWaves()
        {
            var plan = ArenaPlanRule.PlanElite(StageEnemy.MotherSlime, () => StageEnemy.Slime);
            Assert.AreEqual(StageEnemy.MotherSlime, plan[0].Enemy);
            Assert.AreEqual(0, plan[0].Wave);
            Assert.AreEqual(1, plan[plan.Count - 1].Wave);
        }

        [Test]
        public void SpreadStaysInsideArena()
        {
            for (int n = 1; n <= 8; n++)
                for (int i = 0; i < n; i++)
                    for (int w = 0; w < 3; w++)
                        Assert.That(ArenaPlanRule.SpreadX(i, n, w), Is.InRange(8, 26));
        }

        // 실제 방: 높은 발판 위 궁수는 발판 바로 위에 서고, 구역 적은 모두 구역 안
        [Test]
        public void GeneratedArenasPlaceEnemiesOnFloorOrPlatforms()
        {
            int archersUp = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var chunk = ChunkGenerator.Generate(seed, 3, ChunkKind.Arena, 0.8f, 6, 0);
                foreach (var f in chunk.Features)
                {
                    if (f.Kind != FeatureKind.Enemy) continue;
                    Assert.IsTrue(f.Deferred);
                    Assert.IsTrue(chunk.IsSolid(f.X, f.Y - 1) || chunk.Get(f.X, f.Y - 1) == StageTile.Platform, $"seed {seed}: ({f.X},{f.Y}) 발밑이 빔");
                    Assert.AreEqual(StageTile.Empty, chunk.Get(f.X, f.Y));
                    if (f.Y > 6) archersUp++;
                }
            }
            Assert.Greater(archersUp, 0, "높은 발판 위 궁수가 나온다");
        }
    }
}
