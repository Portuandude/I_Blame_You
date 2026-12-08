using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 워프석 (2026-12-08 가안): 시작 방·마을·회복 샘에만, 가 본 워프석끼리 방 번호 순으로 돌아가며 옮긴다.
    public class WarpStoneRuleTests
    {
        [Test]
        public void OnlyStartVillageSpring()
        {
            Assert.IsTrue(WarpStoneRule.IsWarpRoom(RoomKind.Start));
            Assert.IsTrue(WarpStoneRule.IsWarpRoom(RoomKind.Village));
            Assert.IsTrue(WarpStoneRule.IsWarpRoom(RoomKind.Spring));
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.Combat));
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.Boss));
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.MidBoss));
            Assert.IsFalse(WarpStoneRule.IsWarpRoom(RoomKind.Treasure));
        }

        [Test]
        public void NextCyclesThroughVisited()
        {
            var warps = new[] { 7, 2, 11 };
            Assert.AreEqual(7, WarpStoneRule.Next(warps, 2, r => true));
            Assert.AreEqual(11, WarpStoneRule.Next(warps, 7, r => true));
            Assert.AreEqual(2, WarpStoneRule.Next(warps, 11, r => true)); // 끝이면 처음으로
            Assert.AreEqual(11, WarpStoneRule.Next(warps, 2, r => r != 7)); // 안 가 본 곳은 건너뜀
            Assert.AreEqual(-1, WarpStoneRule.Next(warps, 2, r => r == 2)); // 갈 곳 없음
            Assert.AreEqual(-1, WarpStoneRule.Next(new int[0], 2, r => true));
            Assert.AreEqual(-1, WarpStoneRule.Next(null, 2, r => true));
        }

        [Test]
        public void GeneratedStagesHaveStartAndVillageWarps()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var layout = RoomLayout.Generate(seed, 1200f);
                int warps = 0;
                foreach (var room in layout.Rooms) if (WarpStoneRule.IsWarpRoom(room.Kind)) warps++;
                Assert.GreaterOrEqual(warps, 2, $"seed {seed}");
            }
        }
    }
}
