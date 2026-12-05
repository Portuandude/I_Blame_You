using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 선악도 방 이벤트 가안 (AlignmentRoomRule). 모양 검사는 RoomLayoutTests.AlignmentRoomEventsAreWellFormed
    public class AlignmentEventTests
    {
        [Test]
        public void UniqueTitles_AndEvilPaysAtLeastAsMuchAsGood()
        {
            // 선한 쪽은 대가가 있거나 보상이 없고, 악한 쪽은 당장 이득이 있다 (골드 + 체력% × 100으로 견줌)
            var titles = new System.Collections.Generic.HashSet<string>();
            foreach (var e in AlignmentRoomRule.Events)
            {
                Assert.IsTrue(titles.Add(e.Title), e.Title);
                AlignmentRoomRule.Option best = e.Options[0], worst = e.Options[0];
                foreach (var o in e.Options)
                {
                    if (o.Alignment > best.Alignment) best = o;
                    if (o.Alignment < worst.Alignment) worst = o;
                }
                float goodGain = best.Gold + best.HealthPct * 100f;
                float evilGain = worst.Gold + worst.HealthPct * 100f;
                Assert.GreaterOrEqual(evilGain, goodGain, e.Title);
            }
        }

        [Test]
        public void TenEvents_AllReachable()
        {
            Assert.GreaterOrEqual(AlignmentRoomRule.Events.Length, 10, "2026-12-05 10개로 늘림");
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed = 0; seed < 2000; seed++) seen.Add(AlignmentRoomRule.Pick(seed * 7 + 1, seed % 13));
            Assert.AreEqual(AlignmentRoomRule.Events.Length, seen.Count);
        }
    }
}
