using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 근접 고블린류(고블린, 고블린 병사, 고블린 대전사) 공통 행동:
    // 감지 거리 안이면 추적하고, 공격 사거리 안이면 멈춰서 휘두른다 (예비 동작 → 판정 → 회복).
    // 공격 애니메이션(6프레임)의 3번째 프레임이 끝나는 순간 판정이 나가도록 시간을 맞춘다.
    public class GoblinController : EnemyController
    {
        private enum AttackPhase
        {
            None,
            Windup,
            Recover
        }

        public const float AttackFrameRate = 10f; // GameAssetSetup이 이 프레임레이트로 공격 클립을 만든다
        private const int WindupFrames = 3;
        private const int RecoverFrames = 3;
        private const float WindupTime = WindupFrames / AttackFrameRate;
        private const float RecoverTime = RecoverFrames / AttackFrameRate;
        private const float ArrivalTolerance = 0.2f;

        private static readonly int IsAttackingParam = Animator.StringToHash("IsAttacking");

        [Header("Behaviour")]
        [SerializeField] private float detectionRange = 10f;
        [SerializeField] private float loseRangeMultiplier = 1.25f;
        [SerializeField] private float patrolRadius = 3f;
        [SerializeField] private float patrolSpeedRatio = 0.5f;

        [Header("Attack")]
        [SerializeField] private float attackRange = 1.2f;
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.2f, 1f);
        [SerializeField] private float hitboxForward = 0.7f;
        [SerializeField] private float hitboxHeight = 0.5f;

        [Header("Wall Check")]
        [SerializeField] private float wallCheckDistance = 0.6f;
        [SerializeField] private float wallCheckHeight = 0.4f;
        [SerializeField] private LayerMask obstacleLayer;

        private readonly HashSet<HealthSystem> struck = new HashSet<HealthSystem>();

        private float facing = -1f;
        private float moveDirection;
        private float homeX;
        private bool chasing;
        private AttackPhase phase;
        private float phaseTimeRemaining;
        private float nextAttackTime;

        protected override bool ContactDamageActive => phase == AttackPhase.None;

        public void Configure(float detection, float range, Vector2 hitbox, float forward, float height)
        {
            detectionRange = detection;
            attackRange = range;
            hitboxSize = hitbox;
            hitboxForward = forward;
            hitboxHeight = height;
        }

        public void ConfigureObstacleLayer(LayerMask layer)
        {
            obstacleLayer = layer;
        }

        private void Start()
        {
            homeX = transform.position.x;
            SetFacing(facing);
        }

        protected override void OnAliveUpdate()
        {
            // 광폭화처럼 공격 속도 배율이 오르면 애니메이션도 그만큼 빨라진다.
            if (Animator != null) Animator.speed = Stats.AttackSpeedMultiplier;

            var target = FindTarget();
            UpdateChaseState(target);

            if (phase != AttackPhase.None)
            {
                UpdateAttack(target);
                return;
            }

            if (chasing && TryStartAttack(target)) return;

            if (chasing)
            {
                // 같은 층이면 사거리에서 멈추고, 위·아래 발판이면 뛰어오르거나 뚫고 내려가 따라간다 (EnemyController.ChaseStep)
                moveDirection = ChaseStep(target, attackRange * 0.8f, obstacleLayer);
                if (moveDirection != 0f) SetFacing(moveDirection);
                else if (Mathf.Abs(target.position.x - transform.position.x) > ArrivalTolerance) SetFacing(Mathf.Sign(target.position.x - transform.position.x));
                return;
            }

            float offsetFromHome = transform.position.x - homeX;
            if (Mathf.Abs(offsetFromHome) > patrolRadius)
            {
                SetFacing(-Mathf.Sign(offsetFromHome));
                // 돌아가는 길이 낭떠러지·벽으로 막혔으면 여기를 새 출발 위치로 (전에는 벽에 계속 밀거나 낭떠러지로 걸어 떨어졌다, 버그 점검 2026-11-22)
                if (WallAhead(facing)) { homeX = transform.position.x; SetFacing(-facing); }
            }
            else if (WallAhead(facing)) SetFacing(-facing);
            moveDirection = facing;
        }

        protected override void Move()
        {
            if (phase != AttackPhase.None)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                return;
            }

            float speed = Stats.MoveSpeedUnits * (chasing ? 1f : patrolSpeedRatio);
            Rb.linearVelocity = new Vector2(moveDirection * speed, Rb.linearVelocity.y);
        }

        protected override void OnDied()
        {
            EndAttack(false);
            if (Animator != null) Animator.speed = 1f;
        }

        private bool TryStartAttack(Transform target)
        {
            if (target == null || Time.time < nextAttackTime || IsStunned) return false;

            float dx = target.position.x - transform.position.x;
            float dy = Mathf.Abs(target.position.y - transform.position.y);
            if (Mathf.Abs(dx) > attackRange || dy > 1.5f) return false;

            SetFacing(dx >= 0f ? 1f : -1f);
            moveDirection = 0f;
            phase = AttackPhase.Windup;
            phaseTimeRemaining = WindupTime / Stats.AttackSpeedMultiplier;
            EnemySquash.For(gameObject).Windup(phaseTimeRemaining); // 웅크렸다가
            EnemyTelegraph.Windup(this, BodyBounds);
            VfxPlayer.AimGlint(SwingCenter() + new Vector2(0f, hitboxSize.y * 0.35f)); // 무기 쪽(판정 자리) 위에 작은 반짝
            if (Animator != null) Animator.SetBool(IsAttackingParam, true);
            return true;
        }

        private void UpdateAttack(Transform target)
        {
            // 웅크린 사이 플레이어가 쓰러지면(FindTarget = null) 시체에 휘두르지 않고 거둔다 (슬라임과 같게, 버그 점검 2026-11-24)
            if (IsStunned || (phase == AttackPhase.Windup && target == null))
            {
                EndAttack(true);
                return;
            }

            phaseTimeRemaining -= Time.deltaTime;
            if (phaseTimeRemaining > 0f) return;

            if (phase == AttackPhase.Windup)
            {
                Swing();
                EnemySquash.For(gameObject).Release(); // 휘두르는 순간 늘어난다
                phase = AttackPhase.Recover;
                phaseTimeRemaining = RecoverTime / Stats.AttackSpeedMultiplier;
            }
            else
            {
                EndAttack(true);
            }
        }

        private readonly System.Collections.Generic.List<Collider2D> swingOverlaps = new System.Collections.Generic.List<Collider2D>(); // 휘두를 때마다 새 배열 대신

        private void Swing()
        {
            struck.Clear();
            Vector2 center = SwingCenter();
            bool connected = false;
            foreach (var hit in OverlapQuery.Box(center, hitboxSize, swingOverlaps))
            {
                var targetHealth = hit.GetComponentInParent<HealthSystem>();
                if (targetHealth == null || !struck.Add(targetHealth)) continue;
                bool dodged = targetHealth.IsInvulnerable; // 대쉬·순간이동 무적으로 피했으면 맞은 불꽃 대신 헛스윙 먼지 (버그 점검 LOW)
                if (!StrikePlayer(targetHealth) || dodged) continue;
                connected = true;
                // 맞힌 자리: 판정 상자 안에서 플레이어 몸에 가장 가까운 점
                Vector2 contact = hit.bounds.ClosestPoint(center);
                GoblinSwingFx.Connected(contact, facing, IsEliteRank());
            }

            EffectLibrary.PlayOneShot(center, EffectLibrary.SlashFrames, 24f, new Color(1f, 1f, 1f, 0.5f), 0.8f, facing < 0f);

            // 연출 (그림·소리만): "붕" + 초승달 궤적, 헛스윙이면 무기 끝 아래 먼지 (GoblinSwingFx)
            bool elite = IsEliteRank();
            Vector2 pivot = (Vector2)transform.position + new Vector2(facing * 0.15f, hitboxHeight);
            float reach = hitboxForward + hitboxSize.x * 0.35f;
            GoblinSwingFx.Swing(pivot, facing, reach, elite);
            if (!connected) GoblinSwingFx.Whiffed((Vector2)transform.position + new Vector2(facing * (hitboxForward + hitboxSize.x * 0.4f), 0f), facing, elite);
        }

        private bool IsEliteRank() => IBlameYou.Core.RunGold.RankOf(this) == EnemyRank.Elite;

        private Vector2 SwingCenter() => (Vector2)transform.position + new Vector2(facing * hitboxForward, hitboxHeight);

        private void EndAttack(bool startCooldown)
        {
            if (phase == AttackPhase.Windup) EnemySquash.For(gameObject).Cancel(); // 웅크리다 끊기면 바로 펴기
            phase = AttackPhase.None;
            if (startCooldown) nextAttackTime = Time.time + Stats.AttackInterval;
            if (Animator != null) Animator.SetBool(IsAttackingParam, false);
        }

        private void UpdateChaseState(Transform target)
        {
            if (target == null)
            {
                chasing = false;
                return;
            }

            float distance = Vector2.Distance(transform.position, target.position);
            bool wasChasing = chasing;
            chasing = chasing ? distance <= detectionRange * loseRangeMultiplier : distance <= detectionRange;
            if (chasing && !wasChasing) ShowNotice(); // 알아챈 순간 머리 위 "!"
        }

        private bool WallAhead(float direction)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, wallCheckHeight);
            return LedgeAhead(direction, obstacleLayer) || Physics2D.Raycast(origin, new Vector2(direction, 0f), wallCheckDistance, obstacleLayer);
        }

        private void SetFacing(float direction)
        {
            facing = direction;
            transform.localScale = new Vector3(direction, 1f, 1f);
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(facing * hitboxForward, hitboxHeight);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(center, hitboxSize);
        }
    }
}
