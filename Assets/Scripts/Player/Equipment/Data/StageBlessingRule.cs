using System;
using System.Collections.Generic;

namespace IBlameYou.Player
{
    // 출발의 축복 (2026-12-09 자동 개발 가안, DraftFeature.StageBlessing): 시작 방 석상 앞에서 W → A·B가 몰래 고르는 선택지(다르면 룰렛)로
    // 축복 셋 중 하나를 받는다. 능력치는 이번 스테이지 동안만 (스테이지를 넘으면 플레이어를 새로 만들어 저절로 사라짐 — 오늘의 특식과 같음).
    // 어떤 셋이 나오는지는 스테이지 시드로 정해 다시 들어와도 같다. 스테이지에 한 번. 효과 크기는 오늘의 특식(장비 한 부위) 정도.
    public enum BlessingId { Sturdy, Arcane, Swift, Keen, Elemental, Amplify }

    public sealed class BlessingInfo
    {
        public readonly BlessingId Id;
        public readonly string Name;
        public readonly StatValue[] Stats;
        private readonly string summary; // 능력치가 많아 줄이 길어질 때 대신 쓰는 짧은 설명 (없으면 능력치를 늘어놓음)

        public BlessingInfo(BlessingId id, string name, params StatValue[] stats) : this(id, name, null, stats) { }

        public BlessingInfo(BlessingId id, string name, string summary, params StatValue[] stats)
        {
            Id = id;
            Name = name;
            this.summary = summary;
            Stats = stats ?? new StatValue[0];
        }

        // 선택지 한 줄: "굳센 몸 (최대 체력 +20, 방어력 +2)"
        public string OptionText
        {
            get
            {
                if (summary != null) return $"{Name} ({summary})";
                var parts = new string[Stats.Length];
                for (int i = 0; i < Stats.Length; i++) parts[i] = EquipmentBook.Describe(Stats[i]);
                return $"{Name} ({string.Join(", ", parts)})";
            }
        }
    }

    public static class StageBlessingRule
    {
        public const int OptionCount = 3;
        public const string Title = "출발의 축복 (이번 스테이지 동안)";

        private static readonly BlessingInfo[] Pool =
        {
            new BlessingInfo(BlessingId.Sturdy, "굳센 몸", new StatValue(EquipStat.MaxHealth, 20f), new StatValue(EquipStat.Defense, 2f)),
            new BlessingInfo(BlessingId.Arcane, "넘치는 마력", new StatValue(EquipStat.MaxMana, 20f), new StatValue(EquipStat.ManaCost, -0.08f)),
            new BlessingInfo(BlessingId.Swift, "날랜 발", new StatValue(EquipStat.MoveSpeed, 0.08f), new StatValue(EquipStat.MaxStamina, 15f)),
            new BlessingInfo(BlessingId.Keen, "예리한 칼날", new StatValue(EquipStat.PhysicalDamage, 3f), new StatValue(EquipStat.CritChance, 0.04f)),
            new BlessingInfo(BlessingId.Elemental, "원소의 숨결", "불·물·바람·땅 공격 +3",
                new StatValue(EquipStat.FireDamage, 3f), new StatValue(EquipStat.WaterDamage, 3f),
                new StatValue(EquipStat.WindDamage, 3f), new StatValue(EquipStat.EarthDamage, 3f)),
            new BlessingInfo(BlessingId.Amplify, "마법 증폭", new StatValue(EquipStat.MagicPower, 0.1f)),
        };

        public static IReadOnlyList<BlessingInfo> All => Pool;

        // 이 스테이지(시드)에 나오는 축복 셋 (서로 다름, 순서도 시드로)
        public static BlessingInfo[] OptionsFor(int stageSeed)
        {
            var order = new int[Pool.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            uint h = Mix((uint)stageSeed);
            for (int i = order.Length - 1; i > 0; i--) // 시드로 섞기 (Fisher–Yates)
            {
                h = Mix(h + (uint)i);
                int j = (int)(h % (uint)(i + 1));
                int t = order[i]; order[i] = order[j]; order[j] = t;
            }
            var result = new BlessingInfo[OptionCount];
            for (int i = 0; i < OptionCount; i++) result[i] = Pool[order[i]];
            return result;
        }

        public static string[] OptionTexts(BlessingInfo[] options)
        {
            var texts = new string[options.Length];
            for (int i = 0; i < options.Length; i++) texts[i] = options[i].OptionText;
            return texts;
        }

        private static uint Mix(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 2246822507u;
                h ^= h >> 13;
                h *= 3266489909u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
