using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 땅굴 코볼트 (2026-12-07 가안, 규칙·수치 Chunks/BurrowKoboldRule). 땅 위에서 잠깐 쫓다가 같은 층 가까이면 땅을 파고 들어가
    // 흙더미만 보이며 플레이어 발밑으로 기어 온다 (그동안 맞지 않는다). 발밑에 닿으면 흙더미가 들썩이는 예고 뒤 튀어나와 위로 때리고 멍하니 선다.
    // - 땅속에서는 몸 판정을 트리거로 바꾸고 이 컴포넌트가 IElementReceiver가 된다: 플레이어 마법이 흙더미에 맞으면 속성만 전달되고 사라진다.
    //   물이면 굴이 잠겨 바로 끌려 나와 더 오래 멍하다(공격 없음). 다른 속성은 "팅" 튕긴다.
    // - 몸 판정을 끄지 않는 이유: 꺼진 Collider2D의 bounds는 비어 있어 BodyBounds(예고·체력바·발판 판단)가 틀어진다.
    // 그림은 코볼트(고블린 그림에 색) 임시 + 흙더미는 단색 원 (아트 규칙: 새 그림은 pixelfx 시안 → 사람 확인 뒤).
    public class BurrowKoboldController : EnemyController, IElementReceiver
    {
        private enum Phase { Surface, Digging, Under, Warning, Dazed }

        private const float StopDistance = 0.6f;
        private const float NoticeRange = 10f;
        private const float GraceRefresh = 0.25f; // 땅속 무적을 매 프레임 이만큼씩 이어 붙인다 (튀어나오면 곧 풀린다)
        private const float ShakeAmount = 0.06f;

        private readonly List<Collider2D> eruptOverlaps = new List<Collider2D>();
        private readonly HashSet<HealthSystem> struck = new HashSet<HealthSystem>();

        private LayerMask ground;
        private Phase phase = Phase.Surface;
        private float phaseTime;
        private float facing = -1f;
        private float moveDirection;
        private bool chasing;
        private bool flushPending;
        private Collider2D body;
        private Transform mound;
        private Vector3 moundBase;
        private SpriteRenderer[] renderers;

        public bool Underground => phase == Phase.Digging || phase == Phase.Under || phase == Phase.Warning;

        public static event System.Action Flushed; // 물로 끌어냈다 (한마디·업적 후보)

        protected override bool ContactDamageActive => phase == Phase.Surface;
        protected override bool ShowsHealthBar => !Underground;

        public void Configure(LayerMask groundMask, Transform moundVisual)
        {
            ground = groundMask;
            mound = moundVisual;
            if (mound != null)
            {
                moundBase = mound.localPosition;
                mound.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            body = GetComponent<Collider2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            SetFacing(facing);
        }

        // 땅속일 때만 불린다 (몸 판정이 트리거일 때만 Projectile이 찾는다). 땅 위 몸은 평소처럼 맞는다.
        public void ReceiveElement(Element element)
        {
            if (!Underground) return;
            if (BurrowKoboldRule.Flushes((int)element)) { flushPending = true; return; }
            DamageNumbers.ShowText(transform.position + new Vector3(0f, 0.8f, 0f), "팅", new Color(0.85f, 0.8f, 0.7f), 0.6f);
        }

        protected override void OnAliveUpdate()
        {
            phaseTime += Time.deltaTime;
            if (Underground) Health.GrantGrace(GraceRefresh);

            var target = FindTarget();
            switch (phase)
            {
                case Phase.Surface: SurfaceUpdate(target); break;
                case Phase.Digging:
                    moveDirection = 0f;
                    if (flushPending) { Flush(); break; }
                    if (phaseTime >= BurrowKoboldRule.DigTime) GoUnder();
                    break;
                case Phase.Under: UnderUpdate(target); break;
                case Phase.Warning:
                    moveDirection = 0f;
                    if (flushPending) { Flush(); break; }
                    if (mound != null) mound.localPosition = moundBase + new Vector3(Random.Range(-ShakeAmount, ShakeAmount), Random.Range(0f, ShakeAmount), 0f);
                    if (phaseTime >= BurrowKoboldRule.EruptWarn) Erupt();
                    break;
                case Phase.Dazed:
                    moveDirection = 0f;
                    if (phaseTime >= currentDaze) Enter(Phase.Surface);
                    break;
            }
        }

        private float currentDaze;

        private void SurfaceUpdate(Transform target)
        {
            flushPending = false;
            if (target == null) { chasing = false; moveDirection = 0f; return; }
            float dx = target.position.x - transform.position.x;
            float dy = target.position.y - transform.position.y;
            if (!chasing && Mathf.Abs(dx) <= NoticeRange && Mathf.Abs(dy) <= 3f) { chasing = true; phaseTime = 0f; ShowNotice(); } // 알아챈 때부터 땅 위 추격 시간을 잰다 (서 있던 시간이 쌓여 보자마자 파고들던 것, 버그 점검 2026-12-07)
            if (!chasing) { moveDirection = 0f; return; }

            if (!IsStunned && Grounded() && BurrowKoboldRule.ShouldDig(phaseTime, dx, dy)) { Dig(); return; }

            moveDirection = ChaseStep(target, StopDistance, ground);
            if (moveDirection != 0f) SetFacing(moveDirection);
            else if (Mathf.Abs(dx) > 0.1f) SetFacing(Mathf.Sign(dx));
        }

        private void UnderUpdate(Transform target)
        {
            if (flushPending) { Flush(); return; }
            float dx = target != null ? target.position.x - transform.position.x : 0f;
            float direction = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : 0f;
            bool blocked = direction != 0f && (LedgeAhead(direction, ground) || WallAhead(direction));
            if (target == null || BurrowKoboldRule.ShouldErupt(phaseTime, dx, blocked))
            {
                moveDirection = 0f;
                Enter(Phase.Warning);
                GameAudio.PlaySfx("TrapWarn", 0.55f, 0.08f);
                return;
            }
            moveDirection = direction;
            SetFacing(direction);
        }

        protected override void Move()
        {
            if (Underground)
            {
                // 높이는 판 자리 그대로, 가로로만 기어 간다 (키네마틱)
                Rb.MovePosition(Rb.position + new Vector2(moveDirection * BurrowKoboldRule.UnderSpeed * Time.fixedDeltaTime, 0f));
                return;
            }
            float speed = phase == Phase.Dazed ? 0f : Stats.MoveSpeedUnits;
            Rb.linearVelocity = new Vector2(moveDirection * speed, Rb.linearVelocity.y);
        }

        protected override void OnDied()
        {
            // 땅속에선 맞지 않지만 (체력 직접 깎기 등으로) 쓰러지면 몸을 되돌려 쓰러짐 연출이 보이게 한다
            if (Underground) Surface();
        }

        private void Dig()
        {
            Enter(Phase.Digging);
            moveDirection = 0f;
            Rb.linearVelocity = Vector2.zero;
            Rb.bodyType = RigidbodyType2D.Kinematic;
            if (body != null) body.isTrigger = true;
            Health.GrantGrace(GraceRefresh);
            EffectLibrary.PlayHit(Element.Neutral, BodyBounds.center, 1f);
            GameAudio.PlaySfx("SpikeStab", 0.5f, 0.1f);
        }

        private void GoUnder()
        {
            Enter(Phase.Under);
            SetVisible(false);
            if (mound != null) { mound.localPosition = moundBase; mound.gameObject.SetActive(true); }
        }

        // 튀어나오기: 몸을 되돌리고 발밑 위쪽 상자 안 플레이어를 한 번씩 때린다
        private void Erupt()
        {
            Surface();
            var bounds = BodyBounds;
            Vector2 center = new Vector2(bounds.center.x, bounds.min.y + BurrowKoboldRule.EruptHeight / 2f);
            struck.Clear();
            foreach (var hit in OverlapQuery.Box(center, new Vector2(BurrowKoboldRule.EruptWidth, BurrowKoboldRule.EruptHeight), eruptOverlaps))
            {
                var health = hit.GetComponentInParent<HealthSystem>();
                if (health == null || health == Health || !struck.Add(health)) continue;
                StrikePlayer(health, BurrowKoboldRule.EruptDamageMultiplier);
            }
            EffectLibrary.PlayHit(Element.Neutral, center, 1.8f);
            GameAudio.PlaySfx("KingSlam", 0.5f, 0.1f);
            IBlameYou.Core.CameraFollow.ShakeMain(0.12f, 0.08f);
            Daze(BurrowKoboldRule.DazeTime);
        }

        // 물에 잠긴 굴에서 끌려 나온다: 공격 없이 더 오래 멍
        private void Flush()
        {
            flushPending = false;
            Surface();
            EffectLibrary.PlayHit(Element.Water, BodyBounds.center, 1.4f);
            GameAudio.PlaySfx("FlameSizzle", 0.6f, 0.08f);
            DamageNumbers.ShowText(transform.position + new Vector3(0f, 1.5f, 0f), "콜록!", new Color(0.7f, 0.85f, 1f), 0.75f);
            Flushed?.Invoke();
            Daze(BurrowKoboldRule.FlushDaze);
        }

        private void Daze(float seconds)
        {
            currentDaze = seconds;
            Enter(Phase.Dazed);
        }

        private void Surface()
        {
            if (body != null) body.isTrigger = false;
            Rb.bodyType = RigidbodyType2D.Dynamic;
            Rb.linearVelocity = Vector2.zero;
            SetVisible(true);
            if (mound != null) mound.gameObject.SetActive(false);
        }

        private void Enter(Phase next)
        {
            phase = next;
            phaseTime = 0f;
        }

        private void SetVisible(bool visible)
        {
            if (!visible || renderers == null) renderers = GetComponentsInChildren<SpriteRenderer>(true); // 나중에 붙은 자식(경직 별 등)도 숨긴다
            foreach (var r in renderers)
                if (r != null && (mound == null || !r.transform.IsChildOf(mound))) r.enabled = visible;
        }

        private bool Grounded()
        {
            var bounds = BodyBounds;
            return Physics2D.Raycast(new Vector2(bounds.center.x, bounds.min.y + 0.05f), Vector2.down, 0.3f, ground)
                && Rb.linearVelocity.y <= 0.1f;
        }

        private bool WallAhead(float direction)
        {
            var bounds = BodyBounds;
            Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.3f);
            return SolidCast.Raycast(origin, new Vector2(direction, 0f), bounds.extents.x + 0.15f, ground).collider != null;
        }

        private void SetFacing(float direction)
        {
            facing = direction;
            transform.localScale = new Vector3(direction, 1f, 1f);
        }
    }
}
