using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 방 이벤트 도전 석판 (2026-12-08 가안, Chunks/ChallengeTabletRule): 좌우 일반 전투 방만, 가운데 자리를 쓰는 저주 상자·피의 제단과 겹치지 않음, 골드는 스테이지마다.
    public class ChallengeTabletRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void GoldAndOptions()
        {
            Assert.AreEqual(20, ChallengeTabletRule.GoldFor(1));
            Assert.AreEqual(60, ChallengeTabletRule.GoldFor(5));
            var options = ChallengeTabletRule.Options(2);
            Assert.AreEqual(2, options.Length);
            StringAssert.Contains("30", options[ChallengeTabletRule.AcceptChoice]);
            StringAssert.Contains("1.5", options[ChallengeTabletRule.AcceptChoice]);
        }

        [Test]
        public void PlainHorizontalArenaOnlyNoOverlapAndSeen()
        {
            int runsWith = 0;
            const int seeds = 60;
            for (int seed = 0; seed < seeds; seed++)
            {
                bool any = false;
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                {
                    if (!RoomEventRule.IsChallengeTabletRoom(seed, room)) continue;
                    any = true;
                    Assert.IsFalse(room.IsVertical);
                    Assert.AreEqual(RoomKind.Combat, room.Kind);
                    Assert.AreEqual(ChunkKind.Arena, room.Chunk);
                    Assert.IsFalse(RoomEventRule.IsBloodAltarRoom(seed, room));
                    Assert.IsFalse(RoomEventRule.IsCursedChestRoom(seed, room));
                }
                if (any) runsWith++;
            }
            Assert.GreaterOrEqual(runsWith, seeds / 6, "여섯 판에 한 번 이상은 만난다");
        }

        [Test]
        public void DraftOffRemovesTablets()
        {
            DraftFeatures.Set(DraftFeature.ChallengeTablet, false);
            for (int seed = 0; seed < 20; seed++)
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f).Rooms)
                    Assert.IsFalse(RoomEventRule.IsChallengeTabletRoom(seed, room));
        }
    }
}
