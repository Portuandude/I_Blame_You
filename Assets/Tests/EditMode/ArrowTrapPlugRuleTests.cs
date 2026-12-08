using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 땅 마법으로 화살 발사대 막기 (2026-12-08 가안, Chunks/ArrowTrapPlugRule)
    public class ArrowTrapPlugRuleTests
    {
        [TearDown]
        public void AllOn() => DraftFeatures.Reset();

        [Test]
        public void OnlyEarthPlugsAndDraftCanTurnItOff()
        {
            Assert.IsTrue(ArrowTrapPlugRule.Plugs(true));
            Assert.IsFalse(ArrowTrapPlugRule.Plugs(false));
            DraftFeatures.Set(DraftFeature.PlugArrowTrap, false);
            Assert.IsFalse(ArrowTrapPlugRule.Plugs(true), "가안 끔");
        }

        [Test]
        public void PluggedForPlugSecondsAndZoneLeavesTheWall()
        {
            float until = 3f + ArrowTrapPlugRule.PlugSeconds;
            Assert.IsTrue(ArrowTrapPlugRule.Plugged(until, 3f));
            Assert.IsFalse(ArrowTrapPlugRule.Plugged(until, until));
            Assert.IsFalse(ArrowTrapPlugRule.Plugged(-1f, 0f), "처음엔 열림");
            Assert.Greater(ArrowTrapPlugRule.ZoneReach, 1f, "벽 칸(반 칸) 밖으로 나와야 마법이 벽보다 먼저 닿는다");
        }
    }
}
