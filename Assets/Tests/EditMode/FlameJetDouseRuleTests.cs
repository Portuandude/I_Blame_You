using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 물 마법으로 불 분출구 끄기 (2026-12-08 가안, Chunks/FlameJetDouseRule)
    public class FlameJetDouseRuleTests
    {
        [TearDown]
        public void AllOn() => DraftFeatures.Reset();

        [Test]
        public void OnlyWaterDousesAndDraftCanTurnItOff()
        {
            Assert.IsTrue(FlameJetDouseRule.Douses(true));
            Assert.IsFalse(FlameJetDouseRule.Douses(false));
            DraftFeatures.Set(DraftFeature.FlameDouse, false);
            Assert.IsFalse(FlameJetDouseRule.Douses(true), "가안 끔");
        }

        [Test]
        public void SoakedForDouseSecondsThenIdleResumesFromHalf()
        {
            float until = 10f + FlameJetDouseRule.DouseSeconds;
            Assert.IsTrue(FlameJetDouseRule.Soaked(until, 10f));
            Assert.IsTrue(FlameJetDouseRule.Soaked(until, until - 0.01f));
            Assert.IsFalse(FlameJetDouseRule.Soaked(until, until));
            Assert.IsFalse(FlameJetDouseRule.Soaked(-1f, 0f), "처음엔 마름");

            const float idle = 2.2f;
            Assert.AreEqual(0.3f, FlameJetDouseRule.HeldIdleTimer(0.3f, idle), 1e-5f);
            Assert.AreEqual(idle * FlameJetDouseRule.ResumeIdleFraction, FlameJetDouseRule.HeldIdleTimer(5f, idle), 1e-5f);
            Assert.Less(FlameJetDouseRule.HeldIdleTimer(5f, idle), idle, "젖은 동안은 뿜을 때가 오지 않음");
        }
    }
}
