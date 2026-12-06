using System;

namespace IBlameYou.Systems
{
    // 몬스터 골드 드롭 표 (2026-11-12 사람 확정). 골드는 그 판 안에서만 쓰고 다음 판으로 넘어가지 않는다.
    // 스테이지마다 표를 바꿀 수 있게 데이터(ForStage)로 둔다. UnityEngine 없이 EditMode 테스트로 확률·범위를 고정한다.
    public enum EnemyRank
    {
        Normal,   // 일반 몹 (슬라임·고블린·궁수, 분열·소환된 작은 몹 포함)
        Elite,    // 정예 (어미 슬라임·고블린 전사)
        MidBoss,  // 중간보스 (쌍둥이 슬라임 기사: 둘이 합쳐 이 범위가 되도록 기사 하나당 절반씩)
        Boss      // 최종보스 (슬라임 킹: 2페이즈에 둘로 나뉘어 따로 죽으므로 한 마리당 절반씩)
    }

    public struct GoldDrop
    {
        public float Chance; // 0~1
        public int Min;      // 이상
        public int Max;      // 이하

        public GoldDrop(float chance, int min, int max)
        {
            Chance = chance;
            Min = min;
            Max = max;
        }
    }

    public class GoldDropTable
    {
        public GoldDrop Normal, Elite, MidBoss, Boss;
        public int MidBossParts = 2; // 중간보스가 몇 마리로 나뉘어 나오는지 (쌍둥이 기사 = 2)
        public int BossParts = 2;    // 최종보스가 몇 마리로 나뉘어 죽는지 (슬라임 킹 분열 = 2)

        // 스테이지 1: 일반 50% 1~4, 정예 100% 10~20, 중간보스 100% 50~100, 최종보스 100% 100~200
        public static readonly GoldDropTable Stage1 = new GoldDropTable
        {
            Normal = new GoldDrop(0.5f, 1, 4),
            Elite = new GoldDrop(1f, 10, 20),
            MidBoss = new GoldDrop(1f, 50, 100),
            Boss = new GoldDrop(1f, 100, 200),
        };

        // 스테이지가 오를수록 골드를 늘린다 (2026-11-24 사람 결정, 배율은 가안). 확률은 그대로, 양(최소·최대)만 곱한다.
        // 스테이지 1 = 1배(위 표 그대로), 2 = 1.5배, 3 = 2배, 4 = 2.5배, 5 = 3배. 범위 밖 번호는 가까운 끝으로.
        public const int MaxStage = 5;
        public static float StageGoldMultiplier(int stage)
        {
            if (stage < 1) stage = 1;
            if (stage > MaxStage) stage = MaxStage;
            return 1f + 0.5f * (stage - 1);
        }

        private static readonly GoldDropTable[] stageTables = BuildStageTables();

        private static GoldDropTable[] BuildStageTables()
        {
            var tables = new GoldDropTable[MaxStage];
            tables[0] = Stage1;
            for (int stage = 2; stage <= MaxStage; stage++)
                tables[stage - 1] = Stage1.Scaled(StageGoldMultiplier(stage));
            return tables;
        }

        public static GoldDropTable ForStage(int stage)
        {
            if (stage < 1) stage = 1;
            if (stage > MaxStage) stage = MaxStage;
            return stageTables[stage - 1];
        }

        // 양만 배율로 늘린 새 표 (반올림). 나뉘어 나오는 보스 수는 그대로.
        public GoldDropTable Scaled(float multiplier) => new GoldDropTable
        {
            Normal = ScaleDrop(Normal, multiplier),
            Elite = ScaleDrop(Elite, multiplier),
            MidBoss = ScaleDrop(MidBoss, multiplier),
            Boss = ScaleDrop(Boss, multiplier),
            MidBossParts = MidBossParts,
            BossParts = BossParts,
        };

