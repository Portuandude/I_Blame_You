using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 전투 현상금 표적 (2026-12-09 가안, Chunks/BountyRule): 일반 전투 구역의 일부, 첫 적은 표적이 아님, 제한 시간 안에만 골드.
    public class BountyRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void GoldGrowsByStageAndClamps()
        {
            Assert.AreEqual(15, BountyRule.GoldFor(1));
            Assert.AreEqual(35, BountyRule.GoldFor(5));
            Assert.AreEqual(15, BountyRule.GoldFor(0));
            Assert.AreEqual(35, BountyRule.GoldFor(9));
        }

        [Test]
        public void EarnsOnlyInsideTimeLimit()
        {
            Assert.IsTrue(BountyRule.Earns(0f));
            Assert.IsTrue(BountyRule.Earns(BountyRule.TimeLimit));
            Assert.IsFalse(BountyRule.Earns(BountyRule.TimeLimit + 0.01f));
            Assert.IsFalse(BountyRule.Earns(-1f));
            Assert.AreEqual(1f, BountyRule.Remaining01(0f), 1e-5f);
            Assert.AreEqual(0.5f, BountyRule.Remaining01(BountyRule.TimeLimit / 2f), 1e-5f);
            Assert.AreEqual(0f, BountyRule.Remaining01(BountyRule.TimeLimit * 2f), 1e-5f);
        }

        [Test]
        public void TargetIsNeverFirstEnemyAndInRange()
        {
            for (int seed = 0; seed < 50; seed++)
                for (int room = 0; room < 20; room++)
                    for (int count = 2; count <= 9; count++)
                    {
                        int t = BountyRule.PickTarget(seed, room, count);
                        Assert.That(t, Is.InRange(1, count - 1));
                        Assert.AreEqual(t, BountyRule.PickTarget(seed, room, count)); // 같은 판 같은 방은 같은 적
                    }
            Assert.AreEqual(0, BountyRule.PickTarget(3, 4, 1));
        }

        [Test]
        public void OnlyPlainZonesWithEnoughEnemies()
        {
            for (int seed = 0; seed < 40; seed++)
                for (int room = 0; room < 20; room++)
                {
                    Assert.IsFalse(BountyRule.IsBountyZone(seed, room, 0.9f, false, 6));
                    Assert.IsFalse(BountyRule.IsBountyZone(seed, room, BountyRule.MinDifficulty - 0.01f, true, 6));
                    Assert.IsFalse(BountyRule.IsBountyZone(seed, room, 0.9f, true, BountyRule.MinEnemies - 1));
                }
        }

        [Test]
        public void RoughlyChancePercentAndDraftSwitch()
        {
            int hits = 0, total = 0;
            for (int seed = 0; seed < 100; seed++)
                for (int room = 0; room < 20; room++, total++)
                    if (BountyRule.IsBountyZone(seed, room, 0.5f, true, 5)) hits++;
            float ratio = hits / (float)total;
            Assert.That(ratio, Is.InRange(BountyRule.ChancePercent / 100f - 0.06f, BountyRule.ChancePercent / 100f + 0.06f));

            DraftFeatures.Set(DraftFeature.BountyTarget, false);
            for (int seed = 0; seed < 100; seed++)
                for (int room = 0; room < 20; room++)
                    Assert.IsFalse(BountyRule.IsBountyZone(seed, room, 0.5f, true, 5));
        }
    }
}
