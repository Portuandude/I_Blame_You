using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 무피해 돌파 (2026-12-08 가안): 피해 없이 돌파하면 스테이지마다 늘어나는 골드, 보스 구역·빈 구역은 없음.
    public class FlawlessClearRuleTests
    {
        [Test]
        public void GoldGrowsByStage()
        {
            Assert.AreEqual(6, FlawlessClearRule.GoldFor(1));
            Assert.AreEqual(9, FlawlessClearRule.GoldFor(2));
            Assert.AreEqual(18, FlawlessClearRule.GoldFor(5));
            Assert.AreEqual(6, FlawlessClearRule.GoldFor(0));  // 범위 밖은 가장자리 값
            Assert.AreEqual(18, FlawlessClearRule.GoldFor(9));
        }

        [Test]
        public void EarnsOnlyWithoutDamage()
        {
            Assert.IsTrue(FlawlessClearRule.Earns(0f, false, 4));
            Assert.IsTrue(FlawlessClearRule.Earns(0.005f, false, 4));
            Assert.IsFalse(FlawlessClearRule.Earns(1f, false, 4));
            Assert.IsFalse(FlawlessClearRule.Earns(0f, true, 1));   // 보스 구역
            Assert.IsFalse(FlawlessClearRule.Earns(0f, false, 0));  // 적이 없던 구역
            Assert.IsFalse(FlawlessClearRule.Earns(float.NaN, false, 4));
        }

        [Test]
        public void AchievementCountsFlawlessClears()
        {
            var def = AchievementRule.Get(AchievementId.Untouched);
            Assert.AreEqual(AchievementStat.FlawlessClears, def.Stat);
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.FlawlessClears));
            Assert.AreEqual(5, AchievementRule.Next(AchievementStat.FlawlessClears, 4, 1));
        }
    }
}
