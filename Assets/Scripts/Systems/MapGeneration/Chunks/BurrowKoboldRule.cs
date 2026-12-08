using System;

namespace IBlameYou.Systems
{
    // 숲 "땅굴 코볼트" 규칙 (2026-12-07 가안, 순수 C#, EditMode 테스트 대상). 수치는 모두 가안 — 플레이테스트 뒤 조정.
    // 땅 위에서 잠깐 쫓다가(SurfaceTime) 플레이어가 가까우면 땅을 파고 들어가, 흙더미만 보이며 플레이어 발밑으로 기어간다 (그동안 맞지 않음).
    // 발밑에 닿거나 MaxUnderTime이 지나면 흙더미가 들썩이는 예고(EruptWarn) 뒤 튀어나와 위로 때리고, 잠깐 멍하니 선다(DazeTime) — 이때가 때릴 틈.
    // 협동 포인트: 땅속에 있는 동안 B의 물 마법이 흙더미에 맞으면 굴이 잠겨 바로 튀어나와 더 오래 멍하다 (FlushDaze). 다른 속성은 튕긴다.
    // 아루는 예고를 보고 비켜서고, 벨은 흙더미를 물로 쏘아 끌어낸다.
    public static class BurrowKoboldRule
    {
        public const float MinDifficulty = 0.45f; // 이 깊이부터 (고블린 병사 자리의 일부)
        public const float Chance = 0.3f;         // 그 깊이 이상 고블린 병사 자리가 땅굴 코볼트일 확률 (코볼트가 아닌 나머지 중에서)

        public const float SurfaceTime = 1.6f;    // 땅 위에서 쫓는 시간 (파고들기 전)
        public const float DigRange = 7f;         // 이 가로 거리 안이면 파고든다
        public const float DigHeightGap = 0.6f;   // 같은 층일 때만 (발판 뚫고 내려가는 중엔 파지 않게 좁게)
        public const float DigTime = 0.45f;       // 파고드는 동작
        public const float UnderSpeed = 3.4f;     // 땅속 이동 (유닛/초)
        public const float MaxUnderTime = 3f;
        public const float EruptRange = 0.35f;    // 플레이어 x와 이만큼 가까우면 멈추고 예고
        public const float EruptWarn = 0.7f;      // 흙더미가 들썩이는 예고
        public const float EruptDamageMultiplier = 1.3f;
        public const float EruptWidth = 1.4f;
        public const float EruptHeight = 1.6f;
        public const float DazeTime = 1.2f;       // 튀어나온 뒤 멍
        public const float FlushDaze = 2.2f;      // 물에 잠겨 끌려 나온 뒤 멍 (공격 없음)

        public const int WaterElement = 1;

        public static bool ShouldDig(float surfacedFor, float dx, float dy) =>
            surfacedFor >= SurfaceTime && Math.Abs(dx) <= DigRange && Math.Abs(dy) <= DigHeightGap;

        public static bool ShouldErupt(float underFor, float dx, bool blocked) =>
            blocked || underFor >= MaxUnderTime || Math.Abs(dx) <= EruptRange;

        public static bool Flushes(int element) => element == WaterElement;

        // 고블린 병사 자리 (숲): roll < 코볼트 확률이면 코볼트, 나머지 중 깊이 MinDifficulty 이상이면 Chance만큼 땅굴 코볼트
        public static StageEnemy ForestSoldier(double roll, float koboldChance, float difficulty)
        {
            if (roll < koboldChance) return StageEnemy.Kobold;
            double rest = (roll - koboldChance) / Math.Max(1e-6, 1.0 - koboldChance);
            return DraftFeatures.On(DraftFeature.BurrowKobold) && difficulty >= MinDifficulty && rest < Chance ? StageEnemy.BurrowKobold : StageEnemy.GoblinSoldier;
        }
    }
}
