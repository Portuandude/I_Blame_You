using System;
using System.Collections.Generic;

namespace IBlameYou.Player
{
    // 마을 식당 음식 (Docs/EquipmentDesign.md 10절). 골드로 체력·마나 관련 런 도움을 산다.
    // 한 번 방문(마을 방에 들어올 때마다 새 방문)에 종류별 한 번만 산다 (연속 회복 남용 방지).
    // UnityEngine 없이 돌아서 가격·효과 범위·방문 규칙을 EditMode 테스트로 고정한다. 실제 적용은 UI/SkillHUD.Village.cs.
    public enum FoodId
    {
        WarmSoup,    // 따끈한 수프: 체력 즉시 회복 (최대 체력 비율)
        StarTea,     // 별빛 차: 마나 즉시 가득
        MushroomStew, // 버섯 스튜: 최대 체력 + (이번 판)
        HoneyDumpling, // 꿀 경단: 마나 재생 + (이번 판)
        Lunchbox,    // 든든한 도시락: 다음 전투 구역을 돌파할 때까지 받는 피해 -
        // 오늘의 특식 (2026-12-08 자동 개발 가안): 스테이지마다 하나, 이번 스테이지 동안 능력치 + (VillageFood.Specials)
        SpicyStirFry,
        ChilledNoodles,
        BreezeRiceCake,
        RoastPotato,
        MeatSkewer,
        ManaCream,
        LuckyCookie
    }

    public enum FoodEffect
    {
        HealRatio,      // 최대 체력 × Value 회복
        ManaFull,       // 마나 가득
        MaxHealth,      // 최대 체력 + Value (현재 체력도 같이)
        ManaRegen,      // 마나 재생 배율 + Value
        DamageCut,      // 받는 피해 × (1 - Value), 다음 전투 구역 돌파까지
        StageBuff       // 오늘의 특식: Buffs 능력치를 이번 스테이지 동안 (스테이지를 넘으면 새 플레이어라 저절로 사라진다)
    }

    public sealed class FoodInfo
    {
        public readonly FoodId Id;
        public readonly string Name;
        public readonly FoodEffect Effect;
        public readonly float Value;
        public readonly int Price;
        public readonly StatValue[] Buffs; // StageBuff만. 나머지는 빈 배열

        public FoodInfo(FoodId id, string name, FoodEffect effect, float value, int price)
            : this(id, name, effect, value, price, new StatValue[0])
        {
        }

        private FoodInfo(FoodId id, string name, FoodEffect effect, float value, int price, StatValue[] buffs)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Value = value;
            Price = price;
            Buffs = buffs ?? new StatValue[0];
        }

        // 오늘의 특식: 이번 스테이지 동안 붙는 능력치
        public static FoodInfo Special(FoodId id, string name, int price, params StatValue[] buffs) =>
            new FoodInfo(id, name, FoodEffect.StageBuff, 0f, price, buffs);

        public bool IsSpecial => Effect == FoodEffect.StageBuff;

