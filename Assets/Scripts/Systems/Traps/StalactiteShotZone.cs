using UnityEngine;

namespace IBlameYou.Systems
{
    // 매달린 종유석·통나무 둘레 트리거 (2026-12-08 가안, StalactiteShotRule): 매달린 동안 몸 콜라이더가 꺼져 있으므로
    // 이 자식 트리거가 지나가는 플레이어 마법(Projectile → IElementTouchReceiver)을 받아 종유석에 넘긴다. 매달린 동안만 켜진다.
    public class StalactiteShotZone : MonoBehaviour, IElementTouchReceiver
    {
        public Stalactite Trap;

        public void TouchElement(Element element)
        {
            if (Trap != null) Trap.ShotByMagic();
        }
    }
}
