using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 고블린 궁수: 플레이어와 거리를 유지하며(너무 가까우면 물러나고, 멀면 다가감) 활을 쏜다.
    // 시위를 당기는 동안(공격 애니메이션 앞 4프레임) 멈춰 있다가 화살을 놓는다. 화살 피해 = 물리 데미지.
    public class GoblinArcherController : EnemyController
    {
        public const float AttackFrameRate = 10f;
        private const int DrawFrames = 4;
        private const int RecoverFrames = 2;
        private const float DrawTime = DrawFrames / AttackFrameRate;
        private const float RecoverTime = RecoverFrames / AttackFrameRate;

        private static readonly int IsAttackingParam = Animator.StringToHash("IsAttacking");

        [SerializeField] private float detectionRange = 14f;
        [SerializeField] private float preferredMinDistance = 4f;
        [SerializeField] private float shootRange = 10f;
        [SerializeField] private float arrowSpeed = 13f;
        [SerializeField] private float arrowHeight = 0.55f;
        [SerializeField] private LayerMask obstacleLayer;

        private float facing = -1f;
        private float moveDirection;
        private bool drawing;
        private bool recovering;
        private float phaseTimeRemaining;
        private float nextShotTime;
        // 지금 시위를 당기는 궁수들 (HUD가 화면 밖 궁수 쪽 가장자리에 노란 "!" 경고를 띄운다, SkillHUD.EnemyGuide.cs)
        public static readonly HashSet<GoblinArcherController> Aiming = new HashSet<GoblinArcherController>();
        public Vector3 AimPoint => ArrowOrigin();
        private bool spotted; // 플레이어를 알아챈 상태 (발견 "!"를 한 번만)
        private AimLineFx aimLine; // 시위를 당기는 동안 화살이 날아갈 쪽 점선
        private const float LoseRangeMultiplier = 1.25f;

        public void ConfigureObstacleLayer(LayerMask layer)
        {
            obstacleLayer = layer;
        }

        // 그물 코볼트 (스테이지 2 숲): 화살 대신 그물(NetShot)을 던진다. 사거리는 짧게 (KoboldNetterSpawner가 켠다)
        public bool ThrowsNets { get; set; }

        public void ConfigureRange(float shoot, float preferredMin)
        {
            shootRange = shoot;
            preferredMinDistance = preferredMin;
        }

        private void Start()
        {
            SetFacing(facing);
            nextShotTime = Time.time + 1f; // 방에 들어오자마자 쏘지 않도록
        }

        protected override void OnAliveUpdate()
        {
            var target = FindTarget();
            moveDirection = 0f;

            if (drawing || recovering)
            {
                UpdateShot(target);
                return;
            }

            if (target == null)
            {
                spotted = false; // 플레이어가 없어졌다 돌아오면(되살아남 등) 다시 알아챔
                return;
            }

            float dx = target.position.x - transform.position.x;
            float distance = Vector2.Distance(transform.position, target.position);
            if (spotted && distance > detectionRange * LoseRangeMultiplier) spotted = false; // 멀어지면 다음에 다시 알아챔
            if (distance > detectionRange) return;
            if (!spotted)
            {
                spotted = true;
                ShowNotice(); // 알아챈 순간 머리 위 "!"
            }

            SetFacing(dx >= 0f ? 1f : -1f);

            if (Mathf.Abs(dx) < preferredMinDistance) moveDirection = -Mathf.Sign(dx); // 뒷걸음
            else if (distance > shootRange) moveDirection = Mathf.Sign(dx);

            if (moveDirection != 0f && WallAhead(moveDirection)) moveDirection = 0f;

            // 그물 코볼트는 이미 묶인 플레이어에게 또 던지지 않는다 (족장과 같이, 묶여 못 움직이는 채 그물 피해만 이어지던 것 — 버그 점검 2026-11-29)
            if (distance <= shootRange && Time.time >= nextShotTime && !IsStunned && HasLineOfSight(target) && !(ThrowsNets && NetSnare.IsSnared(target.gameObject)))
            {
                drawing = true;
                Aiming.Add(this);
                moveDirection = 0f;
                phaseTimeRemaining = DrawTime;
                EnemySquash.For(gameObject).Windup(DrawTime); // 시위를 당기며 웅크림
                VfxPlayer.AimGlint(ArrowOrigin()); // 화살 끝 반짝 (곧 쏜다는 예고)
                EnemyTelegraph.Windup(this, BodyBounds);
                RemoveAimLine();
                aimLine = AimLineFx.Create(gameObject);
                UpdateAimLine(target);
                if (Animator != null) Animator.SetBool(IsAttackingParam, true);
            }
        }

        protected override void Move()
        {
            // 뒷걸음질은 앞으로 걸을 때보다 느리게.
            float speed = Stats.MoveSpeedUnits * (moveDirection == facing ? 1f : 0.7f);
            Rb.linearVelocity = new Vector2(moveDirection * speed, Rb.linearVelocity.y);
        }

        // 날고 있는 그물: 던진 코볼트가 쓰러지면 같이 거둔다 (막타 느린 화면 중에 그물이 와서 묶던 것 — 족장 그물과 같게, 버그 점검 2026-12-09)
        private Projectile flyingNet;

        private void DropFlyingNet()
        {
            if (flyingNet == null) return; // 이미 맞았거나 사거리 끝 (Unity null)
            Destroy(flyingNet.gameObject);
            flyingNet = null;
        }

        protected override void OnDied()
        {
            DropFlyingNet();
            if (drawing) EnemySquash.For(gameObject).Cancel();
            drawing = recovering = false;
            Aiming.Remove(this);
            RemoveAimLine();
            if (Animator != null) Animator.SetBool(IsAttackingParam, false);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Aiming.Remove(this);
            DropFlyingNet();
        }

        private void UpdateShot(Transform target)
        {
            if (IsStunned || (drawing && target == null)) // 당기는 중 플레이어가 쓰러지거나 사라지면 허공에 쏘지 않고 거둔다
            {
                EndShot();
                return;
            }

            phaseTimeRemaining -= Time.deltaTime;
            if (drawing) UpdateAimLine(target);
            if (phaseTimeRemaining > 0f) return;

            if (drawing)
            {
                drawing = false;
                Aiming.Remove(this);
                RemoveAimLine();
                // 당기는 사이 플레이어가 머리 위·뒤로 넘어갔으면 쏘기 직전에 돌아선다 (몸 뒤에서 화살이 나가던 것, 버그 점검 2026-11-25)
                if (target != null) SetFacing(target.position.x >= transform.position.x ? 1f : -1f);
                Release(target);
                EnemySquash.For(gameObject).Release(); // 쏘는 순간 늘어남
                recovering = true;
                phaseTimeRemaining = RecoverTime;
            }
            else
            {
                EndShot();
            }
        }

        // Release와 같은 조준 (플레이어 위치를 향함). 시위를 당길수록 진해진다.
        private void UpdateAimLine(Transform target)
        {
            if (aimLine == null) return;
            Vector2 origin = SafeArrowOrigin();
            Vector2 aimAt = target != null ? TargetCenter(target) : origin + Vector2.right * facing;
            float progress = 1f - Mathf.Clamp01(phaseTimeRemaining / DrawTime);
            aimLine.Aim(origin, aimAt, shootRange * 1.6f, obstacleLayer, progress);
        }

        private void RemoveAimLine()
        {
            if (aimLine != null) aimLine.Remove();
            aimLine = null;
        }

        // 화살은 플레이어 몸 가운데를 노린다 (예전 피벗 = 발끝을 노려 먼 거리에서 바닥에 먼저 박히거나 점프에 쉽게 빗나갔다, 2026-12-02)
        private static Vector2 TargetCenter(Transform target)
        {
            var body = target.GetComponent<Collider2D>();
            return body != null ? (Vector2)body.bounds.center : (Vector2)target.position + Vector2.up * 0.6f;
        }

        private Vector2 ArrowOrigin() => (Vector2)transform.position + new Vector2(facing * 0.4f, arrowHeight);

        // 몸(활 높이)에서 대상까지 벽이 없는지. 벽 너머로는 시위를 당기지 않는다 (버그 점검 2026-11-24)
        private bool HasLineOfSight(Transform target)
        {
            if (target == null) return false;
            Vector2 eye = (Vector2)transform.position + Vector2.up * arrowHeight;
            Vector2 goal = TargetCenter(target);
            return SolidCast.Linecast(eye, goal, obstacleLayer).collider == null; // 발판은 화살이 지나가므로 시야를 가리지 않는다 (선반 위 궁수가 아래를 쏨)
        }

        // 벽에 바짝 붙어 있으면 화살 시작점이 벽 너머가 되지 않게 몸 쪽으로 당긴다
        private Vector2 SafeArrowOrigin()
        {
            Vector2 origin = ArrowOrigin();
            Vector2 eye = (Vector2)transform.position + Vector2.up * arrowHeight;
            var hit = SolidCast.Linecast(eye, origin, obstacleLayer);
            return hit.collider != null ? hit.point + hit.normal * 0.05f : origin;
        }

        private void Release(Transform target)
        {
            Vector2 origin = SafeArrowOrigin();
            Vector2 aimAt = target != null ? TargetCenter(target) : origin + Vector2.right * facing;
            var direction = aimAt - origin;
            if (direction.sqrMagnitude < 0.01f) direction = Vector2.right * facing;

            if (ThrowsNets)
            {
                var net = NetShot.Launch(Stats, origin, direction, shootRange * 1.4f);
                if (net != null && transform.parent != null) net.transform.SetParent(transform.parent, true); // 방이 치워지면 같이
                flyingNet = net;
                return;
            }

            var go = new GameObject("Arrow");
            go.transform.position = origin;
            if (transform.parent != null) go.transform.SetParent(transform.parent, true); // 방을 떠나 방이 치워지면 날던 화살도 같이 (새 방에서 맞지 않게, 버그 점검 2026-11-24)
            var look = EffectLibrary.CreateVisual(go.transform, "Visual", EffectLibrary.ArrowFrames, 12f, true, new Color(0.9f, 0.8f, 0.5f), 0.5f);
            var arrow = go.AddComponent<Projectile>();
            arrow.Launch(Stats, false, DamageKind.Physical, Element.Neutral, direction, arrowSpeed, 0.2f,
                shootRange * 1.6f, false);

            // 연출 (그림·소리만): 팅·꼬리·스침, 벽에 박힘, 맞으면 나무 조각 (GoblinArrowFx)
            GoblinArrowFx.Released(origin);
            GoblinArrowFx.Attach(go, target);
            Vector2 flight = direction.normalized;
            arrow.Impact = point => GoblinArrowFx.Stick(point, flight, look, go.transform.parent); // 박힌 화살도 방에 묶는다 (방을 옮기면 같이 치워지게)
            arrow.Hit = health => { if (!arrow.LastHitBlocked) GoblinArrowFx.Splinter(go.transform.position, flight); }; // 무적(대시 등)으로 막히면 맞은 것처럼 조각을 튀기지 않는다
        }

        private void EndShot()
        {
            if (drawing) EnemySquash.For(gameObject).Cancel(); // 당기다 끊기면 바로 펴기
            drawing = recovering = false;
            Aiming.Remove(this);
            RemoveAimLine();
            nextShotTime = Time.time + Stats.AttackInterval;
            if (Animator != null) Animator.SetBool(IsAttackingParam, false);
        }

        private bool WallAhead(float direction)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.4f);
            return LedgeAhead(direction, obstacleLayer) || Physics2D.Raycast(origin, new Vector2(direction, 0f), 0.6f, obstacleLayer);
        }

        private void SetFacing(float direction)
        {
            facing = direction;
            transform.localScale = new Vector3(direction, 1f, 1f);
        }
    }
}
