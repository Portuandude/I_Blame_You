using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 걸어 다니는 도시 광장 자리·범위 (CityPlazaRule)
    public class CityPlazaRuleTests
    {
        [Test]
        public void Spots_LeftToRight_InsideWalls()
        {
            float previous = CityPlazaRule.WallWidth;
            for (int i = 0; i < CityPlazaRule.SpotCount; i++)
            {
                float x = CityPlazaRule.SpotX((CityPlazaSpot)i);
                Assert.Greater(x - CityPlazaRule.InteractHalfWidth, previous, $"{(CityPlazaSpot)i} 범위가 앞 건물·벽과 겹침");
                previous = x + CityPlazaRule.InteractHalfWidth;
            }
            Assert.Less(previous, CityPlazaRule.Cols - CityPlazaRule.WallWidth, "성문 범위가 오른쪽 벽 안");
        }

        [Test]
        public void SpotAt_FindsEachSpotAtItsCenterAndEdges()
        {
            for (int i = 0; i < CityPlazaRule.SpotCount; i++)
            {
                var spot = (CityPlazaSpot)i;
                float x = CityPlazaRule.SpotX(spot);
                Assert.AreEqual(spot, CityPlazaRule.SpotAt(x));
                Assert.AreEqual(spot, CityPlazaRule.SpotAt(x - CityPlazaRule.InteractHalfWidth + 0.01f));
                Assert.AreEqual(spot, CityPlazaRule.SpotAt(x + CityPlazaRule.InteractHalfWidth - 0.01f));
                Assert.AreEqual(CityPlazaSpot.None, CityPlazaRule.SpotAt(x + CityPlazaRule.InteractHalfWidth + 0.05f));
            }
        }

        [Test]
        public void StartX_NotInFrontOfAnySpot_AndInsideRoom()
        {
            foreach (CityArrival arrival in System.Enum.GetValues(typeof(CityArrival)))
            {
                float x = CityPlazaRule.StartX(arrival);
                Assert.AreEqual(CityPlazaSpot.None, CityPlazaRule.SpotAt(x), arrival.ToString());
                Assert.Greater(x, CityPlazaRule.WallWidth + 0.5f);
                Assert.Less(x, CityPlazaRule.Cols - CityPlazaRule.WallWidth - 0.5f);
            }
        }

        [Test]
        public void AfterRun_WakesBesideTheTower()
        {
            float tower = CityPlazaRule.SpotX(CityPlazaSpot.Tower);
            float x = CityPlazaRule.StartX(CityArrival.AfterRun);
            Assert.Less(System.Math.Abs(x - tower), 4f);
            Assert.Less(CityPlazaRule.StartX(CityArrival.FromStart), CityPlazaRule.SpotX(CityPlazaSpot.Academy));
        }

        [Test]
        public void NamesAndPrompts_ForEverySpot()
        {
            for (int i = 0; i < CityPlazaRule.SpotCount; i++)
            {
                var spot = (CityPlazaSpot)i;
                Assert.IsNotEmpty(CityPlazaRule.Name(spot));
                StringAssert.StartsWith("[W]", CityPlazaRule.Prompt(spot));
            }
            Assert.AreEqual("", CityPlazaRule.Name(CityPlazaSpot.None));
        }

        [Test]
        public void Origin_FarFromStageGrid()
        {
            // 방 격자는 0 이상 좌표에 놓인다. 광장 오른쪽 끝도 음수 쪽에 남아야 출발 프레임에 겹치지 않는다
            Assert.Less(CityPlazaRule.OriginX + CityPlazaRule.Cols, -100f);
            Assert.Less(CityPlazaRule.OriginY + CityPlazaRule.ViewHeight, -100f);
        }
    }
}
