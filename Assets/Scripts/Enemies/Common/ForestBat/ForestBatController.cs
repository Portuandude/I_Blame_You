using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 덤불 박쥐 (2026-12-07 가안, 규칙·수치 Chunks/ForestBatRule). 숲의 첫 나는 적: 중력 없이 플레이어 머리 위에서 좌우로 흔들리며 맴돌다
    // SwoopEvery초마다 끽 소리 + 깜빡임 예고 뒤, 예고를 시작한 때의 플레이어 자리로 내리꽂는다 (이때만 몸에 닿으면 다침).
    // 내리꽂은 뒤 RestTime 동안 그 자리에서 헐떡이다(때릴 틈) 다시 올라간다. 땅·벽에는 몸이 막힌다 (한쪽 발판은 지나감).
    // 그림은 단색 원(몸·날개·눈) 임시 (아트 규칙: 새 그림은 pixelfx 시안 → 사람 확인 뒤).
    public class ForestBatController : EnemyController
    {
        private enum Phase { Idle, Hover, Warn, Swoop, Rest, Climb }

        private const float WingFlapRate = 14f;
        private const float RestFlapRate = 5f;
        private const float ClimbGiveUp = 2.5f;
        private static readonly Color WarnColor = new Color(1f, 0.4f, 0.4f);

        private Phase phase = Phase.Idle;
        private float phaseTime;
        private float swayPhase;
        private Vector2 velocity;
        private Vector2 swoopDirection;
        private Transform leftWing, rightWing;
        private SpriteRenderer bodyRenderer;
        private Color baseColor = Color.white;
        private Vector3 wingScale = Vector3.one;

        public static event System.Action Swooped;      // 내리꽂기 시작 (한마디 후보)
        public static event System.Action ShotDownAloft; // 맴도는 중(헐떡이거나 내리꽂는 중 말고)에 쓰러짐 (업적·한마디)

        protected override bool ContactDamageActive => phase == Phase.Swoop;

        public void Configure(Transform left, Transform right, SpriteRenderer bodyVisual)
        {
            leftWing = left;
            rightWing = right;
            bodyRenderer = bodyVisual;
            if (bodyRenderer != null) baseColor = bodyRenderer.color;
            if (leftWing != null) wingScale = leftWing.localScale;
        }

        private void Start()
        {
            swayPhase = Random.value * 6.28f;
        }

        protected override void OnAliveUpdate()
        {
            Flap();
            if (IsStunned)
            {
                // 경직 중에는 Move가 불리지 않고 x만 밀린다: 중력이 없어 남은 위아래 속도(내리꽂기 9.5)로 바닥을 파고들던 것 (버그 점검 2026-12-07).
                // 단계 시간도 멈춘다 (경직이 예고·내리꽂기를 먹어 버리지 않게)
                velocity = Vector2.zero;
                Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, 0f);
                return;
            }
            phaseTime += Time.deltaTime;
            var target = FindTarget();
            if (target == null)
            {
                velocity = Vector2.zero;
                if (bodyRenderer != null) bodyRenderer.color = baseColor; // 예고 중 대상을 잃으면 빨갛게 남던 것
                if (phase != Phase.Idle) Enter(Phase.Idle);
                return;
            }

            Vector2 me = BodyBounds.center;
            Vector2 player = PlayerCenter(target);
            switch (phase)
            {
                case Phase.Idle:
                    velocity = Vector2.zero;
                    if (Vector2.Distance(me, player) <= ForestBatRule.NoticeRange) { ShowNotice(); Enter(Phase.Climb); }
                    break;
                case Phase.Climb:
                case Phase.Hover:
                {
                    var spot = player + new Vector2(ForestBatRule.SwayOffset(Time.time, swayPhase), ForestBatRule.HoverHeight);
                    ForestBatRule.Steer(spot.x - me.x, spot.y - me.y, phase == Phase.Climb ? ForestBatRule.ClimbSpeed : ForestBatRule.HoverSpeed,
                        out float vx, out float vy);
                    velocity = new Vector2(vx, vy);
                    // 낮은 천장·머리 위 발판에 막혀 자리에 못 닿아도 ClimbGiveUp초 뒤에는 그 자리에서 맴돌기로 (영영 오르기만 하던 것, 버그 점검 2026-12-07)
                    if (phase == Phase.Climb && (Vector2.Distance(me, spot) < 1f || phaseTime >= ClimbGiveUp)) Enter(Phase.Hover);
                    else if (phase == Phase.Hover && phaseTime >= ForestBatRule.SwoopEvery && !IsStunned) BeginWarn(player, me);
                    break;
                }
                case Phase.Warn:
                    velocity = Vector2.zero;
                    if (bodyRenderer != null) bodyRenderer.color = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? WarnColor : baseColor;
                    if (phaseTime >= ForestBatRule.SwoopWarn) BeginSwoop();
                    break;
                case Phase.Swoop:
                    velocity = swoopDirection * ForestBatRule.SwoopSpeed;
                    // 땅·벽에 막혀 거의 못 움직이면 (또는 시간이 다 되면) 멈춘다
                    if (phaseTime >= ForestBatRule.SwoopMaxTime || (phaseTime > 0.1f && !IsStunned && Rb.linearVelocity.sqrMagnitude < 1f)) Enter(Phase.Rest);
                    break;
                case Phase.Rest:
                    velocity = Vector2.zero;
                    if (phaseTime >= ForestBatRule.RestTime) Enter(Phase.Climb);
                    break;
            }

            if (Mathf.Abs(player.x - me.x) > 0.2f) transform.localScale = new Vector3(Mathf.Sign(player.x - me.x), 1f, 1f);
        }

        protected override void Move()
        {
            Rb.linearVelocity = velocity;
        }

        protected override void OnDied()
        {
            if (phase == Phase.Hover || phase == Phase.Climb || phase == Phase.Warn) ShotDownAloft?.Invoke();
            Rb.gravityScale = 3f; // 날개가 멈추면 떨어진다
            if (bodyRenderer != null) bodyRenderer.color = baseColor;
        }

        private void BeginWarn(Vector2 player, Vector2 me)
        {
            Enter(Phase.Warn);
            var direction = player - me;
            swoopDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector2.down;
            GameAudio.PlaySfx("TrapWarn", 0.5f, 0.15f);
            EnemyTelegraph.Windup(this, BodyBounds);
        }

        private void BeginSwoop()
        {
            Enter(Phase.Swoop);
            if (bodyRenderer != null) bodyRenderer.color = baseColor;
            GameAudio.PlaySfx("Dash", 0.45f, 0.1f);
            Swooped?.Invoke();
        }

        private void Enter(Phase next)
        {
            phase = next;
            phaseTime = 0f;
        }

        private void Flap()
        {
            float rate = phase == Phase.Rest ? RestFlapRate : WingFlapRate;
            float k = phase == Phase.Swoop ? 0.35f : 0.55f + 0.45f * Mathf.Sin(Time.time * rate);
            var s = new Vector3(wingScale.x, wingScale.y * k, wingScale.z);
            if (leftWing != null) leftWing.localScale = s;
            if (rightWing != null) rightWing.localScale = s;
        }

        private Transform cachedTarget;
        private Collider2D cachedBody;

        private Vector2 PlayerCenter(Transform target)
        {
            if (target != cachedTarget) { cachedTarget = target; cachedBody = target.GetComponent<Collider2D>(); }
            var body = cachedBody;
            return body != null ? (Vector2)body.bounds.center : (Vector2)target.position + Vector2.up * 0.5f;
        }
    }
}
