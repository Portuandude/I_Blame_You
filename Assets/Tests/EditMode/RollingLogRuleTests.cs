using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 굴러오는 통나무 (2026-12-07 가안, Chunks/RollingLogRule).
    public class RollingLogRuleTests
    {
        [Test]
        public void RollsFromStageThreeTowardPlayer()
        {
            Assert.IsFalse(RollingLogRule.Rolls(1));
            Assert.IsFalse(RollingLogRule.Rolls(2));
            Assert.IsTrue(RollingLogRule.Rolls(3));
            Assert.IsTrue(RollingLogRule.Rolls(5));
            Assert.AreEqual(-1, RollingLogRule.Direction(-2f));
            Assert.AreEqual(1, RollingLogRule.Direction(3f));
            Assert.AreEqual(1, RollingLogRule.Direction(0f));
            Assert.IsTrue(RollingLogRule.Done(0.1f, true), "막힘");
            Assert.IsTrue(RollingLogRule.Done(RollingLogRule.MaxTime, false));
            Assert.IsFalse(RollingLogRule.Done(1f, false));
        }
    }
}
