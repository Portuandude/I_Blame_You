using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 메아리 종 하나(또는 악보 돌, Bell = -1)의 트리거: 벨 마법 탄(투사체가 멈춤)과 아루 베기를 받아 EchoBellPuzzle에 넘긴다.
    public class EchoBellSide : MonoBehaviour, IElementReceiver, IMeleeTouchReceiver
    {
        public EchoBellPuzzle Owner;
        public int Bell;

        public void ReceiveElement(Element element)
        {
            if (Owner != null) Owner.Touch(Bell, CrystalHit.Magic);
        }

        public void TouchMelee()
        {
            if (Owner != null) Owner.Touch(Bell, CrystalHit.Melee);
        }
    }
}
