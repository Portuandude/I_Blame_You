using System.Collections.Generic;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 코볼트 주술사의 가시 씨앗 (2026-12-07 가안): 심는 순간 플레이어 발밑 땅에 초록 경고 원이 깜빡이고, SpikeDelay 뒤 가시가 솟아
    // 반경 안 플레이어를 한 번 때린다 (주술사 공격력 × SpikeDamageMultiplier, 물리). 경고 동안 자리를 옮기면 피한다.
    // 주술사가 쓰러졌거나 사라졌으면 솟지 않고 사라진다. 그림은 원·사각형 자리 표시 (아트 규칙).
    public class ShamanThorn : MonoBehaviour
    {
        private static readonly Color WarnColor = new Color(0.45f, 0.95f, 0.35f, 0.55f);
        private const float GroundSearch = 6f;
        private const float Blink = 8f;

        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private readonly HashSet<HealthSystem> struck = new HashSet<HealthSystem>();
        private GameObject owner;
        private CombatStats attacker;
        private HealthSystem ownerHealth;
        private SpriteRenderer warn;
        private float age;

        public static void Plant(GameObject owner, Transform target)
        {
            if (owner == null || target == null) return;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int mask = groundLayer >= 0 ? 1 << groundLayer : Physics2D.DefaultRaycastLayers;
            var hit = Physics2D.Raycast((Vector2)target.position + Vector2.up * 0.3f, Vector2.down, GroundSearch, mask);
            if (hit.collider == null) return; // 공중(점프·순간이동)이면 심지 않는다 — 땅에 내려올 자리를 모름
            var go = new GameObject("ShamanThorn");
            go.transform.SetParent(owner.transform.parent, true); // 방이 치워지면 같이 사라진다
            go.transform.position = new Vector3(hit.point.x, hit.point.y + 0.03f, 0f);
            var thorn = go.AddComponent<ShamanThorn>();
            thorn.owner = owner;
            thorn.attacker = owner.GetComponent<CombatStats>();
            thorn.ownerHealth = owner.GetComponent<HealthSystem>();
            thorn.warn = go.AddComponent<SpriteRenderer>();
            thorn.warn.sprite = SolidSpriteFactory.CreateCircle();
            thorn.warn.color = WarnColor;
            thorn.warn.sortingOrder = 2;
            go.transform.localScale = new Vector3(KoboldShamanRule.SpikeRadius * 2f, 0.3f, 1f); // 납작한 타원
            GameAudio.PlaySfx("TrapWarn", 0.45f, 0.1f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (owner == null || attacker == null || ownerHealth == null || ownerHealth.IsDead)
            {
                Destroy(gameObject);
                return;
            }

            if (age < KoboldShamanRule.SpikeDelay)
            {
                var c = WarnColor;
                c.a = Mathf.Repeat(age * Blink, 1f) < 0.5f ? 0.55f : 0.25f;
                warn.color = c;
                return;
            }

            Erupt();
            Destroy(gameObject);
        }

        private void Erupt()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.5f);
            EffectLibrary.PlayHit(Element.Earth, center, 1.2f);
            VfxPlayer.Dust(transform.position, 0.6f);
            GameAudio.PlaySfx("SpikeStab", 0.6f, 0.1f);
            struck.Clear();
            foreach (var hit in OverlapQuery.Circle(center, KoboldShamanRule.SpikeRadius, overlaps))
            {
                var health = hit.GetComponentInParent<HealthSystem>();
                if (health == null || health.IsDead || health.GetComponent<PlayerCombat>() == null || !struck.Add(health)) continue;
                DamageCalculator.Strike(attacker, health, DamageKind.Physical, Element.Neutral, KoboldShamanRule.SpikeDamageMultiplier);
            }
            overlaps.Clear();
        }
    }
}
