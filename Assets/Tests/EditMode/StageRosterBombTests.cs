using System.Collections.Generic;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 숲 폭탄 고블린 (2026-12-06 가안, Chunks/BombGoblinRule·StageRoster): 고블린 자리의 일부, 깊이 0.35부터. 코볼트 비율은 그대로.
    public class StageRosterBombTests
    {
        [Test]
        public void StageOneAndShallowRoomsHaveNoBombGoblins()
        {
            for (int i = 0; i < 2000; i++)
            {
                double roll = i / 2000.0;
                Assert.AreNotEqual(StageEnemy.BombGoblin, StageRoster.Adapt(StageEnemy.Goblin, 1, 0.9f, roll), "스테이지 1");
                Assert.AreNotEqual(StageEnemy.BombGoblin, StageRoster.Adapt(StageEnemy.Goblin, 2, StageRoster.BombGoblinMinDifficulty - 0.01f, roll), "얕은 방");
            }
        }

        [Test]
        public void BombGoblinsTakeOnlyGoblinSlots()
        {
            foreach (float d in new[] { 0.35f, 0.6f, 0.9f })
            {
                int kobold = 0, bomb = 0, n = 20000;
                for (int i = 0; i < n; i++)
                {
                    double roll = (i + 0.5) / n;
                    var kind = StageRoster.Adapt(StageEnemy.Goblin, 2, d, roll);
                    if (kind == StageEnemy.Kobold) kobold++;
                    if (kind == StageEnemy.BombGoblin) bomb++;
                    Assert.AreNotEqual(StageEnemy.BombGoblin, StageRoster.Adapt(StageEnemy.GoblinArcher, 2, d, roll), "궁수 자리는 그대로");
                    Assert.AreNotEqual(StageEnemy.BombGoblin, StageRoster.Adapt(StageEnemy.GoblinSoldier, 2, d, roll), "병사 자리는 그대로");
                }
                float kc = StageRoster.KoboldChance(d);
                Assert.AreEqual(kc, kobold / (float)n, 0.002f, $"{d}: 코볼트 비율 그대로");
                Assert.AreEqual(StageRoster.BombGoblinChance * (1f - kc), bomb / (float)n, 0.003f, $"{d}: 폭탄 고블린 비율");
            }
        }

        [Test]
        public void BombGoblinsAppearInForestRooms()
        {
            int bombs = 0;
            for (int seed = 0; seed < 30; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f, 2).Rooms)
                    foreach (var f in RoomShaper.Build(seed, room).Chunk.Features)
                        if (f.Kind == FeatureKind.Enemy && f.Enemy == StageEnemy.BombGoblin) bombs++;
            Assert.Greater(bombs, 0);
        }

        [Test]
        public void ReactionsFollowTheRule()
        {
            int fire = (int)Element.Fire, water = (int)Element.Water, wind = (int)Element.Wind;
            Assert.AreEqual(BombGoblinRule.FireElement, fire);
            Assert.AreEqual(BombGoblinRule.WaterElement, water);
            Assert.AreEqual(BombReaction.Detonate, BombGoblinRule.React(fire, true, false), "불은 꺼져 있어도 바로 터뜨린다");
            Assert.AreEqual(BombReaction.Detonate, BombGoblinRule.React(fire, true, true));
            Assert.AreEqual(BombReaction.Defuse, BombGoblinRule.React(water, true, true));
            Assert.AreEqual(BombReaction.None, BombGoblinRule.React(water, true, false), "꺼진 것에 물은 아무 일 없음");
            Assert.AreEqual(BombReaction.None, BombGoblinRule.React(wind, true, true));
            Assert.AreEqual(BombReaction.None, BombGoblinRule.React(fire, false, true), "물리(평타·근접 베기)는 반응 없음");
        }

        [Test]
        public void LightingNeedsRangeHeightAndNoLock()
        {
            Assert.IsTrue(BombGoblinRule.ShouldLight(1.5f, 0.2f, 10f, 9f));
            Assert.IsFalse(BombGoblinRule.ShouldLight(BombGoblinRule.LightRange + 0.1f, 0.2f, 10f, 0f), "멀면 안 붙임");
            Assert.IsFalse(BombGoblinRule.ShouldLight(1f, 2f, 10f, 0f), "다른 층이면 안 붙임");
            Assert.IsFalse(BombGoblinRule.ShouldLight(1f, 0.2f, 10f, 11f), "물에 꺼진 뒤 잠깐은 못 붙임");
            Assert.IsTrue(BombGoblinRule.ExplodesOnDeath(true, false));
            Assert.IsTrue(BombGoblinRule.ExplodesOnDeath(false, true));
            Assert.IsFalse(BombGoblinRule.ExplodesOnDeath(false, false));
            Assert.Greater(BombGoblinRule.Radius, BombGoblinRule.LightRange, "붙이고 바로 터져도 닿는다");
            Assert.Greater(BombGoblinRule.FuseTime, 0.8f, "물 마법을 쏠 틈");
        }
    }
}
