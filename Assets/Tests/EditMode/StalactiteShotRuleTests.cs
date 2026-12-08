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
            // 둘레 아래 끝이 매달린 칸 가운데보다 1.5칸 이상 아래 (점프 꼭대기에서 쏜 마법이 닿게), 위 끝은 몸 위 끝 이상
            Assert.GreaterOrEqual(StalactiteShotRule.ZoneHeight / 2f + StalactiteShotRule.ZoneDrop, 1.5f);
            Assert.GreaterOrEqual(StalactiteShotRule.ZoneHeight / 2f - StalactiteShotRule.ZoneDrop, 0.45f);
            Assert.GreaterOrEqual(StalactiteShotRule.LogZoneHeight / 2f - StalactiteShotRule.LogZoneDrop, 0.25f);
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

        [Test]
        public void SwordsmanAchievementAndTrapRecords()
        {
            var def = AchievementRule.Get(AchievementId.Swordsman);
            Assert.AreEqual(AchievementStat.ArrowsParried, def.Stat);
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.ArrowsParried));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.TrapsTamed));
            int found = 0;
            for (int i = 0; i < PlayRecordRule.StatCount; i++)
                if (PlayRecordRule.StatAt(i) == AchievementStat.ArrowsParried || PlayRecordRule.StatAt(i) == AchievementStat.TrapsTamed) found++;
            Assert.AreEqual(2, found);
        }
    }
}
