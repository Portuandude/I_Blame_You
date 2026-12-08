using System;
using System.Collections.Generic;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 모든 적의 공통 기반: 체력/경직/접촉 데미지/사망 처리. 수치는 CombatStats(스탯 문서 값)에서 읽는다.
    // 적별 행동은 파생 클래스에서 Move(매 물리 프레임 이동)와 필요하면 OnAliveUpdate/OnDied를 구현한다.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(HealthSystem))]
    [RequireComponent(typeof(HitStun))]
    [RequireComponent(typeof(CombatStats))]
    public abstract class EnemyController : MonoBehaviour
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int IsDeadParam = Animator.StringToHash("IsDead");

        // 몸통 접촉 피해 = 물리 데미지 × 이 배율 (스탯 문서에 접촉 피해 항목이 없어 가안으로 30%).
        [Header("Contact Damage")]
        [SerializeField] private float contactDamageMultiplier = 0.3f;
        [SerializeField] private float contactDamageCooldown = 1f;

        [Header("Death")]
        [SerializeField] private float destroyDelayAfterDeath = 1.5f;

        private const float TargetSearchInterval = 0.5f;
        private const float LedgeDropLimit = 3f;

        private HitStun hitStun;
        private Collider2D bodyCollider;
        private Transform target;
        private HealthSystem targetHealthCache; // target의 체력 (FindTarget이 매번 GetComponent 하지 않게)
        private Collider2D targetBodyCache;     // target의 몸 (발 높이를 재려고, ChaseStep)
        private float nextTargetSearchTime;
        private readonly Dictionary<HealthSystem, float> lastHitTime = new Dictionary<HealthSystem, float>();
        // 접촉 피해 겹침 결과를 담아 두고 다시 쓴다 (OverlapBoxAll은 적마다 물리 프레임마다 새 배열을 만든다). 적마다 따로 둬서 피해 처리 중 다른 조회가 덮어쓰지 않는다
        private readonly List<Collider2D> contactOverlaps = new List<Collider2D>(8);

        // 적이 죽을 때 (적, 드랍 경험치). HUD가 경험치를 모은다.
        public static event Action<EnemyController, float> Killed;

        protected Rigidbody2D Rb { get; private set; }
        protected HealthSystem Health { get; private set; }
        protected Animator Animator { get; private set; }
        protected CombatStats Stats { get; private set; }
        protected bool IsDead { get; private set; }
        protected bool IsStunned => hitStun.IsStunned;
        protected Bounds BodyBounds => bodyCollider.bounds;

        // 적이 자체 공격 중일 때처럼 기본 접촉 데미지를 끄고 싶으면 파생 클래스에서 false를 반환한다.
        protected virtual bool ContactDamageActive => true;

        protected virtual void Awake()
        {
            bornTime = Time.time;
            Rb = GetComponent<Rigidbody2D>();
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate; // 카메라가 움직일 때 적도 번져 보이지 않게 (PlayerMovement 참고)
            Health = GetComponent<HealthSystem>();
            hitStun = GetComponent<HitStun>();
            if (hitStun == null) hitStun = gameObject.AddComponent<HitStun>(); // 프리팹을 재생성하기 전의 구버전 대비
            if (GetComponent<StunStars>() == null) gameObject.AddComponent<StunStars>(); // 경직 어질어질 별 (적 공통, 프리팹 재생성 불필요)
            if (GetComponent<EnemyHurtPose>() == null) gameObject.AddComponent<EnemyHurtPose>(); // 전용 피격 그림 (있는 적만)
            bodyCollider = GetComponent<Collider2D>();
            Animator = GetComponentInChildren<Animator>();
            Stats = GetComponent<CombatStats>();

            Health.HealthChanged += OnHealthChanged;
            Health.Damaged += OnDamagedShowHealthBar;
            Health.Damaged += OnDamagedSquish; // 슬라임 무리(슬라임·어미·기사·킹)만 말랑한 소리 (아래)
        }

        // 슬라임 피격음 SquishHit: 마법 적중음(Hit_속성)에 겹쳐 말랑함을 더한다. 화상 같은 연속 피해·여러 마리 동시 적중에
        // 너무 자주 울리지 않게 모든 슬라임이 쿨다운 하나를 같이 쓴다. 고블린은 기존 Hit_ 소리만.
        private const float SquishCooldown = 0.12f;
        private static float lastSquishTime = -1f;
        private bool? squishy;

        private void OnDamagedSquish(float amount)
        {
            // 이름은 스포너가 Instantiate(Awake) 뒤에 붙이므로 처음 맞을 때 정한다 (EnemyHurtPose와 같은 방식)
            if (!squishy.HasValue) squishy = EnemyHurtPose.FolderFor(name) == "Slime";
            if (!squishy.Value) return;
            if (Time.time >= lastSquishTime && Time.time - lastSquishTime < SquishCooldown) return; // (도메인 리로드 없이 다시 플레이해 Time.time이 작아져도 막히지 않게)
            lastSquishTime = Time.time;
            GameAudio.PlaySfx("SquishHit", Health.IsDead ? 0.45f : 0.6f, 0.12f);
        }

        // 머리 위 체력 바 (맞았을 때 잠깐 보임). 보스는 화면 위 보스 체력바가 있으므로 끈다.
        protected virtual bool ShowsHealthBar => true;

        private IBlameYou.UI.EnemyHealthBar healthBar;

        private void OnDamagedShowHealthBar(float amount)
        {
            if (!ShowsHealthBar || Health.IsDead) return;
            healthBar = IBlameYou.UI.EnemyHealthBar.Ping(healthBar, Health, bodyCollider);
        }

        // 넉백 (전투 손맛, 2026-11-12): 플레이어 공격에 맞은 일반 적이 경직 동안 공격자 반대쪽으로 짧게 밀려난다.
        // 처음 속도 KnockbackSpeed가 KnockbackDeceleration으로 줄어 약 0.4칸 (4² / (2 × 20)). 경직이 먼저 끝나면 거기서 멈춘다.
        // 누구를 밀지는 DamageCalculator가 정한다 (일반 등급만 — 보스·중간보스·정예는 밀리지 않음).
        public const float KnockbackSpeed = 4f;
        public const float KnockbackDeceleration = 20f;
        private float knockVelocity;
        private static LayerMask knockbackGround;
        private static bool knockbackGroundReady;
        private static LayerMask KnockbackGround
        {
            get
            {
                if (!knockbackGroundReady) { knockbackGround = EnemySpawner.GroundMask(); knockbackGroundReady = true; }
                return knockbackGround;
            }
        }

        // direction: 밀려날 가로 방향 (+1 오른쪽, -1 왼쪽). 경직에 걸려 있을 때만 의미가 있다.
        public void Knockback(float direction)
        {
            if (IsDead || !hitStun.IsStunned || Mathf.Approximately(direction, 0f)) return;
            knockVelocity = Mathf.Sign(direction) * KnockbackSpeed;
        }

        // 스포너가 적마다 다른 접촉 데미지를 지정할 때 사용.
        public void ConfigureContactDamage(float damageMultiplier, float cooldown)
        {
            contactDamageMultiplier = damageMultiplier;
            contactDamageCooldown = cooldown;
        }

        // 속성 공격을 하는 적(속성 슬라임)이면 공격(도약 등)이 그 속성의 마법 피해가 된다. 접촉 피해는 계속 물리.
        public bool HasAttackElement { get; private set; }
        public Element AttackElement { get; private set; }

        public void SetAttackElement(Element element)
        {
            HasAttackElement = true;
            AttackElement = element;
        }

        // 공격 판정이 닿은 대상에게 피해를 준다 (적끼리는 피해 없음). 피해를 줬으면 true.
        // 공격 속성이 있으면 그 속성의 마법 피해, 없으면 물리 피해.
        protected bool StrikePlayer(Component target, float multiplier = 1f)
        {
            var targetHealth = target.GetComponentInParent<HealthSystem>();
            if (targetHealth == null || targetHealth == Health) return false;
            if (targetHealth.GetComponent<EnemyController>() != null) return false;

            if (HasAttackElement) DamageCalculator.Strike(Stats, targetHealth, DamageKind.Magic, AttackElement, multiplier);
            else DamageCalculator.Strike(Stats, targetHealth, DamageKind.Physical, Element.Neutral, multiplier);
            return true;
        }

        // 추적/감지 대상(플레이어). 없거나 사라졌으면 일정 간격으로만 다시 찾아서 매 프레임 탐색하지 않는다.
        protected Transform FindTarget()
        {
            if (target == null && Time.time >= nextTargetSearchTime)
            {
                var player = FindFirstObjectByType<PlayerMovement>();
                target = player != null ? player.transform : null;
                targetHealthCache = target != null ? target.GetComponent<HealthSystem>() : null;
                targetBodyCache = target != null ? target.GetComponent<Collider2D>() : null;
                nextTargetSearchTime = Time.time + TargetSearchInterval;
            }

            // 플레이어가 죽었으면 더 이상 쫓지 않는다.
            if (target != null && targetHealthCache != null && targetHealthCache.IsDead) return null;

            return target;
        }

        // ---- 추적 발판 오르내리기 (2026-12-02 사람 지시: "발판 위로 올라가거나 내려오면 못 따라오더라") ----
        // 근접 적(고블린류·슬라임·코볼트)이 추적할 때 부른다. 감지기 값을 재서 ChaseNavRule에 묻고,
        // 위 발판·낮은 턱이면 뛰어오르고(점프는 다음 물리 프레임 Move 뒤에 넣음), 아래면 한쪽 발판을 잠깐 무시해 뚫고 내려간다.
        // 돌려주는 값은 걸어갈 방향(-1, 0, +1). stopDistance: 같은 층에서 이 가로 거리 안이면 멈춘다.
        private const float NavJumpCooldown = 0.6f;
        private const float DropIgnoreTime = 0.4f;
        private bool navJumpPending;
        private float navJumpVelocity;
        private float nextNavJumpTime;
        private Collider2D droppedPlatform;
        private float dropRestoreTime;
        private readonly RaycastHit2D[] navHits = new RaycastHit2D[8];

        protected float ChaseStep(Transform chaseTarget, float stopDistance, LayerMask ground)
        {
            if (chaseTarget == null) return 0f;
            var body = BodyBounds;
            float feetY = body.min.y;
            float targetFeetY = targetBodyCache != null && chaseTarget == target ? targetBodyCache.bounds.min.y : chaseTarget.position.y;
            float dx = chaseTarget.position.x - body.center.x;
            float dir = Mathf.Abs(dx) > ChaseNavRule.ArrivalTolerance ? Mathf.Sign(dx) : 0f;

            var under = FirstHit(new Vector2(body.center.x, feetY + 0.05f), Vector2.down, 0.3f, ground, true);
            var senses = new ChaseNavRule.Senses
            {
                Dx = dx,
                Dy = targetFeetY - feetY,
                Grounded = under.collider != null && Rb.linearVelocity.y <= 0.1f,
                OnOneWay = under.collider != null && under.collider.usedByEffector,
                WallAheadHeight = dir != 0f ? StepHeightAhead(body, dir, ground) : 0f,
                LedgeAhead = dir != 0f && LedgeAhead(dir, ground),
                DropDepth = dir != 0f ? DropDepthAhead(body, dir, ground) : float.PositiveInfinity,
                PlatformAbove = PlatformAboveHeight(body, dir, ground),
            };

            var decision = ChaseNavRule.Decide(senses, stopDistance);
            switch (decision.Action)
            {
                case ChaseNavRule.Action.Jump:
                    if (Time.time >= nextNavJumpTime)
                    {
                        float gravity = Mathf.Abs(Physics2D.gravity.y) * Rb.gravityScale;
                        navJumpVelocity = ChaseNavRule.JumpVelocity(decision.JumpRise, gravity);
                        navJumpPending = navJumpVelocity > 0f;
                        nextNavJumpTime = Time.time + NavJumpCooldown;
                    }
                    return decision.Direction;
                case ChaseNavRule.Action.DropThrough:
                    if (under.collider != null && bodyCollider != null)
                    {
                        // 앞서 뚫은 다른 발판이 아직 꺼져 있으면 먼저 되돌린다 (기록을 덮어써 영영 통과하게 되지 않게)
                        if (droppedPlatform != null && droppedPlatform != under.collider) Physics2D.IgnoreCollision(bodyCollider, droppedPlatform, false);
                        Physics2D.IgnoreCollision(bodyCollider, under.collider, true);
                        droppedPlatform = under.collider;
                        dropRestoreTime = Time.time + DropIgnoreTime;
                    }
                    return decision.Direction;
                case ChaseNavRule.Action.Walk:
                    return decision.Direction;
                default:
                    return 0f;
            }
        }

        // 뚫고 내려간 발판과의 충돌을 다시 켠다 (몸이 발판을 다 지나간 뒤에)
        private void RestoreDroppedPlatform()
        {
            if (droppedPlatform == null || Time.time < dropRestoreTime) return;
            if (bodyCollider != null && bodyCollider.bounds.Intersects(droppedPlatform.bounds)) return;
            if (bodyCollider != null) Physics2D.IgnoreCollision(bodyCollider, droppedPlatform, false);
            droppedPlatform = null;
        }

        // 트리거·뚫고 내려가는 중인 발판을 빼고 첫 충돌. oneWayCounts=false면 한쪽 발판도 뺀다.
        private RaycastHit2D FirstHit(Vector2 origin, Vector2 direction, float distance, LayerMask ground, bool oneWayCounts)
        {
            int count = Physics2D.RaycastNonAlloc(origin, direction, navHits, distance, ground);
            RaycastHit2D best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = navHits[i];
                if (hit.collider == null || hit.collider.isTrigger || hit.collider == droppedPlatform || hit.collider == bodyCollider) continue;
                if (!oneWayCounts && hit.collider.usedByEffector) continue;
                if (hit.distance < bestDistance) { best = hit; bestDistance = hit.distance; }
            }
            return best;
        }

        // 바로 앞 단단한 턱의 높이 (발 기준). 막힘 없으면 0, 오를 수 없게 높으면 큰 값. 한쪽 발판은 옆으로 막지 않으니 턱이 아니다.
        private float StepHeightAhead(Bounds body, float dir, LayerMask ground)
        {
            float front = body.center.x + dir * body.extents.x;
            if (FirstHit(new Vector2(front, body.min.y + 0.25f), new Vector2(dir, 0f), 0.4f, ground, false).collider == null) return 0f;
            float top = ChaseNavRule.MaxJumpRise + 0.5f;
            var down = FirstHit(new Vector2(front + dir * 0.45f, body.min.y + top), Vector2.down, top, ground, false);
            if (down.collider == null) return 0f;
            if (down.distance <= 0.01f) return 99f; // 위에서 내려 쏜 자리부터 벽 안 = 너무 높은 벽
            return Mathf.Max(0.01f, top - down.distance);
        }

        // 앞쪽 아래 바닥까지 깊이 (못 찾으면 무한대)
        private float DropDepthAhead(Bounds body, float dir, LayerMask ground)
        {
            Vector2 ahead = new Vector2(body.center.x + dir * (body.extents.x + 0.3f), body.min.y + 0.1f);
            var hit = FirstHit(ahead, Vector2.down, ChaseNavRule.MaxSafeDrop + 0.5f, ground, true);
            return hit.collider != null ? hit.distance - 0.1f : float.PositiveInfinity;
        }

        // 머리 위(지금 자리, 가는 쪽 한 칸 앞)에서 뛰어 오를 수 있는 한쪽 발판 윗면 높이. 단단한 천장에 먼저 막히면 그 자리는 없다.
        private float PlatformAboveHeight(Bounds body, float dir, LayerMask ground)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && dir == 0f) break;
                float x = body.center.x + dir * 1.2f * i;
                var hit = FirstHit(new Vector2(x, body.max.y + 0.05f), Vector2.up, ChaseNavRule.MaxJumpRise, ground, true);
                if (hit.collider == null || !hit.collider.usedByEffector) continue;
                best = Mathf.Min(best, hit.collider.bounds.max.y - body.min.y);
            }
            return best;
        }

        // 바로 앞에 디딜 땅이 없으면(낭떠러지나 3칸 넘게 꺼진 곳) true. 순찰/추적 중 스스로 떨어지지 않게 벽처럼 취급한다.
        // 공중에 떠 있을 때(도약 중)는 판단하지 않는다.
        protected bool LedgeAhead(float direction, LayerMask ground)
        {
            var bounds = BodyBounds;
            Vector2 feet = new Vector2(bounds.center.x, bounds.min.y + 0.05f);
            if (!Physics2D.Raycast(feet, Vector2.down, 0.3f, ground)) return false;

            Vector2 ahead = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.25f), bounds.min.y + 0.1f);
            return !Physics2D.Raycast(ahead, Vector2.down, LedgeDropLimit, ground);
        }

        // 발견 "!": 플레이어를 못 보다가 알아챈 순간 파생 클래스가 부른다. 머리 위 노란 "!" + 작은 소리 Notice.
        // 같은 적은 NoticeCooldown 동안 다시 띄우지 않고(추적 경계에서 깜빡임 방지), 소리는 여러 마리가 한꺼번에 알아채도 한 번만.
        private const float NoticeCooldown = 4f;
        private const float NoticeSfxCooldown = 0.25f;
        private const float NoticeHeight = 0.5f; // 몸 윗면에서 띄우는 높이
        private static readonly Color NoticeColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color EliteNoticeColor = new Color(0.78f, 0.45f, 1f);
        private static float lastNoticeSfxTime = -1f;
        private const float NoticeBornGrace = 0.4f; // 막 나타난 적(구역 소환·분열)은 이미 싸우는 중이라 "!" 없음
        private float nextNoticeTime;
        private float bornTime;

        protected void ShowNotice()
        {
            if (IsDead || Time.time < nextNoticeTime || Time.time - bornTime < NoticeBornGrace) return;
            nextNoticeTime = Time.time + NoticeCooldown;
            var body = BodyBounds;
            bool elite = IBlameYou.Core.RunGold.RankOf(this) == EnemyRank.Elite; // 정예는 더 크고 보라 "!!" (정예 경고와 같은 계열)
            DamageNumbers.ShowText(new Vector3(body.center.x, body.max.y + NoticeHeight, 0f), elite ? "!!" : "!",
                elite ? EliteNoticeColor : NoticeColor, elite ? 1.5f : 1.15f);
            if (lastNoticeSfxTime > Time.unscaledTime) lastNoticeSfxTime = -1f; // (도메인 리로드 없이 다시 플레이해 시계가 0부터면 지난 판 값을 버린다, 버그 점검 2026-11-29)
            if (lastNoticeSfxTime >= 0f && Time.unscaledTime - lastNoticeSfxTime < NoticeSfxCooldown) return;
            lastNoticeSfxTime = Time.unscaledTime;
            GameAudio.PlaySfx("Notice", 0.5f);
        }

        // 생존 중 매 프레임 실행 (감지, 방향 전환 등 판단 로직).
        protected virtual void OnAliveUpdate() { }

        // 생존 중이고 경직 상태가 아닐 때 매 물리 프레임 실행 (이동 로직).
        protected abstract void Move();

        // 체력이 0이 되어 사망 처리에 들어간 직후 한 번 호출.
        protected virtual void OnDied() { }

        // 쓰러질 때 별·하트 펑을 띄울지. 보스는 자체 연출이 있어 끈다.
        protected virtual bool PlaysDeathPop => true;

        private void Update()
        {
            if (IsDead) return;

            OnAliveUpdate();

            // 경직 중(넉백으로 밀리는 동안)에는 걷기 그림이 돌지 않게 0
            if (Animator != null) Animator.SetFloat(SpeedParam, hitStun.IsStunned ? 0f : Mathf.Abs(Rb.linearVelocity.x));
        }

        private void FixedUpdate()
        {
            RestoreDroppedPlatform();
            if (IsDead || hitStun.IsStunned)
            {
                navJumpPending = false; // 맞아서 경직되면 하려던 점프는 접는다
                // 경직 중에는 넉백 속도만 (줄어들며) 남는다. 죽으면 바로 멈춘다.
                // 넉백이 낭떠러지 끝에 닿으면 거기서 멈춘다 (적이 스스로 걷지 않는 것과 같은 기준, LedgeAhead — 버그 점검 2026-11-24)
                if (!IsDead && knockVelocity != 0f && LedgeAhead(Mathf.Sign(knockVelocity), KnockbackGround)) knockVelocity = 0f;
                float x = IsDead ? 0f : knockVelocity;
                knockVelocity = Mathf.MoveTowards(knockVelocity, 0f, KnockbackDeceleration * Time.fixedDeltaTime);
                Rb.linearVelocity = new Vector2(x, Rb.linearVelocity.y);
                return;
            }
            knockVelocity = 0f;

            Move();
            if (navJumpPending)
            {
                navJumpPending = false;
                // 그사이 키네마틱이 된 몸(땅굴 코볼트가 파고듦 등)은 속도를 주면 계속 떠오른다 (버그 점검 2026-12-08)
                if (Rb.bodyType == RigidbodyType2D.Dynamic) Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, navJumpVelocity);
            }
            if (ContactDamageActive) ApplyContactDamage();
        }

        // 플레이어와 몸체 충돌은 꺼져 있어(밀어내지 않기 위해) 충돌 콜백 대신 겹침 조회로 접촉 데미지를 준다.
        private void ApplyContactDamage()
        {
            var bounds = BodyBounds;
            var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers }; // OverlapBoxAll과 같은 결과
            Physics2D.OverlapBox(bounds.center, bounds.size, 0f, filter, contactOverlaps);
            foreach (var hit in contactOverlaps)
            {
                // 지형(강체 없음)과 자기 몸은 건너뛴다: 발밑 타일 콜라이더마다 GetComponentInParent로 계층을 올라가던 것 (맞을 대상인 플레이어는 강체가 있다)
                var body = hit.attachedRigidbody;
                if (body == null || body == Rb) continue;
                var targetHealth = hit.GetComponentInParent<HealthSystem>();
                if (targetHealth == null || targetHealth == Health) continue;
                if (targetHealth.GetComponent<EnemyController>() != null) continue; // 적끼리는 피해 없음

                if (lastHitTime.TryGetValue(targetHealth, out float last) && Time.time - last < contactDamageCooldown) continue;
                if (targetHealth.IsInvulnerable) continue; // 무적(대시·순간이동) 중 닿은 것은 쿨다운을 쓰지 않는다: 무적이 끝난 뒤 바로 맞을 수 있게 (버그 점검 2026-12-08)

                DamageCalculator.Strike(Stats, targetHealth, DamageKind.Physical, Element.Neutral, contactDamageMultiplier);
                lastHitTime[targetHealth] = Time.time;
            }
        }

        // 죽지 않고 사라지는 적(보물 고블린 도주)이 Destroy가 일어나기 전 같은 프레임에 피해를 받아도 처치(Killed·골드·경험치)로 치지 않게 (버그 점검 2026-11-25)
        protected void MarkGone() => IsDead = true;

        private void OnHealthChanged(float current, float max)
        {
            if (current > 0f || IsDead) return;

            IsDead = true;
            if (Animator != null) Animator.SetBool(IsDeadParam, true);
            GameAudio.PlaySfx("EnemyDie", 0.6f);
            // 어미 슬라임은 분열 연출(SplitOnDeath)이 따로 있어 펑을 띄우지 않는다
            if (PlaysDeathPop && GetComponent<SplitOnDeath>() == null)
                VfxPlayer.DeathPop(transform.position + Vector3.up * 0.4f, Mathf.Abs(transform.localScale.y));
            if (IBlameYou.Core.RunGold.RankOf(this) == EnemyRank.Elite) PlayEliteDefeatFx();
            OnDied();
            Destroy(gameObject, destroyDelayAfterDeath); // 먼저 예약: Killed 구독자가 예외를 내도 시체가 남지 않게 (지연 파괴라 구독자는 아직 이 몸을 읽을 수 있다)
            Killed?.Invoke(this, Stats != null ? Stats.Stats.experience : 0f);
        }

        // 정예 처치 연출 (전투 손맛, 2026-11-12): 어미 슬라임·고블린 대전사를 쓰러뜨리면 작은 화면 흔들림 + 몸 가운데에 큰 별 펑.
        // 어미 슬라임은 분열 연출(SplitOnDeath)이 따로 있어 흔들림만. 등급은 골드 표와 같은 기준(RunGold.RankOf — 기사·킹은 제외).
        private const float EliteShakeDuration = 0.18f;
        private const float EliteShakeMagnitude = 0.1f;
        private const float ElitePopScale = 1.8f;

        private void PlayEliteDefeatFx()
        {
            IBlameYou.Core.CameraFollow.ShakeMain(EliteShakeDuration, EliteShakeMagnitude);
            if (GetComponent<SplitOnDeath>() == null)
                VfxPlayer.DeathPop(transform.position + Vector3.up * 0.6f, Mathf.Abs(transform.localScale.y) * ElitePopScale);
        }

        protected virtual void OnDestroy()
        {
            if (Health != null) Health.HealthChanged -= OnHealthChanged;
            if (droppedPlatform != null && bodyCollider != null) Physics2D.IgnoreCollision(bodyCollider, droppedPlatform, false);
        }
    }
}
