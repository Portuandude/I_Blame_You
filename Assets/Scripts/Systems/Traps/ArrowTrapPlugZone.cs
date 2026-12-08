using UnityEngine;

namespace IBlameYou.Systems
{
    // 화살 발사대 앞 트리거 (2026-12-08 가안, ArrowTrapPlugRule): 발사대는 벽 속에 있어 마법이 벽에 먼저 부딪히므로,
    // 벽 면 앞으로 나온 이 자식 트리거가 지나가는 플레이어 마법(Projectile → IElementTouchReceiver)을 받아 발사대에 넘긴다.
    public class ArrowTrapPlugZone : MonoBehaviour, IElementTouchReceiver
    {
        public ArrowTrap Trap;

        public void TouchElement(Element element)
        {
            if (Trap != null) Trap.Plug(element);
        }
    }
}
