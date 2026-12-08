using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 숨은 발판 둘레 트리거 (ShadowStep.Create가 붙인다): 플레이어 마법 투사체가 지나가며 알리는 속성을 발판에 넘긴다.
    // Projectile은 겹친 트리거의 같은 오브젝트에서 IElementTouchReceiver를 찾으므로 발판 본체가 아니라 이 자식에 붙는다.
    public class ShadowStepZone : MonoBehaviour, IElementTouchReceiver
    {
        public ShadowStep Step;

        public void TouchElement(Element element)
        {
            if (Step != null) Step.TouchElement(element);
        }
    }
}
