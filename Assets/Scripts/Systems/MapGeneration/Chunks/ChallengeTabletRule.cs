using System;

namespace IBlameYou.Systems
{
    // 방 이벤트 "도전 석판" (2026-12-08 자동 개발 가안, DraftFeature.ChallengeTablet): 좌우 일반 전투 방 가운데(전투 구역 밖)에 선 석판.
    // 싸우기 전에 W를 누르면 A·B 선택지(몰래 고르기, 다르면 룰렛 — ChoiceRouletteRule)로 "도전할지"를 정한다.
    // 도전하면 그 방 전투 구역 적의 체력이 HealthMultiplier배가 되고, 돌파하면 골드를 더 준다. 석판은 한 번만 (지나치기로 정해도 끝).
    // 선악도는 바꾸지 않는다 (선택지 선악도 칸 없음). 어느 방인지는 시드 + 방 번호 해시로 정해 지형 난수를 쓰지 않는다.
    public static class ChallengeTabletRule
    {
        public const float MinDifficulty = 0.15f;
        public const int ChancePercent = 60;       // 다른 방 이벤트가 없는 좌우 일반 전투 방의 60%
        public const float HealthMultiplier = 1.5f;
        public const int BaseGold = 20;
        public const int GoldPerStage = 10;
        public const int AcceptChoice = 0;         // 선택지 0번 = 도전한다

        public static int GoldFor(int stage) => BaseGold + GoldPerStage * (Math.Max(1, Math.Min(5, stage)) - 1);

        public static string[] Options(int stage) => new[]
        {
            $"도전한다 (적 체력 ×{HealthMultiplier:0.#}, 이기면 골드 +{GoldFor(stage)})",
            "그냥 지나간다"
        };

        public static bool IsTabletRoom(int seed, int roomIndex, float difficulty, bool plainHorizontalArenaRoom)
        {
            if (!DraftFeatures.On(DraftFeature.ChallengeTablet)) return false;
            if (!plainHorizontalArenaRoom || difficulty < MinDifficulty) return false;
            unchecked
            {
                uint h = (uint)seed * 668265263u ^ (uint)(roomIndex + 41) * 2654435761u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return h % 100u < (uint)ChancePercent;
            }
        }
    }
}
