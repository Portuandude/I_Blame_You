using IBlameYou.Systems;

namespace IBlameYou.Core
{
    // 지금 캐릭터·슬롯의 선악도로 정한 NPC 평판 (ReputationRule, 2026-11-24 사람 결정 B0 4번). 숫자·힌트는 보이지 않는다.
    // 개발자 모드·기능 테스트(선악도를 세지 않는 모드)와 온라인 친구 화면은 늘 보통 (GloomState와 같은 규칙).
    // 창을 열 때·NPC가 말할 때만 읽으므로 따로 캐시하지 않는다 (PlayerPrefs 두 번).
    public static class ReputationState
    {
        public static Reputation Current =>
            GameSession.DevMode || GameSession.FeatureTest || Net.NetSession.IsClient
                ? Reputation.Neutral
                : ReputationRule.From(SaveData.Alignment("A"), SaveData.Alignment("B"));

        public static float PriceRate => ReputationRule.PriceRate(Current);
    }
}
