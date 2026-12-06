using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 걸어 다니는 쉼터 자리·범위 (RestAreaRule, HubRoomRule)
    public class RestAreaRuleTests
    {
        [Test]
        public void Spots_LeftToRight_InsideWalls_NoOverlap()
        {
            float previous = RestAreaRule.WallWidth;
            for (int i = 0; i < RestAreaRule.SpotCount; i++)
            {
                float x = RestAreaRule.SpotX((RestAreaSpot)i);
                Assert.Greater(x - RestAreaRule.InteractHalfWidth, previous, ((RestAreaSpot)i).ToString());
                previous = x + RestAreaRule.InteractHalfWidth;
            }
            Assert.Less(previous, RestAreaRule.Cols - RestAreaRule.WallWidth);
        }

        [Test]
        public void SpotAt_EachSpot_AndGapsAreNone()
        {
            for (int i = 0; i < RestAreaRule.SpotCount; i++)
            {
                var spot = (RestAreaSpot)i;
                float x = RestAreaRule.SpotX(spot);
                Assert.AreEqual(spot, RestAreaRule.SpotAt(x));
                Assert.AreEqual(RestAreaSpot.None, RestAreaRule.SpotAt(x - RestAreaRule.InteractHalfWidth - 0.05f));
                StringAssert.StartsWith("[W]", RestAreaRule.Prompt(spot));
            }
        }

        [Test]
        public void Start_NotInFrontOfSpring()
        {
            Assert.AreEqual(RestAreaSpot.None, RestAreaRule.SpotAt(RestAreaRule.StartX));
            Assert.Less(RestAreaRule.StartX, RestAreaRule.SpotX(RestAreaSpot.Spring));
        }

        [Test]
        public void Origin_FarFromStageGridAndPlaza()
        {
            Assert.Less(RestAreaRule.OriginX + RestAreaRule.Cols, -100f);
            Assert.Less(RestAreaRule.OriginY + RestAreaRule.ViewHeight, -100f);
            // 광장과 세로로 겹치지 않는다
            Assert.Less(RestAreaRule.OriginY + RestAreaRule.ViewHeight + 24f, CityPlazaRule.OriginY + 1f);
        }

        [Test]
        public void HubRoomRule_NullOrEmpty_IsNone()
        {
            Assert.AreEqual(-1, HubRoomRule.SpotAt(3f, null, 1f));
            Assert.AreEqual(-1, HubRoomRule.SpotAt(3f, new float[0], 1f));
            Assert.AreEqual(1, HubRoomRule.SpotAt(10f, new[] { 2f, 10.5f }, 1f));
        }
    }
}
