using System;
using System.Collections.Generic;

namespace IBlameYou.Player
{
    // 장비 데이터·계산 (순수 C#, Docs/EquipmentDesign.md 3~6절). 적용(PlayerEquipment)·UI는 따로.
    // 장비는 A/B 공용 한 벌: 로브(방어)·지팡이(공격)·신발(이동) 부위마다 하나씩, 판이 끝나면 사라진다.
    public enum EquipSlot
    {
        Robe,
        Staff,
        Shoes
    }

    public enum EquipmentId
    {
        ApprenticeRobe,
        MossRobe,
        MistRobe,
        FlameRobe,
        WoodStaff,
        EmberStaff,
        DropletStaff,
        WhirlStaff,
        ClothShoes,
        FeatherShoes,
        MudBoots,
        BoltShoes,
        // 2026-12-05 장비 종류 늘리기 (C6 "수식어 대신 장비 종류를 늘린다", 가안). 저장이 번호로 남으므로 늘 뒤에 붙인다.
        StarRobe,
        StoneRobe,
        PebbleStaff,
        CrystalStaff,
        MonkSandals,
        GaleShoes,
        // 2026-12-06 장비 종류 늘리기 둘째 묶음 (C6, 가안): 부위마다 2종 더, 지금 있는 능력치만 써서 조합을 넓힘
        DownCape,
        BreezeRobe,
        ThornStaff,
        SeaBreezeStaff,
        SandBoots,
        SparkShoes,
        // 2026-12-06 셋째 묶음 (C6, 가안): 숲(스테이지 2) 느낌 이름, 지금 있는 능력치만 써서 아직 없던 조합
        WargCloak,
        LanternRobe,
        BoneStaff,
        IcicleStaff,
        VineSandals,
        WebbedShoes
    }

    // 속성 능력치는 Element 순서(불, 물, 바람, 땅)로 붙여 둔다: FireDamage + 속성 번호.
    public enum EquipStat
    {
        Defense,          // StatBlock.defense
        MaxHealth,        // HealthSystem.AddMax
        PhysicalDamage,   // StatBlock.physicalDamage
        CritChance,       // StatBlock.critChance (비율, 0.03 = 3%)
        MaxMana,          // ManaSystem.AddMax
        MoveSpeed,        // CombatStats.MoveSpeedMultiplier에 더함 (비율)
        MaxStamina,       // StaminaSystem.AddMax
        FireDamage,
        WaterDamage,
        WindDamage,
        EarthDamage,
        FireDefense,
        WaterDefense,
        WindDefense,
        EarthDefense,
        MagicPower,       // CombatStats.MagicDamageMultiplier에 더함 (비율). 별빛 로브·수정 지팡이 (2026-12-05)
        ManaCost          // ManaSystem.EquipCostBonus에 더함 (비율, 음수가 좋음). 수도승 샌들 (2026-12-05)
    }

    public struct StatValue
    {
        public EquipStat Stat;
        public float Value;

        public StatValue(EquipStat stat, float value)
        {
            Stat = stat;
            Value = value;
        }
    }

    public sealed class EquipmentDef
    {
        public EquipmentId Id;
        public EquipSlot Slot;
        public string Name;
        public int BasePrice;
        public StatValue[] Stats;
    }

