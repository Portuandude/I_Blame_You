using UnityEngine;

namespace IBlameYou.Systems
{
    // 수정 한쪽의 트리거: 벨 마법 탄(투사체가 멈춤)과 아루 베기를 받아 TwinCrystal에 넘긴다.
    public class TwinCrystalSide : MonoBehaviour, IElementReceiver, IMeleeTouchReceiver
    {
        public TwinCrystal Owner;
        public int Side;

        public void ReceiveElement(Element element) => Touch(CrystalHit.Magic);

        public void TouchMelee() => Touch(CrystalHit.Melee);

        private void Touch(CrystalHit kind)
        {
            if (Owner == null) return;
            Owner.Hit(Side, kind);
        }
    }
}
