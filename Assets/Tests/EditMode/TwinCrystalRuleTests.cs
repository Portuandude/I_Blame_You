using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 방 이벤트 쌍둥이 수정 (2026-12-08 가안, Chunks/TwinCrystalRule): 베기 + 마법으로 Window초 안에 맞혀야 풀리고,
    // 좌우 전투 방에만, 다른 방 이벤트와 겹치지 않게, 판마다 한 번쯤은 나온다.
    public class TwinCrystalRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void MeleeAndMagicInsideWindowSolves()
        {
            var pair = new TwinCrystalPair();
            Assert.IsFalse(pair.Hit(0, CrystalHit.Melee, 1f));
            Assert.IsTrue(pair.IsPrimed(0, 1.5f));
            Assert.IsTrue(pair.Hit(1, CrystalHit.Magic, 1f + TwinCrystalRule.Window - 0.01f));
            Assert.IsTrue(pair.Solved);
            Assert.IsFalse(pair.Hit(0, CrystalHit.Magic, 1.9f), "풀린 뒤에는 다시 풀리지 않는다");
            Assert.IsFalse(pair.IsPrimed(0, 1.5f));
        }

        [Test]
        public void SameKindOrLateDoesNotSolve()
        {
            var pair = new TwinCrystalPair();
            pair.Hit(0, CrystalHit.Magic, 1f);
            Assert.IsFalse(pair.Hit(1, CrystalHit.Magic, 1.1f), "벨 혼자 둘 다");
            pair = new TwinCrystalPair();
            pair.Hit(0, CrystalHit.Melee, 1f);
            Assert.IsFalse(pair.Hit(1, CrystalHit.Melee, 1.1f), "아루 혼자 둘 다");
            pair = new TwinCrystalPair();
            pair.Hit(0, CrystalHit.Melee, 1f);
            Assert.IsFalse(pair.Hit(1, CrystalHit.Magic, 1f + TwinCrystalRule.Window + 0.05f), "늦음");
            Assert.IsFalse(pair.IsPrimed(0, 1f + TwinCrystalRule.Window + 0.05f));
            Assert.IsTrue(pair.Hit(0, CrystalHit.Melee, 2f), "늦은 쪽이 기다리는 동안 다시 베면 풀린다");
        }

        [Test]
        public void SameCrystalTwiceDoesNotSolve()
        {
            var pair = new TwinCrystalPair();
            pair.Hit(0, CrystalHit.Melee, 1f);
            Assert.IsFalse(pair.Hit(0, CrystalHit.Magic, 1.1f));
            Assert.IsFalse(pair.Solved);
        }

        [Test]
        public void GoldGrowsByStage()
        {
            Assert.AreEqual(10, TwinCrystalRule.GoldFor(1));
            Assert.AreEqual(30, TwinCrystalRule.GoldFor(5));
            Assert.AreEqual(30, TwinCrystalRule.GoldFor(9));
            Assert.AreEqual(10, TwinCrystalRule.GoldFor(0));
        }

        [Test]
        public void OnlyHorizontalEventRoomsWithoutOtherEventsAndMostRunsHaveOne()
        {
            int runsWith = 0;
            const int seeds = 60;
            for (int seed = 0; seed < seeds; seed++)
            {
                bool any = false;
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                {
                    if (!RoomEventRule.IsTwinCrystalRoom(seed, room)) continue;
                    any = true;
                    Assert.IsFalse(room.IsVertical);
                    Assert.IsTrue(RoomEventRule.IsEventRoom(room));
                    Assert.IsFalse(RoomEventRule.IsTreasureGoblinRoom(seed, room));
                    Assert.IsFalse(RoomEventRule.IsCursedChestRoom(seed, room));
                    Assert.GreaterOrEqual(RoomEventRule.Depth(room), TwinCrystalRule.MinDifficulty);
                }
                if (any) runsWith++;
            }
            Assert.GreaterOrEqual(runsWith, seeds / 3, "판 셋 중 하나 이상은 쌍둥이 수정을 만난다");
        }

        [Test]
        public void DraftOffRemovesRooms()
        {
            DraftFeatures.Set(DraftFeature.TwinCrystals, false);
            for (int seed = 0; seed < 20; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                    Assert.IsFalse(RoomEventRule.IsTwinCrystalRoom(seed, room));
        }
    }
}
