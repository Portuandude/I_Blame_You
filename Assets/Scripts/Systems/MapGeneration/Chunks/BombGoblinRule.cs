namespace IBlameYou.Systems
{
    public enum BombReaction { None, Defuse, Detonate }

    // 숲 폭탄 고블린 규칙 (2026-12-06 가안, 순수 C#, EditMode 테스트 대상). 수치는 모두 가안 — 플레이테스트 뒤 조정.
    // 쫓아오다 플레이어가 LightRange 안이면 도화선에 불을 붙이고 FuseTime 뒤 Radius 안을 터뜨린다 (플레이어·다른 적 모두).
    // 협동 포인트: B의 물 마법이 불 붙은 고블린에 맞으면 꺼진다(잠깐 멍, 다시 붙이기까지 RelightLock). 불 마법은 언제든 바로 터뜨린다
    // (적 무리 한가운데서 터뜨리면 이득). 불이 붙은 채 쓰러지면 그 자리에서 터진다.
    // 속성은 Element 순서의 정수 (0 불, 1 물, 2 바람, 3 땅, 4 무) — 이 어셈블리는 Element를 모른다.
    public static class BombGoblinRule
    {
        public const int FireElement = 0, WaterElement = 1;
        public const float LightRange = 1.6f;     // 도화선을 붙이는 거리 (유닛)
        public const float FuseTime = 1.2f;       // 불 붙이고 터질 때까지
        public const float Radius = 2.2f;         // 폭발 반경
        public const float PlayerDamageMultiplier = 2f; // 플레이어가 받는 폭발 (고블린 공격력 기준 배율)
        public const float EnemyDamage = 60f;     // 다른 적이 받는 폭발 (고정 피해)
        public const float LitSpeedMultiplier = 1.2f; // 불 붙은 채 달리는 속도
        public const float DefuseStun = 1.5f;     // 물에 꺼지면 멍하니 서 있는 시간
        public const float RelightLock = 3f;      // 꺼진 뒤 다시 불 붙이기까지

        public static BombReaction React(int element, bool magic, bool lit)
        {
            if (!magic) return BombReaction.None;
            if (element == FireElement) return BombReaction.Detonate;
            if (element == WaterElement && lit) return BombReaction.Defuse;
            return BombReaction.None;
        }

        public static bool ShouldLight(float distance, float verticalGap, float now, float lockUntil) =>
            distance <= LightRange && verticalGap <= 1.5f && now >= lockUntil;

        public static bool ExplodesOnDeath(bool lit, bool pendingDetonate) => lit || pendingDetonate;
    }
}
