using System.Collections.Generic;
using IBlameYou.Enemies;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Player
{
    // 아루(P1)의 근접 베기 (2026-12-02 사람 결정 "아루는 이동 + 근접 베기 + 마우스 대시", 수치 AruActionRules).
    // 온라인이면 호스트 좌클릭(아루 마우스 쪽으로 몸을 돌려 벰), 한 키보드면 근접 베기 키(기본 F, 바라보는 쪽).
    // 마나는 들지 않고, 하나라도 맞히면 공용 마나 +3: 아루가 싸워서 벨의 마법 연료를 채운다.
    [RequireComponent(typeof(PlayerControlState))]
    public class AruMelee : MonoBehaviour
    {
        private PlayerControlState control;
        private PlayerMovement movement;
        private HealthSystem health;
        private CombatStats stats;
        private ManaSystem mana;
        private HitStun hitStun;
        private float lastSwing = -10f;
        private readonly List<Collider2D> overlaps = new List<Collider2D>(24);
        private readonly HashSet<HealthSystem> struck = new HashSet<HealthSystem>();

        public event System.Action<int> Swung; // 맞힌 적 수 (조작 비율 측정 등)
        public static event System.Action<int> ComboStruck; // 연계 베기로 맞힌 적 수 (업적)

        private void Awake()
        {
            control = GetComponent<PlayerControlState>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<HealthSystem>();
            stats = GetComponent<CombatStats>();
            mana = GetComponent<ManaSystem>();
            hitStun = GetComponent<HitStun>();
        }

        private void Update()
        {
            if (!RoleInput.MeleeDown(control)) return;
            if (health == null || health.IsDead) return;
            if (movement != null && movement.IsDashing) return;
            if (hitStun != null && hitStun.IsStunned) return;
            if (!AruActionRules.MeleeReady(Time.time, lastSwing)) return;
            Swing();
        }

        private void Swing()
        {
            lastSwing = Time.time;
            float facing = Mathf.Sign(transform.localScale.x);
            if (RoleInput.AruMouse)
            {
                Vector2 aim = RoleInput.AruMouseWorld(transform.position);
                if (Mathf.Abs(aim.x - transform.position.x) > 0.05f) facing = Mathf.Sign(aim.x - transform.position.x);
            }
            Vector2 center = (Vector2)transform.position + new Vector2(facing * AruActionRules.MeleeReach, 0.35f);
            transform.localScale = new Vector3(facing, 1f, 1f); // 공격 동작(PlayerCombat)은 벨 평타 간격을 잡아 먹으므로 쓰지 않고 몸만 돌린다

            struck.Clear();
            int combos = 0;
            OverlapQuery.Circle(center, AruActionRules.MeleeRadius, overlaps); // 프로젝트 공용 조회 (NonAlloc은 Unity 6에서 사라지는 중)
            for (int i = 0; i < overlaps.Count; i++)
            {
                var target = overlaps[i].GetComponentInParent<HealthSystem>();
                if (target == null || target == health || target.IsDead || !struck.Add(target)) continue;
                if (target.GetComponent<EnemyController>() == null) { struck.Remove(target); continue; }
                // 벨 마법이 막 맞은 적 (연계 베기, 가안). 무적이라 막히는 베기는 연계를 쓰지 않는다 (버그 점검 2026-12-08)
                bool combo = !target.IsInvulnerable && AruActionRules.IsCombo(Time.time, target.LastPlayerMagicTime);
                DamageCalculator.Strike(stats, target, DamageKind.Physical, Element.Neutral,
                    AruActionRules.MeleeMultiplier * (combo ? AruActionRules.ComboMultiplier : 1f));
                if (combo)
                {
                    combos++;
                    target.LastPlayerMagicTime = -1f; // 마법 한 번에 연계 한 번 (리뷰: 연달아 베어 업적을 쉽게 채우지 않게)
                    DamageNumbers.ShowText(target.transform.position + new Vector3(0f, 2.1f, 0f), "연계!", new Color(1f, 0.75f, 0.95f), 0.75f);
                }
                EffectLibrary.PlayHit(Element.Neutral, overlaps[i].bounds.ClosestPoint(center), 0.8f);
            }

            EffectLibrary.PlayOneShot(center, EffectLibrary.SlashFrames, 24f, new Color(1f, 1f, 1f, 0.6f), 0.9f, facing < 0f);
            GameAudio.PlaySfx(struck.Count > 0 ? "Hit" : "Dash", struck.Count > 0 ? 0.7f : 0.35f);
            float gain = AruActionRules.ManaFor(struck.Count);
            if (gain > 0f && mana != null) mana.Restore(gain);
            Swung?.Invoke(struck.Count);
            if (combos > 0) ComboStruck?.Invoke(combos);
        }
    }
}
