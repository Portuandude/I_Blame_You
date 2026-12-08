using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 마을 식당 (Docs/EquipmentDesign.md 10절): 메뉴 표, 방문마다 종류별 한 번, 골드·소용없음 검사.
    public class VillageFoodTests
    {
        [Test]
        public void MenuMatchesDesignTable()
        {
            Assert.AreEqual(5, VillageFood.Count);
            Assert.AreEqual(20, VillageFood.Get(FoodId.WarmSoup).Price);
            Assert.AreEqual(15, VillageFood.Get(FoodId.StarTea).Price);
            Assert.AreEqual(45, VillageFood.Get(FoodId.MushroomStew).Price);
            Assert.AreEqual(40, VillageFood.Get(FoodId.HoneyDumpling).Price);
            Assert.AreEqual(30, VillageFood.Get(FoodId.Lunchbox).Price);
            foreach (var food in VillageFood.All)
            {
                Assert.That(food.Price, Is.InRange(10, 60), food.Name); // 마을에서 쓰는 50~170골드 수지 안 (11절)
                Assert.Greater(food.Value, 0f, food.Name);
                Assert.IsNotEmpty(food.Describe(), food.Name);
            }
            Assert.AreEqual("체력 30% 회복", VillageFood.Get(FoodId.WarmSoup).Describe());
            Assert.AreEqual("최대 체력 +15 (이번 판)", VillageFood.Get(FoodId.MushroomStew).Describe());
            Assert.AreEqual("마나 재생 +15% (이번 판)", VillageFood.Get(FoodId.HoneyDumpling).Describe());
            Assert.AreEqual("다음 전투 구역 돌파까지 받는 피해 -20%", VillageFood.Get(FoodId.Lunchbox).Describe());
        }

        [Test]
        public void EachFoodOncePerVisit()
        {
            var visit = new RestaurantVisit();
            visit.BeginVisit(1);
            Assert.IsTrue(visit.TryBuy(FoodId.MushroomStew, 100, false, false));
            Assert.AreEqual(FoodBuyCheck.AlreadyBought, visit.Check(FoodId.MushroomStew, 100, false, false));
            Assert.IsFalse(visit.TryBuy(FoodId.MushroomStew, 100, false, false));
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.Lunchbox, 100, false, false)); // 다른 음식은 된다
            visit.BeginVisit(1); // 창을 닫았다 열어도 같은 방문
            Assert.IsTrue(visit.Bought(FoodId.MushroomStew));
            visit.BeginVisit(2); // 마을에 다시 들어오면 새 방문
            Assert.IsFalse(visit.Bought(FoodId.MushroomStew));
            Assert.IsTrue(visit.TryBuy(FoodId.MushroomStew, 45, false, false));
        }

        [Test]
        public void GoldAndUselessChecks()
        {
            var visit = new RestaurantVisit();
            visit.BeginVisit(0);
            Assert.AreEqual(FoodBuyCheck.NotEnoughGold, visit.Check(FoodId.WarmSoup, 19, false, false));
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.WarmSoup, 20, false, false));
            Assert.AreEqual(FoodBuyCheck.NoEffect, visit.Check(FoodId.WarmSoup, 100, true, false));   // 체력 가득이면 수프는 소용없음
            Assert.AreEqual(FoodBuyCheck.NoEffect, visit.Check(FoodId.StarTea, 100, false, true));    // 마나 가득이면 차는 소용없음
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.MushroomStew, 100, true, true));      // 이번 판 효과는 가득이어도 산다
            Assert.IsFalse(visit.TryBuy(FoodId.WarmSoup, 5, false, false));
            Assert.IsFalse(visit.Bought(FoodId.WarmSoup)); // 실패하면 기록 안 함
        }
    
        // 단골 도장 (2026-11-12): 사는 값 × 배율, 반올림(.5 올림), 값이 있으면 1골드 아래로 안 내려감.
        [Test]
        public void VillagePriceDiscount()
        {
            Assert.AreEqual(20, VillagePrice.Apply(20, 1f));
            Assert.AreEqual(16, VillagePrice.Apply(20, 0.8f));
            Assert.AreEqual(36, VillagePrice.Apply(45, 0.8f));
            Assert.AreEqual(2, VillagePrice.Apply(3, 0.5f));   // 1.5 → 2
            Assert.AreEqual(1, VillagePrice.Apply(1, 0.1f));   // 1골드 아래로 안 내려감
            Assert.AreEqual(0, VillagePrice.Apply(0, 0.8f));

            var visit = new RestaurantVisit();
            visit.BeginVisit(0);
            Assert.AreEqual(FoodBuyCheck.NotEnoughGold, visit.Check(FoodId.WarmSoup, 15, false, false, 0.8f));
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.WarmSoup, 16, false, false, 0.8f)); // 20 → 16
            Assert.IsTrue(visit.TryBuy(FoodId.WarmSoup, 16, false, false, 0.8f));
        }
    

        // 오늘의 특식 (2026-12-08 가안): 메뉴판 여섯째 줄, 시드마다 정해짐, 이번 스테이지 동안 능력치, 스테이지에 한 번
        [Test]
        public void SpecialIsSixthRowAndSeedStable()
        {
            for (int seed = -50; seed < 200; seed += 7)
            {
                var menu = VillageFood.MenuFor(seed);
                Assert.AreEqual(VillageFood.Count + 1, menu.Length);
                for (int i = 0; i < VillageFood.Count; i++) Assert.AreSame(VillageFood.All[i], menu[i]);
                Assert.IsTrue(menu[menu.Length - 1].IsSpecial);
                Assert.AreSame(VillageFood.SpecialFor(seed), menu[menu.Length - 1]);
                Assert.AreSame(VillageFood.SpecialFor(seed), VillageFood.SpecialFor(seed));
            }
        }

        [Test]
        public void EverySpecialAppearsAcrossSeeds()
        {
            var seen = new System.Collections.Generic.HashSet<FoodId>();
            for (int seed = 0; seed < 500; seed++) seen.Add(VillageFood.SpecialFor(seed).Id);
            Assert.AreEqual(VillageFood.Specials.Count, seen.Count);
        }

        [Test]
        public void SpecialsHaveBuffsAndSaneValues()
        {
            foreach (var food in VillageFood.Specials)
            {
                Assert.AreEqual(FoodEffect.StageBuff, food.Effect);
                Assert.Greater(food.Buffs.Length, 0, food.Name);
                Assert.That(food.Price, Is.InRange(25, 60), food.Name);
                foreach (var b in food.Buffs) Assert.Greater(b.Value, 0f, food.Name);
                StringAssert.EndsWith("(이번 스테이지)", food.Describe());
                Assert.AreSame(food, VillageFood.Get(food.Id));
            }
            foreach (var food in VillageFood.All) Assert.IsFalse(food.IsSpecial);
            Assert.AreEqual("불 피해 +6 (이번 스테이지)", VillageFood.Get(FoodId.SpicyStirFry).Describe());
            Assert.AreEqual("바람 피해 +4, 이동속도 +4% (이번 스테이지)", VillageFood.Get(FoodId.BreezeRiceCake).Describe());
        }

        [Test]
        public void SpecialOncePerStageEvenOnNewVisit()
        {
            var visit = new RestaurantVisit();
            visit.BeginVisit(0);
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.ManaCream, 100, false, false));
            Assert.AreEqual(FoodBuyCheck.AlreadyBought, visit.Check(FoodId.ManaCream, 100, false, false, 1f, true)); // 이미 먹은 스테이지
            Assert.IsFalse(visit.TryBuy(FoodId.ManaCream, 100, false, false, 1f, true));
            Assert.AreEqual(FoodBuyCheck.Ok, visit.Check(FoodId.WarmSoup, 100, false, false, 1f, true)); // 기본 음식은 상관없음
            Assert.IsTrue(visit.TryBuy(FoodId.ManaCream, 100, false, false));
            visit.BeginVisit(1);
            Assert.AreEqual(FoodBuyCheck.AlreadyBought, visit.Check(FoodId.ManaCream, 100, false, false, 1f, true));
            Assert.AreEqual(FoodBuyCheck.NotEnoughGold, visit.Check(FoodId.ManaCream, 39, false, false));
        }
    }
}