    public static class EquipmentBook
    {
        private static readonly EquipmentDef[] Defs =
        {
            Def(EquipmentId.ApprenticeRobe, EquipSlot.Robe, "견습생 로브", 30, S(EquipStat.Defense, 4)),
            Def(EquipmentId.MossRobe, EquipSlot.Robe, "이끼 로브", 45, S(EquipStat.Defense, 3), S(EquipStat.MaxHealth, 10), S(EquipStat.EarthDefense, 10)),
            Def(EquipmentId.MistRobe, EquipSlot.Robe, "물안개 로브", 50, S(EquipStat.Defense, 3), S(EquipStat.WaterDefense, 12), S(EquipStat.FireDefense, 6)),
            Def(EquipmentId.FlameRobe, EquipSlot.Robe, "불꽃 술 로브", 55, S(EquipStat.Defense, 5), S(EquipStat.FireDefense, 12)),
            Def(EquipmentId.WoodStaff, EquipSlot.Staff, "나무 지팡이", 30, S(EquipStat.PhysicalDamage, 3)),
            Def(EquipmentId.EmberStaff, EquipSlot.Staff, "불씨 지팡이", 50, S(EquipStat.PhysicalDamage, 1), S(EquipStat.FireDamage, 5)),
            Def(EquipmentId.DropletStaff, EquipSlot.Staff, "물방울 지팡이", 50, S(EquipStat.MaxMana, 10), S(EquipStat.WaterDamage, 5)),
            Def(EquipmentId.WhirlStaff, EquipSlot.Staff, "회오리 지팡이", 60, S(EquipStat.CritChance, 0.03f), S(EquipStat.WindDamage, 4), S(EquipStat.EarthDamage, 2)),
            Def(EquipmentId.ClothShoes, EquipSlot.Shoes, "헝겊 신발", 30, S(EquipStat.MoveSpeed, 0.04f)),
            Def(EquipmentId.FeatherShoes, EquipSlot.Shoes, "깃털 신발", 45, S(EquipStat.MoveSpeed, 0.03f), S(EquipStat.MaxStamina, 10), S(EquipStat.WindDefense, 8)),
            Def(EquipmentId.MudBoots, EquipSlot.Shoes, "진흙 장화", 45, S(EquipStat.MaxStamina, 20), S(EquipStat.EarthDefense, 8), S(EquipStat.WaterDefense, 4)),
            Def(EquipmentId.BoltShoes, EquipSlot.Shoes, "번개 신발", 60, S(EquipStat.MoveSpeed, 0.05f), S(EquipStat.CritChance, 0.02f)),
            // 2026-12-05 새 장비 6종 (가안, Docs/EquipmentDesign.md 3절): 마법 공격·마나 소모(지금껏 주는 장비가 없던 능력치)와 땅 피해 지팡이
            Def(EquipmentId.StarRobe, EquipSlot.Robe, "별빛 로브", 60, S(EquipStat.Defense, 2), S(EquipStat.MaxMana, 15), S(EquipStat.MagicPower, 0.04f)),
            Def(EquipmentId.StoneRobe, EquipSlot.Robe, "바위 비늘 로브", 60, S(EquipStat.Defense, 6), S(EquipStat.EarthDefense, 8), S(EquipStat.WindDefense, 6)),
            Def(EquipmentId.PebbleStaff, EquipSlot.Staff, "조약돌 지팡이", 50, S(EquipStat.PhysicalDamage, 1), S(EquipStat.EarthDamage, 5)),
            Def(EquipmentId.CrystalStaff, EquipSlot.Staff, "수정 지팡이", 65, S(EquipStat.MagicPower, 0.08f)),
            Def(EquipmentId.MonkSandals, EquipSlot.Shoes, "수도승 샌들", 55, S(EquipStat.MaxStamina, 10), S(EquipStat.ManaCost, -0.06f)),
            Def(EquipmentId.GaleShoes, EquipSlot.Shoes, "돌개바람 신발", 55, S(EquipStat.MoveSpeed, 0.04f), S(EquipStat.WindDamage, 3)),
            // 2026-12-06 둘째 묶음 (가안): 체력 몰기·치명타 몰기·두 속성 피해·땅/불 신발
            Def(EquipmentId.DownCape, EquipSlot.Robe, "솜털 망토", 45, S(EquipStat.Defense, 2), S(EquipStat.MaxHealth, 20)),
            Def(EquipmentId.BreezeRobe, EquipSlot.Robe, "바람결 로브", 55, S(EquipStat.Defense, 3), S(EquipStat.WindDefense, 12), S(EquipStat.MoveSpeed, 0.02f)),
            Def(EquipmentId.ThornStaff, EquipSlot.Staff, "가시나무 지팡이", 60, S(EquipStat.PhysicalDamage, 2), S(EquipStat.CritChance, 0.04f)),
            Def(EquipmentId.SeaBreezeStaff, EquipSlot.Staff, "바닷바람 지팡이", 55, S(EquipStat.WaterDamage, 3), S(EquipStat.WindDamage, 3)),
            Def(EquipmentId.SandBoots, EquipSlot.Shoes, "모래 장화", 50, S(EquipStat.MaxStamina, 10), S(EquipStat.EarthDamage, 3), S(EquipStat.EarthDefense, 6)),
            Def(EquipmentId.SparkShoes, EquipSlot.Shoes, "불똥 신발", 50, S(EquipStat.MoveSpeed, 0.03f), S(EquipStat.FireDamage, 3)),
            // 2026-12-06 셋째 묶음 (가안): 기력 로브·마나+불 로브·물리+땅 지팡이·물+치명타 지팡이·기력 몰기 신발·물 신발
            Def(EquipmentId.WargCloak, EquipSlot.Robe, "와르그 털 망토", 55, S(EquipStat.Defense, 4), S(EquipStat.MaxStamina, 10), S(EquipStat.MoveSpeed, 0.02f)),
            Def(EquipmentId.LanternRobe, EquipSlot.Robe, "등불지기 로브", 55, S(EquipStat.MaxMana, 10), S(EquipStat.FireDamage, 2), S(EquipStat.FireDefense, 6)),
            Def(EquipmentId.BoneStaff, EquipSlot.Staff, "코볼트 뼈 지팡이", 55, S(EquipStat.PhysicalDamage, 2), S(EquipStat.EarthDamage, 3)),
            Def(EquipmentId.IcicleStaff, EquipSlot.Staff, "고드름 지팡이", 60, S(EquipStat.WaterDamage, 4), S(EquipStat.CritChance, 0.02f)),
            Def(EquipmentId.VineSandals, EquipSlot.Shoes, "덩굴 짚신", 45, S(EquipStat.MaxStamina, 15), S(EquipStat.EarthDefense, 5)),
            Def(EquipmentId.WebbedShoes, EquipSlot.Shoes, "물갈퀴 신발", 55, S(EquipStat.MoveSpeed, 0.03f), S(EquipStat.WaterDefense, 8), S(EquipStat.WaterDamage, 2))
        };

