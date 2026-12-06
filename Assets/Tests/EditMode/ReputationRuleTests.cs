using IBlameYou.Player;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 선악도가 바꾸는 NPC 반응 (ReputationRule, B0 4번 — 대사·허가·가격)
    public class ReputationRuleTests
    {
        [Test]
        public void StartIsNeutral()
        {
            int start = HiddenStatsRule.StartAlignment;
            Assert.AreEqual(Reputation.Neutral, ReputationRule.From(start, start));
            Assert.AreEqual(1f, ReputationRule.PriceRate(Reputation.Neutral));
        }

        [Test]
        public void Bands_FollowAlignmentSum()
        {
            Assert.AreEqual(Reputation.Favored, ReputationRule.From(ReputationRule.FavoredFrom));
            Assert.AreEqual(Reputation.Neutral, ReputationRule.From(ReputationRule.FavoredFrom - 1));
            Assert.AreEqual(Reputation.Neutral, ReputationRule.From(ReputationRule.WaryAtMost + 1));
            Assert.AreEqual(Reputation.Wary, ReputationRule.From(ReputationRule.WaryAtMost));
            Assert.AreEqual(Reputation.Wary, ReputationRule.From(ReputationRule.HostileAtMost + 1));
            Assert.AreEqual(Reputation.Hostile, ReputationRule.From(ReputationRule.HostileAtMost));
            Assert.AreEqual(Reputation.Hostile, ReputationRule.From(-500));
            Assert.AreEqual(Reputation.Favored, ReputationRule.From(50, 40), "NPC는 두 값의 합을 본다");
            Assert.AreEqual(Reputation.Wary, ReputationRule.From(60, -25), "한쪽이 크게 악이면 합이 내려간다");
        }

        [Test]
        public void Price_DiscountForGood_SurchargeForEvil()
        {
            Assert.Less(ReputationRule.PriceRate(Reputation.Favored), 1f);
            Assert.Greater(ReputationRule.PriceRate(Reputation.Wary), 1f);
            Assert.Greater(ReputationRule.PriceRate(Reputation.Hostile), ReputationRule.PriceRate(Reputation.Wary));
            Assert.AreEqual(18, VillagePrice.Apply(20, ReputationRule.FavoredRate));
            Assert.AreEqual(23, VillagePrice.Apply(20, ReputationRule.WaryRate));
            Assert.AreEqual(26, VillagePrice.Apply(20, ReputationRule.HostileRate));
        }

        [Test]
        public void VillagePrice_Surcharge_RoundsAndClamps()
        {
            Assert.AreEqual(2, VillagePrice.Apply(1, 1.5f));   // 1.5 → 2
            Assert.AreEqual(0, VillagePrice.Apply(0, 1.3f));   // 공짜는 그대로
            Assert.AreEqual(1, VillagePrice.Apply(5, float.NaN), "NaN은 0 → 1골드 아래로는 안 내려감");
            Assert.AreEqual(100, VillagePrice.Apply(10, float.PositiveInfinity), "배율은 10배까지");
        }

        [Test]
        public void EquipmentNetCost_UsesSurcharge()
        {
            var item = new EquipmentItem(EquipmentId.MossRobe);
            Assert.AreEqual(VillagePrice.Apply(item.Price, ReputationRule.HostileRate), EquipmentShop.NetCost(item, null, ReputationRule.HostileRate));
            Assert.Greater(EquipmentShop.NetCost(item, null, ReputationRule.HostileRate), EquipmentShop.NetCost(item, null));
        }

        [Test]
        public void RestaurantRefusesOnlyWhenHostile()
        {
            Assert.IsTrue(ReputationRule.RestaurantServes(Reputation.Favored));
            Assert.IsTrue(ReputationRule.RestaurantServes(Reputation.Neutral));
            Assert.IsTrue(ReputationRule.RestaurantServes(Reputation.Wary));
            Assert.IsFalse(ReputationRule.RestaurantServes(Reputation.Hostile));
        }

        [Test]
        public void Lines_NeutralKeepsOriginal_OthersHaveText()
        {
            Assert.IsNull(ReputationRule.Lines(Reputation.Neutral, true));
            Assert.IsNull(ReputationRule.RestMerchantLine(Reputation.Neutral, 3));
            foreach (Reputation r in new[] { Reputation.Favored, Reputation.Wary, Reputation.Hostile })
            {
                foreach (bool chef in new[] { true, false })
                {
                    var lines = ReputationRule.Lines(r, chef);
                    Assert.IsNotNull(lines);
                    Assert.Greater(lines.Length, 0);
                    foreach (var l in lines) Assert.IsFalse(string.IsNullOrEmpty(l));
                    Assert.IsFalse(string.IsNullOrEmpty(ReputationRule.Greeting(r, chef)));
                }
                for (int seed = 0; seed < 5; seed++)
                    Assert.IsFalse(string.IsNullOrEmpty(ReputationRule.RestMerchantLine(r, seed)));
            }
        }
    
        [Test]
        public void CityLine_NeutralKeepsOriginal_GloomFirst()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                Assert.AreEqual(CityTalkRule.Line(CityArrival.AfterRun, seed), CityTalkRule.Line(CityArrival.AfterRun, seed, 0, Reputation.Neutral));
                Assert.AreEqual(CityTalkRule.Line(CityArrival.FirstVisit, seed), CityTalkRule.Line(CityArrival.FirstVisit, seed, 100, Reputation.Hostile), "처음 방문은 늘 설명");
                Assert.AreEqual(CityTalkRule.Line(CityArrival.FromStart, seed, 100), CityTalkRule.Line(CityArrival.FromStart, seed, 100, Reputation.Hostile), "인과율 높음이면 어두운 한마디가 먼저");
            }
            // 인과율 낮음 + 평판이 보통이 아니면 방문 둘에 한 번 평판 한마디
            Assert.AreEqual(ReputationRule.CityLine(Reputation.Hostile, true, 0), CityTalkRule.Line(CityArrival.AfterRun, 0, 0, Reputation.Hostile));
            Assert.AreEqual(CityTalkRule.Line(CityArrival.AfterRun, 2), CityTalkRule.Line(CityArrival.AfterRun, 2, 0, Reputation.Hostile));
            Assert.AreEqual(ReputationRule.CityLine(Reputation.Favored, false, 1), CityTalkRule.Line(CityArrival.FromStart, 1, 0, Reputation.Favored));
            Assert.IsNull(ReputationRule.CityLine(Reputation.Neutral, true, 0));
            Assert.IsNotNull(ReputationRule.CityLine(Reputation.Wary, false, -7), "음수 시드도");
        }
}
}
