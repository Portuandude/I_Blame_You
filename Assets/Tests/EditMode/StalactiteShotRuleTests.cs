using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 마법으로 종유석·통나무 떨어뜨리기 (2026-12-08 가안, Chunks/StalactiteShotRule)
    public class StalactiteShotRuleTests
    {
        [TearDown]
        public void AllOn() => DraftFeatures.Reset();

        [Test]
        public void OnlyHangingOnesDropAndDraftCanTurnItOff()
        {
            Assert.IsTrue(StalactiteShotRule.Drops(true));
            Assert.IsFalse(StalactiteShotRule.Drops(false), "흔들림·낙하·다시 자람 중에는 무시");
            DraftFeatures.Set(DraftFeature.ShootDownStalactite, false);
            Assert.IsFalse(StalactiteShotRule.Drops(true), "가안 끔");
        }

        [Test]
        public void ZonesCoverTheBodies()
        {
            Assert.GreaterOrEqual(StalactiteShotRule.ZoneWidth, 0.5f);
            Assert.GreaterOrEqual(StalactiteShotRule.ZoneHeight, 0.9f);
            Assert.GreaterOrEqual(StalactiteShotRule.LogZoneWidth, 1.6f);
            Assert.GreaterOrEqual(StalactiteShotRule.LogZoneHeight, 0.5f);
        }

        [Test]
        public void HeadsUpAchievementCountsCrushes()
        {
            var def = AchievementRule.Get(AchievementId.HeadsUp);
            Assert.AreEqual(AchievementStat.TrapCrushes, def.Stat);
            Assert.AreEqual(10, def.Target);
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.TrapCrushes));
            bool listed = false;
            for (int i = 0; i < PlayRecordRule.StatCount; i++) listed |= PlayRecordRule.StatAt(i) == AchievementStat.TrapCrushes;
            Assert.IsTrue(listed, "기록 쪽 줄");
        }
    }
}
