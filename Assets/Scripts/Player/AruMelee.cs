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
        private readonly HashSet<IMeleeTouchReceiver> touchedDevices = new HashSet<IMeleeTouchReceiver>();

        public event System.Action<int> Swung; // 맞힌 적 수 (조작 비율 측정 등)
        public static event System.Action<int> ComboStruck; // 연계 베기로 맞힌 적 수 (업적)
        public static event System.Action<int> Parried;     // 베기로 쳐낸 적 화살·그물 수 (2026-12-08 가안, 한마디)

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
            touchedDevices.Clear();
            for (int i = 0; i < overlaps.Count; i++)
            {
                var device = overlaps[i].GetComponent<IMeleeTouchReceiver>(); // 쌍둥이 수정 등 베기로 건드리는 장치 (적 아님, 마나 없음)
                if (device != null)
                {
                    if (touchedDevices.Add(device)) device.TouchMelee();
                    continue;
                }
                var target = overlaps[i].GetComponentInParent<HealthSystem>();
                if (target == null || target == health || target.IsDead || !struck.Add(target)) continue;
                if (target.GetComponent<EnemyController>() == null) { struck.Remove(target); continue; }
                bool combo = IBlameYou.Systems.DraftFeatures.On(IBlameYou.Systems.DraftFeature.ComboStrike) && AruActionRules.IsCombo(Time.time, target.LastPlayerMagicTime); // 벨 마법이 막 맞은 적 (연계 베기, 가안)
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

            // 화살 쳐내기 (2026-12-08 가안): 베기 원 안의 적 화살·그물을 없앤다
            int parried = IBlameYou.Systems.DraftFeatures.On(IBlameYou.Systems.DraftFeature.ArrowParry)
                ? Projectile.ParryAt(center, AruActionRules.MeleeRadius) : 0;
            if (parried > 0)
            {
                DamageNumbers.ShowText((Vector3)center + new Vector3(0f, 0.9f, 0f), "쳐냄!", new Color(0.85f, 0.95f, 1f), 0.7f);
                Parried?.Invoke(parried);
            }

            EffectLibrary.PlayOneShot(center, EffectLibrary.SlashFrames, 24f, new Color(1f, 1f, 1f, 0.6f), 0.9f, facing < 0f);
            GameAudio.PlaySfx(struck.Count + parried > 0 ? "Hit" : "Dash", struck.Count + parried > 0 ? 0.7f : 0.35f);
            float gain = AruActionRules.ManaFor(struck.Count); // 쳐낸 것은 마나를 주지 않는다 (화살 발사대 앞에서 마나 벌기 막기)
            if (gain > 0f && mana != null) mana.Restore(gain);
            Swung?.Invoke(struck.Count);
            if (combos > 0) ComboStruck?.Invoke(combos);
        }
    }
}
