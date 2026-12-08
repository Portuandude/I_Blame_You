using System;

namespace IBlameYou.Systems
{
    // 방 이벤트 "피의 제단" (2026-12-08 자동 개발 가안, DraftFeature.BloodAltar): 좌우 전투 방 가운데에 붉은 제단.
    // 앞에서 W를 누르면 최대 체력의 CostRatio만큼 피를 바치고 유물 상자 하나를 받는다 (던그리드식 위험-보상 선택).
    // 체력이 모자라면(바치고 나서 1 미만) 바칠 수 없다. 제단 하나는 한 번만. 쓰러뜨리지 않으므로 인과율(부활)과 상관없다.
    // 어느 방인지는 시드 + 방 번호 해시로 정해 지형 난수를 쓰지 않는다. 다른 방 이벤트(보물 고블린·저주 상자·쌍둥이 수정)와 겹치지 않는다 (RoomEventRule).
    public static class BloodAltarRule
    {
        public const float MinDifficulty = 0.2f;  // 시작 방 근처는 빼고
        public const int ChancePercent = 75;      // 남은 좌우 전투 방의 75% (좌우 전투 방이 적고 다른 이벤트가 먼저 차지한다)
        public const float CostRatio = 0.25f;     // 최대 체력의 25%
        public const int RelicKeyBase = 1000;     // 유물 상자 기록(takenRelics) 키: 방 번호(0~)와 겹치지 않게

        public static float Cost(float maxHealth) => Math.Max(0f, maxHealth) * CostRatio;

        // 바친 뒤에도 체력이 1 이상 남는지
        public static bool CanOffer(float current, float maxHealth) => current - Cost(maxHealth) >= 1f;

        public static int RelicKey(int roomIndex) => RelicKeyBase + roomIndex;

        public static bool IsAltarRoom(int seed, int roomIndex, float difficulty, bool horizontalCombatRoom)
        {
            if (!DraftFeatures.On(DraftFeature.BloodAltar)) return false;
            if (!horizontalCombatRoom || difficulty < MinDifficulty) return false;
            unchecked
            {
                uint h = (uint)seed * 3266489917u ^ (uint)(roomIndex + 29) * 668265263u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                return h % 100u < (uint)ChancePercent;
            }
        }
    }
}
