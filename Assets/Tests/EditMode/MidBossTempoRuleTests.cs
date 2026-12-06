using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 뒤 스테이지 중간보스 박자 (2026-12-07 가안, Chunks/MidBossTempoRule).
    public class MidBossTempoRuleTests
    {
        [Test]
        public void FasterOnlyFromStageThree()
        {
            Assert.AreEqual(1f, MidBossTempoRule.AttackSpeed(1));
            Assert.AreEqual(1f, MidBossTempoRule.AttackSpeed(2));
            Assert.AreEqual(1.12f, MidBossTempoRule.AttackSpeed(3), 1e-4f);
            Assert.AreEqual(1.36f, MidBossTempoRule.AttackSpeed(5), 1e-4f);
            Assert.AreEqual(MidBossTempoRule.AttackSpeed(5), MidBossTempoRule.AttackSpeed(8), "5 넘으면 5");
        }

        [Test]
        public void JellyColorIntervalHasFloor()
        {
            Assert.AreEqual(8f, MidBossTempoRule.ColorInterval(8f, 1f), 1e-4f);
            Assert.AreEqual(8f / 1.12f, MidBossTempoRule.ColorInterval(8f, 1.12f), 1e-4f);
            Assert.AreEqual(MidBossTempoRule.MinColorInterval, MidBossTempoRule.ColorInterval(8f, 1.36f), 1e-4f);
        }
    }
}