        private static GoldDrop ScaleDrop(GoldDrop drop, float multiplier) => new GoldDrop(
            drop.Chance,
            (int)Math.Round(drop.Min * multiplier, MidpointRounding.AwayFromZero),
            (int)Math.Round(drop.Max * multiplier, MidpointRounding.AwayFromZero));

        public GoldDrop For(EnemyRank rank)
        {
            switch (rank)
            {
                case EnemyRank.Elite: return Elite;
                case EnemyRank.MidBoss: return MidBoss;
                case EnemyRank.Boss: return Boss;
                default: return Normal;
            }
        }

        // 이 적이 떨어뜨릴 골드 (0이면 안 떨어뜨림). chanceRoll·amountRoll은 0 이상 1 미만 난수.
        // 중간보스·최종보스는 한 마리당 범위를 MidBossParts·BossParts로 나눈다 (둘의 합이 원래 범위 안).
        public int Roll(EnemyRank rank, double chanceRoll, double amountRoll)
        {
            var drop = For(rank);
            if (chanceRoll >= drop.Chance) return 0;
            int min = drop.Min, max = drop.Max;
            int parts = rank == EnemyRank.MidBoss ? MidBossParts : rank == EnemyRank.Boss ? BossParts : 1;
            if (parts > 1)
            {
                min = (min + parts - 1) / parts;
                max /= parts;
            }
            if (max < min) max = min;
            int span = max - min + 1;
            int pick = (int)Math.Floor(amountRoll * span);
            if (pick >= span) pick = span - 1;
            if (pick < 0) pick = 0;
            return min + pick;
        }

        public int Roll(EnemyRank rank, Random rng) => Roll(rank, rng.NextDouble(), rng.NextDouble());

        // 동전 무더기 (위험한 길 끝 보상): 난이도 0 → 3골드, 1 → 6골드. 일반 몹 한 마리(평균 1.25)보다 넉넉하고 정예(10~20)보다는 적게.
        public const int CoinPileMin = 3;
        public const int CoinPileMax = 6;

        public static int CoinPileGold(float difficulty)
        {
            if (difficulty < 0f) difficulty = 0f;
            if (difficulty > 1f) difficulty = 1f;
            return CoinPileMin + (int)Math.Round((CoinPileMax - CoinPileMin) * difficulty, MidpointRounding.AwayFromZero);
        }

        // 골드 양을 동전 몇 개로 나눠 뿌릴지. 화면이 동전으로 덮이지 않게 큰 단위부터.
        // 단위 = 1골드 동전 · 5골드 쌓은 동전 · 10골드 돈주머니 (D4·G3 사람 결정 2026-11-24: 50 단위는 두지 않는다).
        public static readonly int[] CoinValues = { 10, 5, 1 };

        // 한 번에 뿌리는 동전 수 상한 (화면이 동전으로 덮이지 않게). 동전 40개 안에 들어가는 양(약 350골드까지)은 단위가 그대로이고,
        // 그보다 큰 양(코볼트 족장·후반 스테이지 보스)은 넘친 몫을 돈주머니들에 고르게 나눠 담는다 (그림이 나오면 큰 주머니로 보이게).
        public const int MaxCoins = 40;

        public static int[] SplitCoins(int amount)
        {
            var list = new System.Collections.Generic.List<int>();
            foreach (int v in CoinValues)
                while (amount >= v && list.Count < MaxCoins)
                {
                    list.Add(v);
                    amount -= v;
                }
            if (amount > 0 && list.Count > 0)
            {
                // 넘친 몫: 큰 단위 동전(앞쪽)들에 고르게 (나머지는 앞에서부터 1씩)
                int bags = 0;
                while (bags < list.Count && list[bags] == CoinValues[0]) bags++;
                if (bags == 0) bags = list.Count;
                int each = amount / bags, extra = amount % bags;
                for (int i = 0; i < bags; i++) list[i] += each + (i < extra ? 1 : 0);
            }
            return list.ToArray();
        }
    }
}
