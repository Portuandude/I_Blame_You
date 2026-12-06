using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 영혼석 색 단위 (D4·G2: 흰 1 · 파랑 5 · 빨강 10 · 황금 50)
    public class SoulStoneRuleTests
    {
        [Test]
        public void SplitUsesBiggestTiersFirst()
        {
            CollectionAssert.AreEqual(new[] { SoulStoneTier.Red, SoulStoneTier.Blue, SoulStoneTier.White }, SoulStoneRule.Split(16));
            CollectionAssert.AreEqual(new[] { SoulStoneTier.Gold }, SoulStoneRule.Split(50));
            CollectionAssert.AreEqual(new[] { SoulStoneTier.White }, SoulStoneRule.Split(1));
            Assert.AreEqual(0, SoulStoneRule.Split(0).Length);
            Assert.AreEqual(0, SoulStoneRule.Split(-3).Length);
        }

        [Test]
        public void SplitSumsWhenUnderCap()
        {
            for (int amount = 1; amount <= 200; amount++)
            {
                var stones = SoulStoneRule.Split(amount);
                int sum = 0;
                foreach (var s in stones) sum += SoulStoneRule.ValueOf(s);
                Assert.That(stones.Length, Is.InRange(1, SoulStoneRule.MaxStones));
                if (stones.Length < SoulStoneRule.MaxStones) Assert.AreEqual(amount, sum, $"{amount}");
            }
        }

        [Test]
        public void TierValuesRoundTrip()
        {
            foreach (SoulStoneTier t in System.Enum.GetValues(typeof(SoulStoneTier)))
                Assert.AreEqual(t, SoulStoneRule.TierOf(SoulStoneRule.ValueOf(t)));
            Assert.Less(SoulStoneRule.Scale(SoulStoneTier.White), SoulStoneRule.Scale(SoulStoneTier.Gold));
        }
    }
}
