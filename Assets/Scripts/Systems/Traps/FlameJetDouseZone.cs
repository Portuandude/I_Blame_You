using UnityEngine;

namespace IBlameYou.Systems
{
    // 불 분출구 둘레 트리거 (2026-12-08 가안, FlameJetDouseRule): 불기둥 콜라이더는 뿜는 동안에만 켜져 있으므로,
    // 늘 켜진 이 자식 트리거가 지나가는 플레이어 마법(Projectile → IElementTouchReceiver)을 받아 분출구에 넘긴다.
    public class FlameJetDouseZone : MonoBehaviour, IElementTouchReceiver
    {
        public FlameJetTrap Trap;

        public void TouchElement(Element element)
        {
            if (Trap != null) Trap.Douse(element);
        }
    }
}
