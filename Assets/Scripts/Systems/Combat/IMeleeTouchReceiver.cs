namespace IBlameYou.Systems
{
    // 아루 베기(Player/AruMelee) 원에 걸린 트리거 장치 (2026-12-08 쌍둥이 수정). 적이 아니라 체력이 없고, 베기 마나도 주지 않는다.
    // AruMelee가 겹친 콜라이더의 같은 오브젝트에서 찾아 부른다. 한 번 휘두를 때 한 번만 부른다.
    public interface IMeleeTouchReceiver
    {
        void TouchMelee();
    }
}
