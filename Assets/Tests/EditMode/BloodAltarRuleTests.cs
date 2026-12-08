using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 방 이벤트 피의 제단 (2026-12-08 가안, Chunks/BloodAltarRule): 체력 25%, 1 미만으로는 못 바침, 다른 방 이벤트와 겹치지 않음.
    public class BloodAltarRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void CostIsQuarterAndNeverKills()
        {
            Assert.AreEqual(25f, BloodAltarRule.Cost(100f), 1e-4f);
            Assert.IsTrue(BloodAltarRule.CanOffer(100f, 100f));
            Assert.IsTrue(BloodAltarRule.CanOffer(26f, 100f));
            Assert.IsFalse(BloodAltarRule.CanOffer(25.5f, 100f), "바치고 1 미만");
            Assert.IsFalse(BloodAltarRule.CanOffer(10f, 100f));
        }

        [Test]
        public void RelicKeyDoesNotCollideWithRooms()
        {
            Assert.Greater(BloodAltarRule.RelicKey(0), 5 * 4 * 8);
            Assert.AreNotEqual(BloodAltarRule.RelicKey(3), BloodAltarRule.RelicKey(4));
        }

        [Test]
        public void HorizontalOnlyNoOverlapAndSometimesSeen()
        {
            int runsWith = 0;
            const int seeds = 60;
            for (int seed = 0; seed < seeds; seed++)
            {
                bool any = false;
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                {
                    if (!RoomEventRule.IsBloodAltarRoom(seed, room)) continue;
                    any = true;
                    Assert.IsFalse(room.IsVertical);
                    Assert.IsFalse(RoomEventRule.IsTwinCrystalRoom(seed, room));
                    Assert.IsFalse(RoomEventRule.IsTreasureGoblinRoom(seed, room));
                    Assert.IsFalse(RoomEventRule.IsCursedChestRoom(seed, room));
                    Assert.GreaterOrEqual(RoomEventRule.Depth(room), BloodAltarRule.MinDifficulty);
                }
                if (any) runsWith++;
            }
            Assert.GreaterOrEqual(runsWith, seeds / 6, "여섯 판에 한 번 이상은 만난다");
            Assert.Less(runsWith, seeds, "모든 판에 나오지는 않는다");
        }

        [Test]
        public void DraftOffRemovesAltars()
        {
            DraftFeatures.Set(DraftFeature.BloodAltar, false);
            for (int seed = 0; seed < 20; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                    Assert.IsFalse(RoomEventRule.IsBloodAltarRoom(seed, room));
        }
    }
}
