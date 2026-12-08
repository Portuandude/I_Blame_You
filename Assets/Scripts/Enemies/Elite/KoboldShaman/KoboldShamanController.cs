using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 정예 코볼트 주술사 (2026-12-07 가안, 규칙·수치 Chunks/KoboldShamanRule). 그림은 코볼트 그림을 보랏빛으로 물들이고 머리 위 작은 북(임시, 아트 규칙).
    // 멀리 서서(MinRange~MaxRange) 부하 코볼트를 부르고, 다친 다른 적을 치유하고, 플레이어 발밑에 가시 씨앗(경고 원 → 가시)을 심는다.
    // 가까이 붙으면 반대쪽으로 순간이동한다 (쿨타임). 불 마법에 맞으면 치유 박자가 처음부터 다시.
    // 부하는 전투 구역(IEnemyGroup)에 넣어 함께 잡아야 문이 열리고, 골드는 떨어뜨리지 않는다 (BossSummon — 무한 골드 방지).
    public class KoboldShamanController : EnemyController, IDamageModifier
    {
        private static readonly Color HealColor = new Color(0.45f, 1f, 0.55f);
        private const float WallMargin = 0.8f;
        private const float MaxBlinkDrop = 1.5f; // 순간이동 자리 땅이 지금 발보다 이만큼 넘게 낮으면 하지 않는다

        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private readonly List<HealthSystem> minions = new List<HealthSystem>();
        private readonly RaycastHit2D[] rayHits = new RaycastHit2D[4];

        private LayerMask ground;
        private float facing = -1f;
        private float moveDirection;
        private bool noticed;
        private int summoned;
        private float nextSummonAt;
        private float nextHealAt;
        private float nextBoltAt;
        private float lastBlink = -100f;
        private bool fireHitPending;

        public static event System.Action HealInterrupted; // 불 마법으로 북이 멎었다 (업적·한마디)

        protected override bool ContactDamageActive => false; // 몸으로 부딪혀서는 다치지 않는다 (가시·부하로만)

        public void Configure(LayerMask groundMask) => ground = groundMask;

        private void Start() => SetFacing(facing);

        // 피해는 그대로, 불 마법이면 다음 프레임에 치유 박자를 되돌린다 (Modify 안에서는 다른 처리를 하지 않는다 — DamageCalculator 공용 목록)
        public float Modify(float damage, DamageKind kind, Element element)
        {
            if (KoboldShamanRule.InterruptsHeal((int)element, kind == DamageKind.Magic)) fireHitPending = true;
            return damage;
        }

        protected override void OnAliveUpdate()
        {
            float now = Time.time;
            if (fireHitPending)
            {
                fireHitPending = false;
                if (noticed && nextHealAt - now < KoboldShamanRule.HealInterval - 0.5f) // 막 되돌린 박자를 또 끊었다고 하지 않는다 (불 연타에 글·한마디·업적이 겹치던 것)
                {
                    nextHealAt = now + KoboldShamanRule.HealInterval;
                    DamageNumbers.ShowText(transform.position + new Vector3(0f, 1.9f, 0f), "북이 멎었다!", new Color(1f, 0.6f, 0.3f), 0.8f);
                    HealInterrupted?.Invoke();
                }
            }

            minions.RemoveAll(m => m == null || m.IsDead);

            var target = FindTarget();
            if (target == null) { moveDirection = 0f; return; }
            float dx = target.position.x - transform.position.x;
            float distance = Vector2.Distance(transform.position, target.position);
            if (!noticed)
            {
                if (distance > KoboldShamanRule.NoticeRange) { moveDirection = 0f; return; }
                noticed = true;
                ShowNotice();
                nextSummonAt = now + KoboldShamanRule.FirstSummonDelay;
                nextHealAt = now + KoboldShamanRule.HealInterval;
                nextBoltAt = now + KoboldShamanRule.BoltInterval * 0.6f;
            }

            if (Mathf.Abs(dx) > 0.1f) SetFacing(Mathf.Sign(dx)); // 늘 플레이어를 본다 (뒷걸음질도)
            if (IsStunned) { moveDirection = 0f; return; }

            if (KoboldShamanRule.ShouldBlink(distance, now, lastBlink) && TryBlink(target.position.x)) { lastBlink = now; moveDirection = 0f; return; }

            if (KoboldShamanRule.CanSummon(minions.Count, summoned, now, nextSummonAt))
            {
                nextSummonAt = now + KoboldShamanRule.SummonInterval;
                Summon(dx);
            }

            if (now >= nextHealAt)
            {
                nextHealAt = now + KoboldShamanRule.HealInterval;
                HealPulse();
            }

            // 가시 씨앗은 알아챈 거리 안이고 벽에 가리지 않을 때만 (멀리·벽 뒤·다른 층 발밑에 심던 것, 버그 점검 2026-12-08)
            if (now >= nextBoltAt && distance <= KoboldShamanRule.NoticeRange
                && (ground == 0 || SolidCast.Linecast(BodyBounds.center, target.position + Vector3.up * 0.5f, ground).collider == null))
            {
                nextBoltAt = now + KoboldShamanRule.BoltInterval;
                ShamanThorn.Plant(gameObject, target);
            }

            int dir = KoboldShamanRule.MoveDirection(dx);
            moveDirection = dir != 0 && !LedgeAhead(dir, ground) && !WallAhead(dir) ? dir : 0f;
        }

        protected override void Move()
        {
            Rb.linearVelocity = new Vector2(moveDirection * Stats.MoveSpeedUnits, Rb.linearVelocity.y);
        }

        // 순간이동: 양옆 벽까지 거리로 갈 수 있는 범위를 재고 규칙으로 자리를 고른 뒤, 그 자리 아래 땅이 있으면 옮긴다.
        private bool TryBlink(float playerX)
        {
            var body = BodyBounds;
            Vector2 origin = new Vector2(body.center.x, body.center.y);
            float left = origin.x - WallDistance(origin, -1f) + WallMargin;
            float right = origin.x + WallDistance(origin, 1f) - WallMargin;
            float x = KoboldShamanRule.BlinkTarget(origin.x, playerX, Mathf.Min(left, origin.x), Mathf.Max(right, origin.x));
            if (Mathf.Abs(x - origin.x) < 1f) return false;

            var down = Physics2D.Raycast(new Vector2(x, body.max.y), Vector2.down, body.size.y + 4f, ground);
            if (down.collider == null || down.point.y < body.min.y - MaxBlinkDrop) return false; // 구덩이 아래층으로 떨어지지 않게

            EffectLibrary.PlayOneShot(transform.position + Vector3.up * 0.5f, EffectLibrary.TeleportFrames, 18f, new Color(0.7f, 0.45f, 1f), 0.9f);
            var landing = new Vector3(x, down.point.y + (transform.position.y - body.min.y) + 0.02f, transform.position.z);
            transform.position = landing;
            Rb.position = landing; // 보간 리지드바디가 한 프레임 번지지 않게
            Rb.linearVelocity = Vector2.zero;
            EffectLibrary.PlayOneShot(transform.position + Vector3.up * 0.5f, EffectLibrary.TeleportFrames, 18f, new Color(0.7f, 0.45f, 1f), 0.9f);
            GameAudio.PlaySfx("BlinkVanish", 0.6f, 0.1f);
            return true;
        }

        private float WallDistance(Vector2 origin, float dir)
        {
            float reach = KoboldShamanRule.BlinkDistance + 2f;
            int count = Physics2D.RaycastNonAlloc(origin, new Vector2(dir, 0f), rayHits, reach, ground);
            float best = reach;
            for (int i = 0; i < count; i++)
                if (!rayHits[i].collider.isTrigger && rayHits[i].collider.GetComponent<PlatformEffector2D>() == null) best = Mathf.Min(best, rayHits[i].distance);
            return best;
        }

        private bool WallAhead(float dir)
        {
            var body = BodyBounds;
            return WallDistance(new Vector2(body.center.x, body.center.y), dir) < body.extents.x + 0.3f;
        }

        // 부하 코볼트 하나: 주술사 앞쪽(플레이어 쪽) 1.2칸, 벽이면 제자리
        private void Summon(float dx)
        {
            float side = dx >= 0f ? 1f : -1f;
            var body = BodyBounds;
            float offset = WallDistance(new Vector2(body.center.x, body.center.y), side) > 1.6f ? side * 1.2f : 0f;
            var kobold = KoboldSpawner.SpawnKobold(transform.position + new Vector3(offset, 0.2f, 0f), EffectLibrary.Config);
            if (kobold == null) return;
            summoned++;
            kobold.gameObject.AddComponent<BossSummon>(); // 골드 없음
            EnemySquash.For(kobold.gameObject).Spawn();
            var health = kobold.GetComponent<HealthSystem>();
            var group = GetComponentInParent<IEnemyGroup>(); // 전투 구역이면 부하도 다 잡아야 문이 열린다
            if (group != null)
            {
                kobold.transform.SetParent(((Component)group).transform, true);
                group.RegisterEnemy(health);
            }
            else if (transform.parent != null) kobold.transform.SetParent(transform.parent, true);
            if (health != null) minions.Add(health);
            EnemyTelegraph.Windup(this, BodyBounds);
            EffectLibrary.PlayOneShot(kobold.transform.position + Vector3.up * 0.5f, EffectLibrary.TeleportFrames, 18f, new Color(0.7f, 0.45f, 1f), 0.9f);
            GameAudio.PlaySfx("Summon", 0.6f, 0.1f);
        }

        private readonly System.Collections.Generic.HashSet<HealthSystem> healed = new System.Collections.Generic.HashSet<HealthSystem>();

        // 치유의 북: 반경 안 다친 다른 적을 최대 체력의 HealFraction만큼
        private void HealPulse()
        {
            Vector2 center = BodyBounds.center;
            bool any = false;
            healed.Clear();
            foreach (var hit in OverlapQuery.Circle(center, KoboldShamanRule.HealRadius, overlaps))
            {
                var health = hit.GetComponentInParent<HealthSystem>();
                if (health == null || health == Health || health.IsDead || health.GetComponent<EnemyController>() == null) continue;
                if (!healed.Add(health)) continue; // 콜라이더가 여럿인 적을 한 박자에 여러 번 치유하지 않게
                // 벽·바닥 너머(아래층·벽 뒤)는 치유하지 않는다 (버그 점검 2026-12-08, 폭탄 고블린 폭발과 같게). 한쪽 발판은 막지 않는다
                if (ground != 0 && SolidCast.Linecast(center, hit.bounds.ClosestPoint(center), ground).collider != null) { healed.Remove(health); continue; }
                float amount = KoboldShamanRule.HealAmount(health.Max, health.Current);
                if (amount <= 0.5f) continue;
                health.Heal(amount);
                any = true;
                DamageNumbers.ShowText(health.transform.position + new Vector3(0f, 1.4f, 0f), $"+{Mathf.RoundToInt(amount)}", HealColor, 0.8f);
            }
            overlaps.Clear();
            if (!any) return;
            VfxPlayer.ManaRing(transform, new Vector3(0f, 0.6f, 0f), HealColor, 1.4f);
            GameAudio.PlaySfx("Pickup", 0.5f, 0.1f);
        }

        private void SetFacing(float direction)
        {
            facing = direction;
            transform.localScale = new Vector3(direction >= 0f ? 1f : -1f, 1f, 1f);
        }
    }
}
