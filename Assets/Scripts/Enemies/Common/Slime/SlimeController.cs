using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 슬라임: 감지 거리 안에 플레이어가 오면 쫓아오고, 없으면 짧은 거리를 왕복하거나 가만히 서 있는다.
    // 공격 사거리 안에 들어오면 웅크렸다가(윈드업) 플레이어 쪽으로 도약해 덮친다(공중→착지 후 회복).
    // 접촉 데미지/경직/사망은 EnemyController 공통 처리.
    public class SlimeController : EnemyController
    {
        public enum IdleBehaviour
        {
            Patrol, // 출발 위치 기준 patrolRadius 안에서 왕복
            Stand   // 가만히 서 있음
        }

        private enum AttackPhase
        {
            None,
            Windup,  // 웅크림 (프레임 0~2)
            Air,     // 도약 ~ 낙하 (프레임 3~6), 이 동안 몸통이 닿으면 공격 피해
            Recover  // 착지 스플랫 ~ 원상 복귀 (프레임 7~9)
        }

        // 공격 애니메이션(Slime_Attack, 프레임 10장)의 구간 길이와 물리 타이밍을 한곳에서 맞춘다.
        // GameAssetSetup이 이 프레임레이트로 클립을 만든다.
        public const float AttackFrameRate = 8f;
        private const int WindupFrames = 3;
        private const int AirFrames = 4;
        private const int RecoverFrames = 3;
        private const float WindupTime = WindupFrames / AttackFrameRate;
        private const float AirTime = AirFrames / AttackFrameRate;
        private const float RecoverTime = RecoverFrames / AttackFrameRate;

        private static readonly int IsAttackingParam = Animator.StringToHash("IsAttacking");

        [Header("Idle (플레이어가 근처에 없을 때)")]
        [SerializeField] private IdleBehaviour idleBehaviour = IdleBehaviour.Patrol;
        [SerializeField] private float patrolSpeed = 1.5f;
        [SerializeField] private float patrolRadius = 3f;

        [Header("Chase")]
        [SerializeField] private float chaseSpeed = 2.5f;
        [SerializeField] private float detectionRange = 8f;
        [SerializeField] private float loseRangeMultiplier = 1.25f; // 추적을 놓치는 거리 = detectionRange × 배수 (경계에서 깜빡임 방지)

        [Header("Attack (도약 덮치기)")]
        [SerializeField] private float attackRange = 4f;
        [SerializeField] private float attackCooldown = 5f; // 스포너가 공격 속도(초당 횟수)로 정한다
        [SerializeField] private float maxLeapSpeed = 8f;

        [Header("Wall Check")]
        [SerializeField] private float wallCheckDistance = 0.6f;
        [SerializeField] private float wallCheckHeight = 0.4f;
        [SerializeField] private LayerMask obstacleLayer;

        private const float ArrivalTolerance = 0.2f;

        private readonly HashSet<HealthSystem> attackedThisLeap = new HashSet<HealthSystem>();
        private readonly List<Collider2D> leapOverlaps = new List<Collider2D>(); // 도약 중 물리 프레임마다 겹침 조회 (새 배열 대신)

        private float facing = -1f;
        private float moveDirection;
        private float homeX;
        private bool chasing;

        private AttackPhase phase;
        private float phaseTimeRemaining;
        private float nextAttackTime;
        private bool leapPending;
        private Vector2 leapVelocity;
        private LandingMarkFx landMark; // 도약해 떨어질 땅 예고 (웅크림~공중)
        private bool leapAirborne; // 도약 뒤 아직 땅에 닿지 않음 (착지 연출을 한 번만, SlimeLandFx)
        private float lastLeapVy;
        private const float LandMarkRayUp = 1f;
        private const float LandMarkRayLength = 8f;

        protected override bool ContactDamageActive => phase == AttackPhase.None;

        // 다른 컴포넌트(슬라임 기사의 돌진·방패)가 잠시 몸을 직접 다룰 때 true. 이 동안 판단과 이동을 멈춘다.
        public bool Suspended { get; set; }

        // false면 맞았을 때 머리 위 체력 바를 띄우지 않는다 (보스 체력바를 쓰는 중간보스 기사).
        public bool ShowsOwnHealthBar { get; set; } = true;
        protected override bool ShowsHealthBar => ShowsOwnHealthBar;

        // 도약 공격 중이면 true (그 사이에는 기사 기술을 시작하지 않는다).
        public bool Attacking => phase != AttackPhase.None;

        // 스포너가 적의 수치를 지정할 때 사용.
        public void Configure(IdleBehaviour idle, float idleSpeed, float idleRadius, float chase, float detection)
        {
            idleBehaviour = idle;
            patrolSpeed = idleSpeed;
            patrolRadius = idleRadius;
            chaseSpeed = chase;
            detectionRange = detection;
        }

        // 이동속도만 바꾼다 (이미 구워진 프리팹에도 스탯 표의 현재 속도를 적용하려고 스폰 때 부른다).
        public void ConfigureSpeed(float idleSpeed, float chase)
        {
            patrolSpeed = idleSpeed;
            chaseSpeed = chase;
        }

        // 도약 피해는 EnemyController.StrikePlayer로 계산한다 (속성 슬라임이면 그 속성의 마법 피해).
        public void ConfigureAttack(float range, float cooldown, float leapSpeed)
        {
            attackRange = range;
            attackCooldown = cooldown;
            maxLeapSpeed = leapSpeed;
        }

        // 스포너가 이 몹이 서 있는 바닥/벽의 레이어를 알려줄 때 사용.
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
            if (Suspended)
            {
                if (phase != AttackPhase.None) EndAttack(false); // 하던 도약을 접는다: 풀린 뒤 옛 도약 속도로 튀거나 공격 중으로 남아 기사 기술을 막지 않게 (버그 점검 2026-11-24)
                RemoveLandMark(); // 기사 기술이 몸을 맡는 동안엔 예고를 지운다
                leapAirborne = false; // 몸을 맡긴 동안의 착지는 슬라임 도약 착지가 아니다 (리뷰 LOW)
                return;
            }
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
                float dx = target.position.x - transform.position.x;
                moveDirection = Mathf.Abs(dx) > ArrivalTolerance ? Mathf.Sign(dx) : 0f;
                if (moveDirection != 0f) SetFacing(moveDirection);

                // 추적 중 벽에 막히면 뒤돌지 않고 그 자리에서 멈춘다.
                if (moveDirection != 0f && WallAhead(moveDirection)) moveDirection = 0f;
                return;
            }

            if (idleBehaviour == IdleBehaviour.Stand)
            {
                moveDirection = 0f;
                return;
            }

            // 왕복: 벽에 닿거나 출발 위치 반경을 벗어나면 방향 전환. 추적 후 멀어졌다면 출발 위치 쪽으로 돌아온다.
            float offsetFromHome = transform.position.x - homeX;
            if (Mathf.Abs(offsetFromHome) > patrolRadius)
            {
                SetFacing(-Mathf.Sign(offsetFromHome));
                // 돌아가는 길이 낭떠러지·벽으로 막혔으면 여기를 새 출발 위치로 (버그 점검 2026-11-22)
                if (WallAhead(facing)) { homeX = transform.position.x; SetFacing(-facing); }
            }
            else if (WallAhead(facing))
            {
                SetFacing(-facing);
            }

            moveDirection = facing;
        }

        protected override void Move()
        {
            if (Suspended) return;
            switch (phase)
            {
                case AttackPhase.Windup:
                case AttackPhase.Recover:
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    return;

                case AttackPhase.Air:
                    if (leapPending)
                    {
                        Rb.linearVelocity = leapVelocity;
                        leapPending = false;
                    }

                    // 공중에서는 물리에 맡기고, 몸통이 닿은 대상에게 한 번씩만 공격 피해를 준다.
                    ApplyAttackDamage();
                    return;
            }

            float speed = (chasing ? chaseSpeed : patrolSpeed) * Stats.TotalMoveMultiplier;
            Rb.linearVelocity = new Vector2(moveDirection * speed, Rb.linearVelocity.y);
        }

        protected override void OnDied()
        {
            EndAttack(startCooldown: false);
        }

        private bool TryStartAttack(Transform target)
        {
            if (target == null || Time.time < nextAttackTime || IsStunned) return false;
            if (Mathf.Abs(Rb.linearVelocity.y) > 0.1f) return false; // 착지해 있을 때만

            float dx = target.position.x - transform.position.x;
            if (Mathf.Abs(dx) > attackRange) return false;
            // 아래층 플레이어를 향해 발판 끝에서 도약하면 낭떠러지로 떨어지던 것 (추적은 LedgeAhead로 멈추는데 공격은 안 봤다)
            if (target.position.y < transform.position.y - 1.5f && LedgeAhead(dx >= 0f ? 1f : -1f, obstacleLayer)) return false;

            SetFacing(dx >= 0f ? 1f : -1f);
            moveDirection = 0f;
            attackedThisLeap.Clear();
            EnterPhase(AttackPhase.Windup, WindupTime);
            EnemySquash.For(gameObject).Windup(WindupTime); // 웅크렸다가
            EnemyTelegraph.Windup(this, BodyBounds);
            RemoveLandMark();
            landMark = LandingMarkFx.Create(gameObject, BodyBounds.size.x * 1.3f);
            PlaceLandMark(PredictLandingX(target), 0f);
            if (Animator != null) Animator.SetBool(IsAttackingParam, true);
            return true;
        }

        private void UpdateAttack(Transform target)
        {
            // 경직(피격)되면 공격이 끊기고 재사용 대기에 들어간다.
            if (IsStunned)
            {
                EndAttack(startCooldown: true);
                return;
            }

            phaseTimeRemaining -= Time.deltaTime;
            UpdateLeapLanding();
            if (phase == AttackPhase.Windup && landMark == null) // 기사 기술로 잠시 지워졌다가 다시 웅크리는 중이면 되살린다 (리뷰 LOW)
                landMark = LandingMarkFx.Create(gameObject, BodyBounds.size.x * 1.3f);
            if (phase == AttackPhase.Windup && landMark != null)
                PlaceLandMark(PredictLandingX(target), 1f - Mathf.Clamp01(phaseTimeRemaining / WindupTime)); // 웅크릴수록 진해진다
            if (phaseTimeRemaining > 0f) return;

            switch (phase)
            {
                case AttackPhase.Windup:
                    if (target == null) { EndAttack(startCooldown: true); break; } // 웅크린 사이 플레이어가 쓰러졌으면 허공으로 뛰지 않는다 (버그 점검 2026-11-24)
                    BeginLeap(target);
                    EnemySquash.For(gameObject).Release(); // 뛰어오르며 늘어난다
                    EnterPhase(AttackPhase.Air, AirTime);
                    break;
                case AttackPhase.Air:
                    RemoveLandMark(); // 착지
                    EnterPhase(AttackPhase.Recover, RecoverTime);
                    break;
                case AttackPhase.Recover:
                    EndAttack(startCooldown: true);
                    break;
            }
        }

        // 체공 시간이 AirTime이 되도록 수직 속도를 정하고, 수평은 플레이어 쪽으로 (사거리 안이면 정확히 그 위치까지).
        private void BeginLeap(Transform target)
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y) * Rb.gravityScale;
            float vy = gravity * AirTime / 2f;

            float dx = target != null ? target.position.x - transform.position.x : facing * attackRange;
            float vx = Mathf.Clamp(dx / AirTime, -maxLeapSpeed, maxLeapSpeed);
            if (Mathf.Abs(vx) > 0.01f) SetFacing(Mathf.Sign(vx));

            leapVelocity = new Vector2(vx, vy);
            leapPending = true;
            leapAirborne = true;
            lastLeapVy = 0f;
            SlimeLandFx.Hop(FeetPoint(), HeavyLanding); // 뛰어오르는 순간 먼지 + "뾱" (그림·소리만)
            PlaceLandMark(transform.position.x + vx * AirTime, 1f); // 실제로 뛴 속도로 자리를 굳힌다
        }

        // 떨어지던(아래로 빠르던) 몸이 멈춘 순간 = 실제로 땅에 닿음. 꼭대기(위→아래 바뀜)나 천장 박치기는 해당 안 됨.
        private void UpdateLeapLanding()
        {
            if (!leapAirborne || leapPending) return;
            float vy = Rb.linearVelocity.y;
            if (lastLeapVy < -1f && vy > -0.1f)
            {
                leapAirborne = false;
                SlimeLandFx.Landed(gameObject, FeetPoint(), HeavyLanding); // 눌림 + 먼지 + 방울 + "퐁" (그림·소리만)
            }
            lastLeapVy = vy;
        }

        private Vector3 FeetPoint()
        {
            var bounds = BodyBounds;
            return new Vector3(bounds.center.x, bounds.min.y, 0f);
        }

        // 어미 슬라임(정예)·슬라임 기사·프리즘 젤리(중간보스)는 착지를 더 무겁게.
        private bool HeavyLanding => IBlameYou.Core.RunGold.RankOf(this) != EnemyRank.Normal;

        // BeginLeap과 같은 식: 지금 플레이어 위치로 뛰면 떨어질 x.
        private float PredictLandingX(Transform target)
        {
            float dx = target != null ? target.position.x - transform.position.x : facing * attackRange;
            float vx = Mathf.Clamp(dx / AirTime, -maxLeapSpeed, maxLeapSpeed);
            return transform.position.x + vx * AirTime;
        }

        // 떨어질 x 아래의 땅을 찾아 타원을 놓는다. 땅이 없으면(낭떠러지) 숨긴다.
        private void PlaceLandMark(float x, float strength)
        {
            if (landMark == null) return;
            float feetY = BodyBounds.min.y;
            var hit = obstacleLayer.value != 0
                ? Physics2D.Raycast(new Vector2(x, feetY + LandMarkRayUp), Vector2.down, LandMarkRayLength, obstacleLayer)
                : default;
            bool hasGround = hit.collider != null && hit.distance > 0f; // 0이면 벽 안에서 시작 → 자리를 믿지 않는다
            landMark.Place(new Vector2(x, hasGround ? hit.point.y : feetY), strength, hasGround);
        }

        private void RemoveLandMark()
        {
            if (landMark != null) landMark.Remove();
            landMark = null;
        }

        private void ApplyAttackDamage()
        {
            var bounds = BodyBounds;
            foreach (var hit in OverlapQuery.Box(bounds.center, bounds.size, leapOverlaps))
            {
                var targetHealth = hit.GetComponentInParent<HealthSystem>();
                if (targetHealth == null || targetHealth == Health) continue;
                if (targetHealth.GetComponent<EnemyController>() != null) continue; // 적끼리는 피해 없음
                if (!attackedThisLeap.Add(targetHealth)) continue;

                StrikePlayer(targetHealth);
            }
        }

        private void EnterPhase(AttackPhase next, float duration)
        {
            phase = next;
            phaseTimeRemaining = duration;
        }

        private void EndAttack(bool startCooldown)
        {
            if (phase == AttackPhase.Windup) EnemySquash.For(gameObject).Cancel(); // 웅크리다 끊기면 바로 펴기
            RemoveLandMark();
            phase = AttackPhase.None;
            leapPending = false;
            leapAirborne = false;
            if (startCooldown) nextAttackTime = Time.time + attackCooldown;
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
    }
}