        // 아이콘 그림 이름 (Resources/UI/HUD/Equipment/<이름>.png). 새 장비 그림은 pixelfx 시안을 사람이 확인하기 전까지 같은 부위 비슷한 장비 그림을 빌려 쓴다.
        public static EquipmentId IconId(EquipmentId id)
        {
            switch (id)
            {
                case EquipmentId.StarRobe: return EquipmentId.MistRobe;
                case EquipmentId.StoneRobe: return EquipmentId.MossRobe;
                case EquipmentId.PebbleStaff: return EquipmentId.WoodStaff;
                case EquipmentId.CrystalStaff: return EquipmentId.DropletStaff;
                case EquipmentId.MonkSandals: return EquipmentId.ClothShoes;
                case EquipmentId.GaleShoes: return EquipmentId.FeatherShoes;
                case EquipmentId.DownCape: return EquipmentId.ApprenticeRobe;
                case EquipmentId.BreezeRobe: return EquipmentId.MistRobe;
                case EquipmentId.ThornStaff: return EquipmentId.WhirlStaff;
                case EquipmentId.SeaBreezeStaff: return EquipmentId.DropletStaff;
                case EquipmentId.SandBoots: return EquipmentId.MudBoots;
                case EquipmentId.SparkShoes: return EquipmentId.BoltShoes;
                case EquipmentId.WargCloak: return EquipmentId.ApprenticeRobe;
                case EquipmentId.LanternRobe: return EquipmentId.FlameRobe;
                case EquipmentId.BoneStaff: return EquipmentId.WoodStaff;
                case EquipmentId.IcicleStaff: return EquipmentId.DropletStaff;
                case EquipmentId.VineSandals: return EquipmentId.ClothShoes;
                case EquipmentId.WebbedShoes: return EquipmentId.FeatherShoes;
                default: return id;
            }
        }

        public static IReadOnlyList<EquipmentDef> All => Defs;

        public static EquipmentDef Get(EquipmentId id) => Defs[(int)id];

        public static List<EquipmentDef> OfSlot(EquipSlot slot)
        {
            var list = new List<EquipmentDef>();
            foreach (var def in Defs) if (def.Slot == slot) list.Add(def);
            return list;
        }

        // 비율 능력치 (소수 그대로 곱함, 표시는 %). 나머지는 정수로 반올림한다.
        public static bool IsPercent(EquipStat stat) =>
            stat == EquipStat.CritChance || stat == EquipStat.MoveSpeed || stat == EquipStat.MagicPower || stat == EquipStat.ManaCost;

        // 낮을수록 좋은 능력치 (비교 색을 거꾸로).
        public static bool LowerIsBetter(EquipStat stat) => stat == EquipStat.ManaCost;

        // 속성 능력치면 Element 번호(불 0, 물 1, 바람 2, 땅 3), 아니면 -1.
        public static int ElementIndex(EquipStat stat)
        {
            if (stat >= EquipStat.FireDamage && stat <= EquipStat.EarthDamage) return stat - EquipStat.FireDamage;
            if (stat >= EquipStat.FireDefense && stat <= EquipStat.EarthDefense) return stat - EquipStat.FireDefense;
            return -1;
        }

        public static string StatName(EquipStat stat)
        {
            switch (stat)
            {
                case EquipStat.Defense: return "방어력";
                case EquipStat.MaxHealth: return "최대 체력";
                case EquipStat.PhysicalDamage: return "물리 피해";
                case EquipStat.CritChance: return "치명타 확률";
                case EquipStat.MaxMana: return "최대 마나";
                case EquipStat.MoveSpeed: return "이동속도";
                case EquipStat.MaxStamina: return "기력";
                case EquipStat.FireDamage: return "불 피해";
                case EquipStat.WaterDamage: return "물 피해";
                case EquipStat.WindDamage: return "바람 피해";
                case EquipStat.EarthDamage: return "땅 피해";
                case EquipStat.FireDefense: return "불 방어";
                case EquipStat.WaterDefense: return "물 방어";
                case EquipStat.WindDefense: return "바람 방어";
                case EquipStat.EarthDefense: return "땅 방어";
                case EquipStat.MagicPower: return "마법 공격";
                case EquipStat.ManaCost: return "마나 소모";
                default: return stat.ToString();
            }
        }

        // "방어력 +4", "이동속도 +5%"
        public static string Describe(StatValue value)
        {
            if (IsPercent(value.Stat))
            {
                double pct = Math.Round(value.Value * 100.0, 1, MidpointRounding.AwayFromZero);
                return $"{StatName(value.Stat)} {(pct >= 0 ? "+" : "")}{pct:0.#}%";
            }

            return $"{StatName(value.Stat)} {(value.Value >= 0 ? "+" : "")}{value.Value:0}";
        }

        private static EquipmentDef Def(EquipmentId id, EquipSlot slot, string name, int price, params StatValue[] stats) =>
            new EquipmentDef { Id = id, Slot = slot, Name = name, BasePrice = price, Stats = stats };

        private static StatValue S(EquipStat stat, float value) => new StatValue(stat, value);
    }
}
