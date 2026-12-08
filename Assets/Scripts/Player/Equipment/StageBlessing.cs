using UnityEngine;

namespace IBlameYou.Player
{
    // 출발의 축복 효과 (2026-12-09 자동 개발 가안, Data/StageBlessingRule): 시작 방 석상에서 고른 축복 능력치를 이번 스테이지 동안 더한다.
    // 스테이지를 넘으면 플레이어를 새로 만들므로 이 컴포넌트와 효과가 함께 사라진다 (StageMeal과 같음). 한 스테이지에 하나만.
    public class StageBlessing : MonoBehaviour
    {
        public BlessingId Blessing { get; private set; }

        public static bool Has(GameObject player) => player != null && player.GetComponent<StageBlessing>() != null;

        public static StageBlessing Grant(GameObject player, BlessingInfo blessing)
        {
            if (player == null || blessing == null || Has(player)) return null;
            var mark = player.AddComponent<StageBlessing>();
            mark.Blessing = blessing.Id;
            PlayerEquipment.ApplyStats(player, blessing.Stats, 1f);
            return mark;
        }
    }
}
