using System;

namespace IBlameYou.Systems
{
    // 방 이벤트 "쌍둥이 수정" (2026-12-08 자동 개발 가안, DraftFeature.TwinCrystals): 좌우 전투 방 가운데 양옆에 떠 있는 수정 둘.
    // 한쪽은 아루의 베기로, 다른 쪽은 벨의 마법으로 Window초 안에 함께 맞히면 공명해 깨지며 골드와 마나를 준다.
    // 한 몸을 둘이 나눠 조작하는 게임이라 "둘이 박자를 맞춘다"는 작은 협동 과제. 같은 사람이 둘 다 맞히면(베기 둘·마법 둘) 안 풀린다.
    // 어느 방인지는 시드 + 방 번호 해시로 정해 지형 난수를 쓰지 않는다. 보물 고블린·저주 상자 방과 겹치지 않는다 (RoomEventRule).
    // UnityEngine 없이 EditMode 테스트로 고정한다. 놓기·맞힘 연결은 ChunkStreamer.Crystals·TwinCrystal.
    public static class TwinCrystalRule
    {
        public const float MinDifficulty = 0.15f; // 시작 방 바로 옆은 빼고
        public const int ChancePercent = 55;      // 조건에 맞는 좌우 전투 방의 55% (좌우 전투 방은 판마다 2개 안팎뿐이라 높게, 피의 제단과 나눔)
        public const float Window = 0.8f;         // 두 수정을 맞힌 시각 차이가 이 안이면 공명
        public const int CrystalOffset = 4;       // 방 가운데 열에서 양옆으로 떨어진 칸
        public const float HoverHeight = 1.1f;    // 바닥에서 떠 있는 높이 (아루 베기 원·벨 마법 높이에 닿게)
        public const float ManaReward = 25f;
        public const int BaseGold = 10;
        public const int GoldPerStage = 5;

        public static int GoldFor(int stage) => BaseGold + GoldPerStage * (Math.Max(1, Math.Min(5, stage)) - 1);

        // 좌우(세로 아님) 전투 방만. 세로 방은 바닥 구멍·선반이 많아 두 수정을 나란히 둘 곳이 마땅치 않다.
        public static bool IsCrystalRoom(int seed, int roomIndex, float difficulty, bool horizontalCombatRoom)
        {
            if (!DraftFeatures.On(DraftFeature.TwinCrystals)) return false;
            if (!horizontalCombatRoom || difficulty < MinDifficulty) return false;
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(roomIndex + 13) * 2246822519u;
                h ^= h >> 15;
                h *= 3266489917u;
                h ^= h >> 13;
                return h % 100u < (uint)ChancePercent;
            }
        }
    }

    public enum CrystalHit { Melee, Magic }

    // 두 수정의 마지막 맞힘을 기억하고, 공명(풀림)인지 판정한다. 풀린 뒤에는 더 맞혀도 false.
    public class TwinCrystalPair
    {
        private readonly float[] hitTime = { float.NegativeInfinity, float.NegativeInfinity };
        private readonly CrystalHit[] hitKind = new CrystalHit[2];

        public bool Solved { get; private set; }

        // crystal: 0 또는 1. 맞힌 뒤 공명했으면 true (한 번만).
        public bool Hit(int crystal, CrystalHit kind, float now)
        {
            if (Solved || crystal < 0 || crystal > 1) return false;
            hitTime[crystal] = now;
            hitKind[crystal] = kind;
            int other = 1 - crystal;
            if (float.IsNegativeInfinity(hitTime[other])) return false;
            if (hitKind[other] == kind) return false;
            if (now - hitTime[other] > TwinCrystalRule.Window) return false;
            Solved = true;
            return true;
        }

        // 이 수정이 아직 공명을 기다리며 빛나는지 (맞힌 지 Window초 안, 풀리기 전)
        public bool IsPrimed(int crystal, float now) =>
            !Solved && crystal >= 0 && crystal <= 1 && now - hitTime[crystal] <= TwinCrystalRule.Window;

        public CrystalHit LastKind(int crystal) => hitKind[Math.Max(0, Math.Min(1, crystal))];
    }
}
