using IBlameYou.Enemies;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 개발자 모드 전용 치트 (기획서 2.9 개발 편의 기능). F1 무적, F2 마나 무한, F3 주변 적 처치, F4 체력 회복,
    // Shift+F4 NPC 평판 시험(보통 → 호의 → 경계 → 등을 돌림, ReputationState.DevOverride — 저장된 선악도는 안 바꿈).
    public class DevCheats : MonoBehaviour
    {
        private HealthSystem health;
        private ManaSystem mana;
        private Transform player;

        private const float KillRadius = 25f;

        public bool GodMode { get; private set; }

        public void Initialize(GameObject playerObject)
        {
            player = playerObject.transform;
            health = playerObject.GetComponent<HealthSystem>();
            mana = playerObject.GetComponent<ManaSystem>();
        }

        private void Update()
        {
            if (!(GameSession.DevMode || GameSession.FeatureTest) || health == null) return; // 기능 테스트 모드는 미니게임을 켜도 치트를 쓴다

            if (Input.GetKeyDown(KeyCode.F1))
            {
                GodMode = !GodMode;
                if (!GodMode) health.Invulnerable = false;
            }

            if (Input.GetKeyDown(KeyCode.F2) && mana != null) mana.Infinite = !mana.Infinite;
            if (Input.GetKeyDown(KeyCode.F3)) KillNearbyEnemies();
            if (Input.GetKeyDown(KeyCode.F4))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) CycleReputation();
                else health.Heal(health.Max);
            }
        }

        // 평판 시험: 개발자·기능 테스트 모드에서만 쓰이는 덮어쓰기 값을 한 단계씩 돌린다
        private static void CycleReputation()
        {
            var next = ReputationState.DevOverride switch
            {
                Reputation.Neutral => Reputation.Favored,
                Reputation.Favored => Reputation.Wary,
                Reputation.Wary => Reputation.Hostile,
                _ => Reputation.Neutral
            };
            ReputationState.DevOverride = next;
            StageEvents.PostNotice($"평판 시험: {ReputationState.DevName(next)}");
        }

        private void LateUpdate()
        {
            // 대쉬/경직이 끝나며 무적을 끄더라도 다시 켠다.
            if (GodMode && health != null) health.Invulnerable = true;
        }

        private void KillNearbyEnemies()
        {
            if (player == null) return;
            foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            {
                if (Vector2.Distance(enemy.transform.position, player.position) > KillRadius) continue;
                var enemyHealth = enemy.GetComponent<HealthSystem>();
                if (enemyHealth != null && !enemyHealth.IsDead) enemyHealth.TakeDamage(enemyHealth.Max * 10f);
            }
        }
    }
}
