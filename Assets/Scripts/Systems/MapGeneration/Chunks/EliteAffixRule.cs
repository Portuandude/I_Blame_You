using System;

namespace IBlameYou.Systems
{
    // 스테이지 3~5 정예 변이 (2026-12-07 자동 개발 가안, 순수 C#, EditMode 테스트 대상). 수치는 모두 가안 — 플레이테스트 뒤 조정.
    // 스테이지 3~5는 테마가 정해지기 전이라 숲 구성을 그대로 쓰고 체력·공격 배율만 오른다. 그래서 정예(마더 슬라임·고블린 대전사·코볼트 주술사)
    // 일부에 성질 하나를 붙여 같은 정예라도 싸우는 법이 달라지게 한다. 이름 앞에 붙는 말(날쌘·단단한·성난)이 등장할 때 머리 위에 뜬다.
    //  - 날쌘: 이동 ×1.35, 공격 속도 ×1.25 (아루가 거리를 벌리기 어렵다)
    //  - 단단한: 체력 ×1.6, 조금 커 보임, 이동 ×0.9 (오래 버틴다 — 벨의 상성 마법이 중요)
    //  - 성난: 체력이 반 아래로 떨어지면 붉게 달아올라 이동 ×1.3·공격 속도 ×1.3·공격 ×1.2 (마무리를 서둘러야 한다)
    // 스테이지 3 = 정예의 50%, 4 = 75%, 5 = 모두. 적마다 고정 값이라 같은 시드면 같은 정예가 같은 성질을 가진다.
    public enum EliteAffix { None, Swift, Tough, Frenzied }

    public static class EliteAffixRule
    {
        public const int MinStage = 3;

        public const float SwiftMove = 1.35f;
        public const float SwiftAttackSpeed = 1.25f;
        public const float ToughHealth = 1.6f;
        public const float ToughMove = 0.9f;
        public const float ToughVisualScale = 1.15f;
        public const float FrenzyThreshold = 0.5f; // 체력 비율이 이 아래로 떨어지면
        public const float FrenzyMove = 1.3f;
        public const float FrenzyAttackSpeed = 1.3f;
        public const float FrenzyDamage = 1.2f;

        public const float BonusGold = 1.5f; // 변이 정예를 쓰러뜨리면 골드 1.5배 (올림) — 더 센 만큼

        public static int GoldFor(int baseGold, EliteAffix affix) =>
            affix == EliteAffix.None || baseGold <= 0 ? baseGold : (int)Math.Ceiling(baseGold * BonusGold);

        public static bool IsElite(StageEnemy kind) =>
            kind == StageEnemy.MotherSlime || kind == StageEnemy.GoblinWarrior || kind == StageEnemy.KoboldShaman;

        public static double ChanceFor(int stage)
        {
            if (stage < MinStage || !DraftFeatures.On(DraftFeature.EliteAffix)) return 0.0;
            if (stage == MinStage) return 0.5;
            if (stage == MinStage + 1) return 0.75;
            return 1.0;
        }

        // roll: 0~1 균등값 (Roll 참고). 앞쪽 ChanceFor(stage)만큼이 변이, 그 안을 셋으로 나눠 고른다.
        public static EliteAffix For(StageEnemy kind, int stage, double roll)
        {
            if (!IsElite(kind)) return EliteAffix.None;
            double chance = ChanceFor(stage);
            if (chance <= 0.0 || roll >= chance) return EliteAffix.None;
            int pick = (int)(roll / chance * 3.0);
            if (pick <= 0) return EliteAffix.Swift;
            if (pick == 1) return EliteAffix.Tough;
            return EliteAffix.Frenzied;
        }

        public static bool Frenzies(float current, float max) => max > 0f && current > 0f && current / max < FrenzyThreshold;

        public static string Prefix(EliteAffix affix)
        {
            switch (affix)
            {
                case EliteAffix.Swift: return "날쌘";
                case EliteAffix.Tough: return "단단한";
                case EliteAffix.Frenzied: return "성난";
                default: return null;
            }
        }

        // 적 자리(시드·칸 좌표)마다 고정된 0~1 값. StageRoster.Roll과 다른 섞기라 적 종류 결정과 따로 논다.
        public static double Roll(int seed, int cellX, int cellY)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u ^ (uint)(cellX + 1013) * 668265263u ^ (uint)(cellY + 7919) * 2246822519u;
                h ^= h >> 15;
                h *= 3266489917u;
                h ^= h >> 13;
                h *= 2654435761u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (double)0x1000000;
            }
        }
    }
}