        // 메뉴판 한 줄 설명
        public string Describe()
        {
            switch (Effect)
            {
                case FoodEffect.HealRatio: return $"체력 {Math.Round(Value * 100f)}% 회복";
                case FoodEffect.ManaFull: return "마나 가득";
                case FoodEffect.MaxHealth: return $"최대 체력 +{Math.Round(Value)} (이번 판)";
                case FoodEffect.ManaRegen: return $"마나 재생 +{Math.Round(Value * 100f)}% (이번 판)";
                case FoodEffect.DamageCut: return $"다음 전투 구역 돌파까지 받는 피해 -{Math.Round(Value * 100f)}%";
                case FoodEffect.StageBuff:
                {
                    var parts = new string[Buffs.Length];
                    for (int i = 0; i < Buffs.Length; i++) parts[i] = EquipmentBook.Describe(Buffs[i]);
                    return string.Join(", ", parts) + " (이번 스테이지)";
                }
                default: return "";
            }
        }
    }

    public static class VillageFood
    {
        private static readonly FoodInfo[] Menu =
        {
            new FoodInfo(FoodId.WarmSoup, "따끈한 수프", FoodEffect.HealRatio, 0.3f, 20),
            new FoodInfo(FoodId.StarTea, "별빛 차", FoodEffect.ManaFull, 1f, 15),
            new FoodInfo(FoodId.MushroomStew, "버섯 스튜", FoodEffect.MaxHealth, 15f, 45),
            new FoodInfo(FoodId.HoneyDumpling, "꿀 경단", FoodEffect.ManaRegen, 0.15f, 40),
            new FoodInfo(FoodId.Lunchbox, "든든한 도시락", FoodEffect.DamageCut, 0.2f, 30),
        };

        // 오늘의 특식 (2026-12-08 자동 개발 가안): 마을 식당 메뉴판 맨 아래 여섯째 줄. 스테이지 시드로 하나를 골라
        // 그 스테이지 마을에서는 늘 같은 특식이 나온다. 효과는 이번 스테이지 동안만이고, 한 스테이지에 한 번만 먹는다
        // (다시 들어와도 또 못 먹음 — RestaurantVisit). 값은 장비 하나보다 싸고 효과는 장비 한 부위 정도.
        private static readonly FoodInfo[] SpecialMenu =
        {
            FoodInfo.Special(FoodId.SpicyStirFry, "매콤 고추 볶음", 35, S(EquipStat.FireDamage, 6f)),
            FoodInfo.Special(FoodId.ChilledNoodles, "시원한 냉국수", 35, S(EquipStat.WaterDamage, 6f)),
            FoodInfo.Special(FoodId.BreezeRiceCake, "바람 솔솔 떡", 40, S(EquipStat.WindDamage, 4f), S(EquipStat.MoveSpeed, 0.04f)),
            FoodInfo.Special(FoodId.RoastPotato, "포슬 감자구이", 35, S(EquipStat.EarthDamage, 6f)),
            FoodInfo.Special(FoodId.MeatSkewer, "용사 꼬치", 35, S(EquipStat.PhysicalDamage, 3f)),
            FoodInfo.Special(FoodId.ManaCream, "마력 버섯 크림", 40, S(EquipStat.MagicPower, 0.08f)),
            FoodInfo.Special(FoodId.LuckyCookie, "네잎 쿠키", 40, S(EquipStat.CritChance, 0.05f)),
        };

        private static StatValue S(EquipStat stat, float value) => new StatValue { Stat = stat, Value = value };

        // 기본 메뉴 다섯 (특식 빼고)
        public static IReadOnlyList<FoodInfo> All => Menu;
        public static int Count => Menu.Length;
        public static IReadOnlyList<FoodInfo> Specials => SpecialMenu;

        // 이 스테이지(시드)의 특식
        public static FoodInfo SpecialFor(int stageSeed)
        {
            unchecked
            {
                uint h = (uint)stageSeed * 2654435761u;
                h ^= h >> 16;
                h *= 2246822507u;
                h ^= h >> 13;
                return SpecialMenu[h % (uint)SpecialMenu.Length];
            }
        }

        // 메뉴판 줄: 기본 다섯 + 이 스테이지 특식
        public static FoodInfo[] MenuFor(int stageSeed)
        {
            var list = new FoodInfo[Menu.Length + 1];
            Array.Copy(Menu, list, Menu.Length);
            list[Menu.Length] = SpecialFor(stageSeed);
            return list;
        }

        public static FoodInfo Get(FoodId id)
        {
            foreach (var food in Menu) if (food.Id == id) return food;
            foreach (var food in SpecialMenu) if (food.Id == id) return food;
            throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    // 살 수 있는지 (UI 버튼 회색·안내 문구)
    public enum FoodBuyCheck
    {
        Ok,
        AlreadyBought,  // 이번 방문에 이미 삼
        NotEnoughGold,
        NoEffect        // 지금 먹어도 소용없음 (체력·마나가 이미 가득)
    }

    // 마을·쉼터 값 배율 (NPC 평판 ReputationRule.PriceRate: 호의면 1 아래 할인, 경계·등을 돌림이면 1 위 웃돈).
    // rate = 1이면 그대로. 반올림(.5 올림)하고, 값이 있던 물건은 1골드 아래로 내려가지 않는다. NaN·음수 배율은 0으로 본다.
    public static class VillagePrice
    {
        public static int Apply(int price, float rate)
        {
            if (price <= 0 || rate == 1f) return price;
            if (float.IsNaN(rate)) rate = 0f;
            return Math.Max(1, (int)Math.Round(price * (double)Math.Min(10f, Math.Max(0f, rate)), MidpointRounding.AwayFromZero));
        }
    }

    // 한 판 동안의 식당 기록: 방문 번호와 이번 방문에 산 음식. 마을 방에 새로 들어오면 BeginVisit.
    public sealed class RestaurantVisit
    {
        private readonly HashSet<FoodId> bought = new HashSet<FoodId>();

        public int Visit { get; private set; } = -1;

        // visit이 지난 방문과 다르면 산 기록을 비운다 (같은 방문 번호면 그대로 = 창을 닫았다 열어도 다시 못 삼).
        public void BeginVisit(int visit)
        {
            if (visit == Visit) return;
            Visit = visit;
            bought.Clear();
        }

        public bool Bought(FoodId id) => bought.Contains(id);

        // gold: 쓸 수 있는 골드. healthFull/manaFull: 회복 음식이 소용없는지.
        // priceRate: 값 배율 (VillagePrice.Apply, NPC 평판).
        // specialEaten: 이번 스테이지에 오늘의 특식을 이미 먹었는지 (특식은 방문이 아니라 스테이지마다 한 번 — 플레이어에 붙은 효과로 판단, StageMeal)
        public FoodBuyCheck Check(FoodId id, int gold, bool healthFull, bool manaFull, float priceRate = 1f, bool specialEaten = false)
        {
            if (bought.Contains(id)) return FoodBuyCheck.AlreadyBought;
            var food = VillageFood.Get(id);
            if (food.IsSpecial && specialEaten) return FoodBuyCheck.AlreadyBought;
            if (food.Effect == FoodEffect.HealRatio && healthFull) return FoodBuyCheck.NoEffect;
            if (food.Effect == FoodEffect.ManaFull && manaFull) return FoodBuyCheck.NoEffect;
            if (gold < VillagePrice.Apply(food.Price, priceRate)) return FoodBuyCheck.NotEnoughGold;
            return FoodBuyCheck.Ok;
        }

        // 샀다고 기록한다. Check가 Ok가 아니면 false (아무것도 바꾸지 않음).
        public bool TryBuy(FoodId id, int gold, bool healthFull, bool manaFull, float priceRate = 1f, bool specialEaten = false)
        {
            if (Check(id, gold, healthFull, manaFull, priceRate, specialEaten) != FoodBuyCheck.Ok) return false;
            bought.Add(id);
            return true;
        }
    }
}
