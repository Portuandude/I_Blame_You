namespace IBlameYou.Systems
{
    // 마법으로 종유석·통나무 떨어뜨리기 (2026-12-08 자동 개발 가안): 매달린 종유석(동굴)·나뭇가지 통나무(숲)에 B의 마법(속성 상관없음)이
    // 닿으면 플레이어가 아래에 없어도 흔들리다 떨어진다. 떨어지는 종유석은 원래 적에게 2배 피해라, 적을 그 아래로 끌어들인 뒤
    // B가 쏘아 떨어뜨리는 손발 맞추기가 된다. 매달린 동안만(흔들림·낙하·다시 자람 중에는 무시). 가안 켜기·끄기로 끌 수 있다.
    public static class StalactiteShotRule
    {
        // 마법을 받는 둘레: 몸보다 조금 넓게, 아래로 길게 (천장이 바닥 + 5~6칸이라 B의 가로 마법은 점프 꼭대기에서 쏴야 닿는다).
        public const float ZoneWidth = 1f;      // 종유석 몸 0.5×0.9
        public const float ZoneHeight = 2.4f;
        public const float ZoneDrop = 0.6f;     // 둘레 가운데를 매달린 칸 가운데보다 이만큼 아래로
        public const float LogZoneWidth = 1.8f; // 통나무 몸 1.6×0.5
        public const float LogZoneHeight = 1.9f;
        public const float LogZoneDrop = 0.5f;

        public static bool Drops(bool hanging) => hanging && DraftFeatures.On(DraftFeature.ShootDownStalactite);
    }
}
