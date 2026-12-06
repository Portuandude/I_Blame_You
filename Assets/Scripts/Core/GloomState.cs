using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 지금 캐릭터·슬롯의 인과율로 정한 어둠 정도 (GloomRule, 2026-11-24 사람 결정 K3). 배경(ParallaxBackground)·음악(GameAudio)이 매 프레임 읽는다.
    // 저장(PlayerPrefs)은 1초마다만 다시 읽는다. 개발자 모드·기능 테스트(인과율을 세지 않는 모드)와 온라인 친구 화면은 0 (친구 쪽 저장은 호스트 판과 다를 수 있다).
    public static class GloomState
    {
        private const float RefreshInterval = 1f;
        private static float cached;
        private static float readAt = -10f;

        public static float Current
        {
            get
            {
                float now = Time.unscaledTime;
                if (now - readAt >= RefreshInterval || now < readAt)
                {
                    readAt = now;
                    cached = GameSession.DevMode || GameSession.FeatureTest || Net.NetSession.IsClient
                        ? 0f : HiddenStatsRule.Gloom(SaveData.Causality());
                }
                return cached;
            }
        }

        // 인과율 (대사 고르기용). 어둠을 쓰지 않는 모드는 0
        public static int Causality => GameSession.DevMode || GameSession.FeatureTest || Net.NetSession.IsClient ? 0 : SaveData.Causality();

        // 부활을 막 기록했거나 슬롯을 바꿨을 때 바로 다시 읽게
        public static void Invalidate() => readAt = -10f;
    }
}
