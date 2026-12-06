using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 폭탄 고블린 (2026-12-06 가안, 규칙·수치 Chunks/BombGoblinRule). 무기 없이 쫓아오다 가까워지면 도화선에 불을 붙이고
    // 빨갛게 깜빡이며 더 빨리 달려와 FuseTime 뒤 터진다 (플레이어·주변 적 모두). 그림은 고블린 그림을 붉게 물들인 임시 (아트 규칙).
    // - B의 물 마법이 불 붙은 몸에 맞으면 꺼진다: "치익" 김 + 잠깐 멍, RelightLock 동안 다시 못 붙인다.
    // - 불 마법은 언제든 바로 터뜨린다. 불이 붙은 채 쓰러져도 그 자리에서 터진다.
    // 속성은 IDamageModifier.Modify로만 알 수 있는데 그 안에서 다시 Strike를 부르면 안 되므로(DamageCalculator 공용 목록),
    // 반응은 표시만 해 두고 다음 프레임(또는 바로 쓰러졌으면 OnDied)에 처리한다.
    public class BombGoblinController : EnemyController, IDamageModifier
    {
        private static readonly Color LitColor = new Color(1f, 0.35f, 0.2f);
        private const float BlinkRate = 10f;
        private const float StopDistance = 0.3f;

        private readonly List<Collider2D> blastOverlaps = new List<Collider2D>(); // 터질 때마다 새 배열 대신
        private readonly HashSet<HealthSystem> blasted = new HashSet<HealthSystem>();

        private LayerMask ground;
        private float facing = -1f;
        private float moveDirection;
        private bool chasing;
        private bool lit;
        private float fuseLeft;
        private float relightLockUntil;
        private float dazedUntil;
        private bool exploded;
        private BombReaction pending = BombReaction.None;
        private SpriteRenderer body;
        private Color baseColor = Color.white;

        public bool Lit => lit;

        public static event System.Action Defused;          // 물 마법으로 도화선이 꺼졌다 (업적)
        public static event System.Action FireDetonated;    // 불 마법에 맞아 터졌다 (한마디)
        public static event System.Action<int> BlastKilled; // 폭발로 쓰러진 다른 적 수 (0이면 오지 않는다, 업적)

        protected override bool ContactDamageActive => false; // 몸으로 부딪혀서는 다치지 않는다 (폭발로만)

        public void Configure(LayerMask groundMask) => ground = groundMask;

        private void Start()
        {
            body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) baseColor = body.color;
            SetFacing(facing);
        }

        // 피해는 그대로 두고 속성 반응만 적어 둔다.
        public float Modify(float damage, DamageKind kind, Element element)
        {
            var reaction = BombGoblinRule.React((int)element, kind == DamageKind.Magic, lit);
            if (reaction == BombReaction.Detonate || pending == BombReaction.None) pending = reaction;
            return damage;
        }

        protected override void OnAliveUpdate()
        {
            if (pending != BombReaction.None)
            {
                var reaction = pending;
                pending = BombReaction.None;
                if (reaction == BombReaction.Detonate) { FireDetonated?.Invoke(); Explode(); return; }
                if (reaction == BombReaction.Defuse && lit) Defuse();
            }

            var target = FindTarget();
            if (lit)
            {
                fuseLeft -= Time.deltaTime;
                if (body != null) body.color = Mathf.Repeat(Time.time * BlinkRate, 1f) < 0.5f ? LitColor : baseColor;
                if (fuseLeft <= 0f) { Explode(); return; }
            }

            if (Time.time < dazedUntil) { moveDirection = 0f; return; }

            if (target == null) { chasing = false; moveDirection = 0f; return; }
            float dx = target.position.x - transform.position.x;
            float dy = Mathf.Abs(target.position.y - transform.position.y);
            float distance = Vector2.Distance(transform.position, target.position);
            if (!chasing && distance <= 10f) { chasing = true; ShowNotice(); }
            if (!chasing) { moveDirection = 0f; return; }

            if (!lit && !IsStunned && BombGoblinRule.ShouldLight(distance, dy, Time.time, relightLockUntil)) Light();

            moveDirection = ChaseStep(target, StopDistance, ground);
            if (moveDirection != 0f) SetFacing(moveDirection);
            else if (Mathf.Abs(dx) > 0.1f) SetFacing(Mathf.Sign(dx));
        }

        protected override void Move()
        {
            float speed = Stats.MoveSpeedUnits * (lit ? BombGoblinRule.LitSpeedMultiplier : 1f);
            Rb.linearVelocity = new Vector2(moveDirection * speed, Rb.linearVelocity.y);
        }

        protected override void OnDied()
        {
            bool byFire = pending == BombReaction.Detonate;
            if (!BombGoblinRule.ExplodesOnDeath(lit, byFire)) return;
            if (byFire && !exploded) FireDetonated?.Invoke();
            Explode();
        }

        private void Light()
        {
            lit = true;
            fuseLeft = BombGoblinRule.FuseTime;
            EnemyTelegraph.Windup(this, BodyBounds);
            GameAudio.PlaySfx("FlameHiss", 0.7f, 0.08f);
        }

        private void Defuse()
        {
            lit = false;
            relightLockUntil = Time.time + BombGoblinRule.RelightLock;
            dazedUntil = Time.time + BombGoblinRule.DefuseStun;
            if (body != null) body.color = baseColor;
            GameAudio.PlaySfx("FlameSizzle", 0.8f, 0.05f);
            Defused?.Invoke();
            EffectLibrary.PlayHit(Element.Water, transform.position + Vector3.up * 0.9f, 1.2f);
            DamageNumbers.ShowText(transform.position + new Vector3(0f, 1.6f, 0f), "치익…", new Color(0.7f, 0.85f, 1f), 0.7f);
        }

        // 폭발: 반경 안 플레이어(고블린 공격력 × 배율)와 다른 적(고정 피해)을 한 번씩. 그다음 자기 몸을 쓰러뜨린다 (처치로 친다).
        private void Explode()
        {
            if (exploded) return;
            exploded = true;
            lit = false;
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.45f);

            EffectLibrary.PlayHit(Element.Fire, center, 3f);
            VfxPlayer.Shockwave(transform.position, 1.4f);
            GameAudio.PlaySfx("KingSlam", 0.75f, 0.05f);
            IBlameYou.Core.CameraFollow.ShakeMain(0.2f, 0.12f);

            blasted.Clear();
            blasted.Add(Health);
            float enemyMultiplier = BombGoblinRule.EnemyDamage / Mathf.Max(1f, Stats.Stats.physicalDamage);
            int killed = 0;
            foreach (var hit in OverlapQuery.Circle(center, BombGoblinRule.Radius, blastOverlaps))
            {
                var health = hit.GetComponentInParent<HealthSystem>();
                if (health == null || health.IsDead || blasted.Contains(health)) continue;
                // 벽·바닥 너머(옆 방·아래층)는 맞히지 않는다 (버그 점검 2026-12-07). 한쪽 발판은 막지 않는다 (SolidCast)
                if (ground != 0 && SolidCast.Linecast(center, hit.bounds.ClosestPoint(center), ground).collider != null) continue;
                blasted.Add(health);
                if (health.GetComponent<EnemyController>() != null)
                {
                    DamageCalculator.Strike(Stats, health, DamageKind.Physical, Element.Neutral, enemyMultiplier);
                    if (health.IsDead) killed++;
                }
                else
                    StrikePlayer(health, BombGoblinRule.PlayerDamageMultiplier);
            }

            if (killed > 0) BlastKilled?.Invoke(killed);
            if (body != null) body.color = baseColor;
            if (!Health.IsDead) Health.Drain(Health.Current);
        }

        private void SetFacing(float direction)
        {
            facing = direction;
            transform.localScale = new Vector3(direction, 1f, 1f);
        }
    }
}
