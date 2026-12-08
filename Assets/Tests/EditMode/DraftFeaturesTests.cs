using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 가안 켜기·끄기 (2026-12-07, Chunks/DraftFeatures): 기본은 모두 켬, 끄면 그 가안 전 동작으로.
    public class DraftFeaturesTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset(); // 다른 테스트가 켜진 값을 보게

        [Test]
        public void EverythingOnByDefaultAndLabelled()
        {
            DraftFeatures.Reset();
            Assert.AreEqual(0, DraftFeatures.OffCount);
            foreach (var f in DraftFeatures.All)
            {
                Assert.IsTrue(DraftFeatures.On(f), f.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(DraftFeatures.Label(f)));
                Assert.AreNotEqual(f.ToString(), DraftFeatures.Label(f), "한국어 이름");
            }
            Assert.AreEqual(System.Enum.GetValues(typeof(DraftFeature)).Length, DraftFeatures.All.Length, "모든 가안이 창에 나온다");
        }

        [Test]
        public void SetAndCountOff()
        {
            DraftFeatures.Set(DraftFeature.ForestBat, false);
            DraftFeatures.Set(DraftFeature.LanternFade, false);
            Assert.AreEqual(2, DraftFeatures.OffCount);
            Assert.IsFalse(DraftFeatures.On(DraftFeature.ForestBat));
            DraftFeatures.Set(DraftFeature.ForestBat, true);
            Assert.IsTrue(DraftFeatures.On(DraftFeature.ForestBat));
            Assert.AreEqual(1, DraftFeatures.OffCount);
        }

        [Test]
        public void TurningOffNewForestEnemiesRestoresOldRoster()
        {
            DraftFeatures.Set(DraftFeature.ForestBat, false);
            DraftFeatures.Set(DraftFeature.BombGoblin, false);
            DraftFeatures.Set(DraftFeature.BurrowKobold, false);
            DraftFeatures.Set(DraftFeature.KoboldShaman, false);
            for (int i = 0; i < 2000; i++)
            {
                double roll = (i + 0.5) / 2000.0;
                foreach (float d in new[] { 0.2f, 0.5f, 0.95f })
                {
                    var slime = StageRoster.Adapt(StageEnemy.Slime, 3, d, roll);
                    Assert.IsTrue(slime == StageEnemy.Kobold || slime == StageEnemy.Goblin, $"슬라임 자리 {slime}");
                    var goblin = StageRoster.Adapt(StageEnemy.Goblin, 3, d, roll);
                    Assert.IsTrue(goblin == StageEnemy.Kobold || goblin == StageEnemy.Goblin, $"고블린 자리 {goblin}");
                    var soldier = StageRoster.Adapt(StageEnemy.GoblinSoldier, 3, d, roll);
                    Assert.IsTrue(soldier == StageEnemy.Kobold || soldier == StageEnemy.GoblinSoldier, $"병사 자리 {soldier}");
                }
                Assert.AreEqual(StageEnemy.GoblinWarrior, StageRoster.Adapt(StageEnemy.MotherSlime, 2, 0.5f, roll));
            }
        }

        [Test]
        public void TurningOffLaterStageTwistsRestoresStageOneAndTwoBehaviour()
        {
            foreach (var f in DraftFeatures.All) DraftFeatures.Set(f, false);
            for (int stage = 3; stage <= 5; stage++)
            {
                Assert.AreEqual(0f, LanternFadeRule.FadeSeconds(stage));
                Assert.AreEqual(0f, WindBoxDriftRule.DriftSeconds(stage));
                Assert.IsFalse(RollingLogRule.Rolls(stage));
                Assert.AreEqual(1f, MidBossTempoRule.AttackSpeed(stage));
                Assert.AreEqual(0.0, EliteAffixRule.ChanceFor(stage));
                Assert.AreEqual(EliteAffix.None, EliteAffixRule.For(StageEnemy.GoblinWarrior, stage, 0.01));
                Assert.AreEqual(2, StageRoster.WargCount(stage));
            }
            DraftFeatures.Reset();
            Assert.AreEqual(3, StageRoster.WargCount(5));
            Assert.Greater(LanternFadeRule.FadeSeconds(3), 0f);
        }

        [Test]
        public void PrefKeysAreUniqueNames()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var f in DraftFeatures.All) Assert.IsTrue(seen.Add(DraftFeatures.PrefKey(f)));
        }
    
        [Test]
        public void TurningOffDecember8DraftsRestoresOldRules()
        {
            DraftFeatures.Set(DraftFeature.FlawlessGold, false);
            Assert.IsFalse(FlawlessClearRule.Earns(0f, false, 3), "무피해 골드 끔");
            DraftFeatures.Set(DraftFeature.WarpStones, false);
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.Start), "워프석 끔");
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.Village));
            DraftFeatures.Set(DraftFeature.ShadowStepPuzzle, false);
            for (int seed = -50; seed < 200; seed++)
            {
                Assert.AreNotEqual(ChunkKind.ShadowStepPuzzle, RoomLayout.DeductionPuzzle(seed), $"seed {seed}");
                Assert.AreNotEqual(ChunkKind.ShadowStepPuzzle, RoomLayout.FirstPuzzle(seed), $"seed {seed}");
                Assert.AreNotEqual(RoomLayout.DeductionPuzzle(seed), RoomLayout.FirstPuzzle(seed), $"seed {seed}");
            }
            DraftFeatures.Set(DraftFeature.EchoBellPuzzle, false); // 메아리 종(2026-12-08 20:22)도 끄면 예전 다섯 종류
            Assert.AreEqual(ChunkKind.LanternPuzzle, RoomLayout.DeductionPuzzle(5), "끄면 예전 시드 % 5");
            DraftFeatures.Reset();
            Assert.IsTrue(FlawlessClearRule.Earns(0f, false, 3));
            Assert.IsTrue(WarpStoneRule.IsWarpRoom(RoomKind.Start));
            Assert.AreEqual(ChunkKind.ShadowStepPuzzle, RoomLayout.DeductionPuzzle(5));
        }
    }
}
