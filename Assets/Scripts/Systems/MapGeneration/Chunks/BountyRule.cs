using System;

namespace IBlameYou.Systems
{
    // 전투 "현상금 표적" (2026-12-09 자동 개발 가안, DraftFeature.BountyTarget): 일반 전투 구역 몇 곳에서 적 하나에 금빛 왕관 표시가 붙는다.
    // 그 적이 나온 뒤 TimeLimit초 안에 쓰러뜨리면 그 자리에 골드 무더기 (스테이지마다 늘어남). 시간이 지나면 표시가 꺼지고 그냥 적이 된다.
    // 보스·중간보스 구역과 적이 MinEnemies보다 적은 구역은 없다. 어느 구역·어느 적인지는 시드 + 방 번호 해시로 정해 지형 난수를 쓰지 않는다.
    public static class BountyRule
    {
        public const float MinDifficulty = 0.2f;
        public const int ChancePercent = 35;   // 조건을 채운 전투 구역의 35%
        public const int MinEnemies = 3;
        public const float TimeLimit = 12f;    // 표적이 나온 뒤 이 안에 쓰러뜨려야 한다
        public const int BaseGold = 15;
        public const int GoldPerStage = 5;

        public static int GoldFor(int stage) => BaseGold + GoldPerStage * (Math.Max(1, Math.Min(5, stage)) - 1);

        public static bool IsBountyZone(int seed, int roomIndex, float difficulty, bool plainCombatZone, int enemyCount)
        {
            if (!DraftFeatures.On(DraftFeature.BountyTarget)) return false;
            if (!plainCombatZone || difficulty < MinDifficulty || enemyCount < MinEnemies) return false;
            return Hash(seed, roomIndex, 53) % 100u < (uint)ChancePercent;
        }

        // 표적이 될 적 번호 (0 ~ enemyCount-1). 맨 처음 나오는 적은 빼서 문이 닫히자마자 끝나지 않게 한다.
        public static int PickTarget(int seed, int roomIndex, int enemyCount)
        {
            if (enemyCount <= 1) return 0;
            return 1 + (int)(Hash(seed, roomIndex, 97) % (uint)(enemyCount - 1));
        }

        public static bool Earns(float elapsed) => elapsed >= 0f && elapsed <= TimeLimit;

        // 남은 시간 비율 1 → 0 (표시 깜빡임·크기)
        public static float Remaining01(float elapsed) => Math.Max(0f, Math.Min(1f, 1f - elapsed / TimeLimit));

        private static uint Hash(int seed, int roomIndex, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u ^ (uint)(roomIndex + salt) * 2654435761u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
