using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 함정 다루기 첫 안내 (2026-12-08 가안, Chunks/TrapTipRule)
    public class TrapTipRuleTests
    {
        [SetUp]
        public void Clean() { TrapTipRule.Reset(); DraftFeatures.Reset(); }

        [TearDown]
        public void After() { TrapTipRule.Reset(); DraftFeatures.Reset(); }

        [Test]
        public void EachTipOnceAndOnlyWhenDraftOn()
        {
            foreach (TrapTip tip in System.Enum.GetValues(typeof(TrapTip)))
            {
                Assert.IsNotNull(TrapTipRule.Take(tip), tip.ToString());
                Assert.IsNull(TrapTipRule.Take(tip), "한 번만");
            }
            TrapTipRule.Reset();
            DraftFeatures.Set(DraftFeature.FlameDouse, false);
            Assert.IsNull(TrapTipRule.Take(TrapTip.FlameJet), "가안 끔");
            DraftFeatures.Set(DraftFeature.FlameDouse, true);
            Assert.IsNotNull(TrapTipRule.Take(TrapTip.FlameJet), "끈 동안은 본 것으로 치지 않음");
        }
    }
}
