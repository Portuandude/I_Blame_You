using UnityEngine;

namespace IBlameYou.Player
{
    // 오늘의 특식 효과 (2026-12-08 자동 개발 가안, VillageFood.Specials): 마을 식당에서 먹으면 플레이어에 붙어
    // 능력치를 이번 스테이지 동안 더한다. 스테이지를 넘으면 플레이어를 새로 만들므로 이 컴포넌트와 효과가 함께 사라진다
    // (쉼터 저장에도 남기지 않음). 한 스테이지에 하나만: 이미 붙어 있으면 식당 창이 특식을 "다 먹었어요"로 막는다.
    public class StageMeal : MonoBehaviour
    {
        public FoodId Food { get; private set; }

        public static bool Has(GameObject player) => player != null && player.GetComponent<StageMeal>() != null;

        public static StageMeal Grant(GameObject player, FoodInfo food)
        {
            if (player == null || food == null || !food.IsSpecial || Has(player)) return null;
            var meal = player.AddComponent<StageMeal>();
            meal.Food = food.Id;
            PlayerEquipment.ApplyStats(player, food.Buffs, 1f);
            return meal;
        }
    }
}
