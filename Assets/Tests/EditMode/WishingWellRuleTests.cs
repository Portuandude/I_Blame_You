using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 방 이벤트 소원 우물 (2026-12-09 가안, Chunks/WishingWellRule): 세로 전투 방만, 고블린·저주 상자와 안 겹침, 소원은 방마다 고정, 몫은 대략 정한 비율.
    public class WishingWellRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void CostAndJackpotByStage()
        {
            Assert.AreEqual(10, WishingWellRule.Cost(1));
            Assert.AreEqual(30, WishingWellRule.Cost(5));
            Assert.AreEqual(30, WishingWellRule.Cost(8));
            Assert.AreEqual(60, WishingWellRule.JackpotGold(3));
            StringAssert.Contains("60", WishingWellRule.Notice(WishOutcome.Jackpot, 3));
            StringAssert.Contains("40", WishingWellRule.Notice(WishOutcome.Heal, 1));
        }

        [Test]
        public void OutcomeIsFixedPerRoomAndRoughlyWeighted()
        {
            var counts = new int[4];
            const int total = 4000;
            for (int seed = 0; seed < 200; seed++)
                for (int room = 0; room < 20; room++)
                {
                    var o = WishingWellRule.Outcome(seed, room);
                    Assert.AreEqual(o, WishingWellRule.Outcome(seed, room));
                    counts[(int)o]++;
                }
            Assert.That(counts[(int)WishOutcome.Heal] / (float)total, Is.InRange(0.30f, 0.40f));
            Assert.That(counts[(int)WishOutcome.Mana] / (float)total, Is.InRange(0.20f, 0.30f));
            Assert.That(counts[(int)WishOutcome.Jackpot] / (float)total, Is.InRange(0.15f, 0.25f));
            Assert.That(counts[(int)WishOutcome.Dud] / (float)total, Is.InRange(0.15f, 0.25f));
        }

        [Test]
        public void VerticalCombatOnlyNoOverlapAndSeen()
        {
            int runsWith = 0;
            const int seeds = 60;
            for (int seed = 0; seed < seeds; seed++)
            {
                bool any = false;
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                {
                    if (!RoomEventRule.IsWishingWellRoom(seed, room)) continue;
                    any = true;
                    Assert.IsTrue(room.IsVertical);
                    Assert.AreEqual(RoomKind.Combat, room.Kind);
                    Assert.IsFalse(RoomEventRule.IsCursedChestRoom(seed, room));
                    Assert.IsFalse(RoomEventRule.IsTreasureGoblinRoom(seed, room));
                }
                if (any) runsWith++;
            }
            Assert.That(runsWith, Is.GreaterThanOrEqualTo(seeds / 3), $"우물이 나온 판 {runsWith}/{seeds}");
        }

        [Test]
        public void DraftSwitchTurnsItOff()
        {
            DraftFeatures.Set(DraftFeature.WishingWell, false);
            for (int seed = 0; seed < 30; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                    Assert.IsFalse(RoomEventRule.IsWishingWellRoom(seed, room));
        }
    }
}
