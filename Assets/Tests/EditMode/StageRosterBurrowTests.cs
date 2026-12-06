using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 숲 땅굴 코볼트 (2026-12-07 가안, Chunks/BurrowKoboldRule·StageRoster): 고블린 병사 자리의 일부, 깊이 0.45부터. 코볼트 비율은 그대로.
    public class StageRosterBurrowTests
    {
        [Test]
        public void StageOneAndShallowRoomsHaveNoBurrowKobolds()
        {
            for (int i = 0; i < 2000; i++)
            {
                double roll = i / 2000.0;
                Assert.AreNotEqual(StageEnemy.BurrowKobold, StageRoster.Adapt(StageEnemy.GoblinSoldier, 1, 0.9f, roll), "스테이지 1");
                Assert.AreNotEqual(StageEnemy.BurrowKobold, StageRoster.Adapt(StageEnemy.GoblinSoldier, 2, BurrowKoboldRule.MinDifficulty - 0.01f, roll), "얕은 방");
            }
        }

        [Test]
        public void BurrowKoboldsTakeOnlySoldierSlots()
        {
            foreach (float d in new[] { 0.45f, 0.7f, 0.95f })
            {
                int kobold = 0, burrow = 0, n = 20000;
                for (int i = 0; i < n; i++)
                {
                    double roll = (i + 0.5) / n;
                    var kind = StageRoster.Adapt(StageEnemy.GoblinSoldier, 2, d, roll);
                    if (kind == StageEnemy.Kobold) kobold++;
                    if (kind == StageEnemy.BurrowKobold) burrow++;
                    Assert.AreNotEqual(StageEnemy.BurrowKobold, StageRoster.Adapt(StageEnemy.Goblin, 2, d, roll), "고블린 자리는 그대로");
                    Assert.AreNotEqual(StageEnemy.BurrowKobold, StageRoster.Adapt(StageEnemy.GoblinArcher, 2, d, roll), "궁수 자리는 그대로");
                }
                float kc = StageRoster.KoboldChance(d);
                Assert.AreEqual(kc, kobold / (float)n, 0.002f, $"{d}: 코볼트 비율 그대로");
                Assert.AreEqual(BurrowKoboldRule.Chance * (1f - kc), burrow / (float)n, 0.003f, $"{d}: 땅굴 코볼트 비율");
            }
        }

        [Test]
        public void BurrowKoboldsAppearInForestRooms()
        {
            int burrows = 0;
            for (int seed = 0; seed < 40; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f, 2).Rooms)
                    foreach (var f in RoomShaper.Build(seed, room).Chunk.Features)
                        if (f.Kind == FeatureKind.Enemy && f.Enemy == StageEnemy.BurrowKobold) burrows++;
            Assert.Greater(burrows, 0);
        }

        [Test]
        public void DigAndEruptFollowTheRule()
        {
            Assert.AreEqual((int)Element.Water, BurrowKoboldRule.WaterElement);
            Assert.IsTrue(BurrowKoboldRule.Flushes((int)Element.Water));
            Assert.IsFalse(BurrowKoboldRule.Flushes((int)Element.Fire));
            Assert.IsFalse(BurrowKoboldRule.Flushes((int)Element.Neutral));

            Assert.IsFalse(BurrowKoboldRule.ShouldDig(BurrowKoboldRule.SurfaceTime - 0.1f, 3f, 0f), "땅 위 시간이 모자라면 안 판다");
            Assert.IsTrue(BurrowKoboldRule.ShouldDig(BurrowKoboldRule.SurfaceTime, -3f, 0.5f));
            Assert.IsFalse(BurrowKoboldRule.ShouldDig(5f, BurrowKoboldRule.DigRange + 1f, 0f), "너무 멀면 안 판다");
            Assert.IsFalse(BurrowKoboldRule.ShouldDig(5f, 2f, BurrowKoboldRule.DigHeightGap + 0.5f), "다른 층이면 안 판다");

            Assert.IsFalse(BurrowKoboldRule.ShouldErupt(0.5f, 3f, false));
            Assert.IsTrue(BurrowKoboldRule.ShouldErupt(0.5f, BurrowKoboldRule.EruptRange * 0.5f, false), "발밑");
            Assert.IsTrue(BurrowKoboldRule.ShouldErupt(0.5f, 3f, true), "막힘");
            Assert.IsTrue(BurrowKoboldRule.ShouldErupt(BurrowKoboldRule.MaxUnderTime, 3f, false), "시간 다 됨");
            Assert.Greater(BurrowKoboldRule.FlushDaze, BurrowKoboldRule.DazeTime, "물로 끌어내면 더 오래 멍하다");
        }
    }
}
