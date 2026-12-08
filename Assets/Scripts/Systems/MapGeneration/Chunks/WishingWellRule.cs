using System;

namespace IBlameYou.Systems
{
    // 방 이벤트 "소원 우물" (2026-12-09 자동 개발 가안, DraftFeature.WishingWell): 세로 전투 방 바닥에 작은 우물.
    // W로 골드를 던지면 (스테이지마다 오르는 값) 그 우물이 정해 둔 소원 하나가 이뤄진다: 체력 회복 / 마나 가득 / 대박(던진 골드 ×3) / 꽝.
    // 어느 소원인지는 시드 + 방 번호 해시로 정해, 방을 다시 불러오거나 저장했다 이어도 같다 (다시 굴리기 없음). 우물은 방마다 한 번.
    // 좌우 방은 이미 쌍둥이 수정·피의 제단·도전 석판이 나눠 쓰므로 세로 방만. 보물 고블린·저주 상자 방과는 겹치지 않는다.
    public enum WishOutcome { Heal, Mana, Jackpot, Dud }

    public static class WishingWellRule
    {
        public const float MinDifficulty = 0.1f;
        public const int ChancePercent = 55;     // 다른 방 이벤트가 없는 세로 전투 방의 55%
        public const int BaseCost = 10;
        public const int CostPerStage = 5;
        public const float HealRatio = 0.4f;     // 최대 체력의 40%
        public const int JackpotMultiplier = 3;

        // 소원 몫 (합 100): 회복 35 · 마나 25 · 대박 20 · 꽝 20
        public const int HealWeight = 35;
        public const int ManaWeight = 25;
        public const int JackpotWeight = 20;

        public static int Cost(int stage) => BaseCost + CostPerStage * (Math.Max(1, Math.Min(5, stage)) - 1);

        public static int JackpotGold(int stage) => Cost(stage) * JackpotMultiplier;

        public static bool IsWellRoom(int seed, int roomIndex, float difficulty, bool verticalEventRoom)
        {
            if (!DraftFeatures.On(DraftFeature.WishingWell)) return false;
            if (!verticalEventRoom || difficulty < MinDifficulty) return false;
            return Hash(seed, roomIndex, 71) % 100u < (uint)ChancePercent;
        }

        public static WishOutcome Outcome(int seed, int roomIndex)
        {
            int roll = (int)(Hash(seed, roomIndex, 131) % 100u);
            if (roll < HealWeight) return WishOutcome.Heal;
            if (roll < HealWeight + ManaWeight) return WishOutcome.Mana;
            if (roll < HealWeight + ManaWeight + JackpotWeight) return WishOutcome.Jackpot;
            return WishOutcome.Dud;
        }

        public static string Notice(WishOutcome outcome, int stage)
        {
            switch (outcome)
            {
                case WishOutcome.Heal: return $"소원이 이뤄졌다! 체력 +{HealRatio * 100f:0}%";
                case WishOutcome.Mana: return "소원이 이뤄졌다! 마나가 가득 찼다";
                case WishOutcome.Jackpot: return $"대박! 우물이 골드 {JackpotGold(stage)}을 토해 냈다";
                default: return "퐁당… 아무 일도 없었다";
            }
        }

        private static uint Hash(int seed, int roomIndex, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 2246822519u ^ (uint)(roomIndex + salt) * 2654435761u;
                h ^= h >> 15;
                h *= 3266489917u;
                h ^= h >> 13;
                h *= 668265263u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
