using IBlameYou.Systems;

namespace IBlameYou.Core
{
    // 지금 캐릭터·슬롯의 선악도로 정한 NPC 평판 (ReputationRule, 2026-11-24 사람 결정 B0 4번). 숫자·힌트는 보이지 않는다.
    // 개발자 모드·기능 테스트(선악도를 세지 않는 모드)와 온라인 친구 화면은 늘 보통 (GloomState와 같은 규칙).
    // 창(OnGUI)이 한 프레임에 여러 번 읽으므로 프레임마다 한 번만 PlayerPrefs를 읽는다.
    public static class ReputationState
    {
        private static int readFrame = -1;
        private static Reputation cached = Reputation.Neutral;

        public static Reputation Current
        {
            get
            {
                int frame = UnityEngine.Time.frameCount;
                if (frame != readFrame)
                {
                    readFrame = frame;
                    cached = GameSession.DevMode || GameSession.FeatureTest || Net.NetSession.IsClient
                        ? Reputation.Neutral
                        : ReputationRule.From(SaveData.Alignment("A"), SaveData.Alignment("B"));
                }
                return cached;
            }
        }

        public static float PriceRate => ReputationRule.PriceRate(Current);
    }
}
