using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 벽에 박힌 화살 발사대. 플레이어가 사정거리 안(같은 높이 근처)에 있으면 일정 간격으로 직선 화살을 쏜다 (유도 없음).
    // 쏘기 직전 발사대가 붉게 깜빡여 예고한다. 예고가 시작되면 "끼릭" 소리(TrapWarn)가 나고,
    // 예고 동안 화살이 날아갈 줄을 따라 옅은 붉은 점선이 깜빡인다 (벽에 막히면 거기까지).
    // 쏜 화살은 고블린 궁수 화살과 같은 연출을 쓴다 (꼬리·스침 소리·벽에 박힘·나무 조각, GoblinArrowFx).
    // 땅 마법이 앞을 지나가면 흙으로 막혀 잠깐 쏘지 않는다 (2026-12-08 가안, ArrowTrapPlugRule, 몸이 흙색).
    public class ArrowTrap : MonoBehaviour
    {
        private const float Interval = 2.6f;
        private const float WarnTime = 0.45f;
        private const float Range = 14f;
        private const float HeightTolerance = 3f;
        private const float ArrowSpeed = 9f;
        private const float DamageMultiplier = 0.8f;
        private const float MuzzleOffset = 0.6f;
        private const float DotSpacing = 0.7f;
        private const float DotSize = 0.14f;
        private const float SoundRange = 14f;
        private static readonly Color DotColor = new Color(1f, 0.35f, 0.3f);

        private float direction;
        private float timer;
        private SpriteRenderer body;
        private Color baseColor;
        private Transform player;
        private HealthSystem playerHealth; // 쓰러진 플레이어는 겨누지 않는다
        private float nextLookup;          // 플레이어를 못 찾았을 때 다시 찾는 시각 (매 프레임 씬 검색하지 않게, Stalactite와 같음)
        private const float LookupInterval = 0.5f;
        private bool warned;
        private float pluggedUntil = -1f; // 땅 마법으로 막힌 동안 (ArrowTrapPlugRule)
        public static event System.Action Plugged; // 땅 마법으로 막았다 (한마디, 막힌 동안 다시 맞힌 것은 안 셈)
        private static readonly Color PluggedColor = new Color(0.55f, 0.4f, 0.22f);

        // 지금 예고 중인(곧 쏘는) 발사대. 화면 밖이면 HUD가 가장자리에 "!"를 띄운다 (SkillHUD.EnemyGuide.cs DrawAimWarnings).
        public static readonly HashSet<ArrowTrap> Warning = new HashSet<ArrowTrap>();
        private Transform dots;

        // position: 발사대 칸의 가운데 (월드). direction: -1 왼쪽, 1 오른쪽.
        public static ArrowTrap Create(Transform parent, Vector2 position, int direction)
        {
            var go = new GameObject("ArrowTrap");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var trap = go.AddComponent<ArrowTrap>();
            trap.direction = direction < 0 ? -1f : 1f;
            trap.body = TrapCommon.AddSprite(go.transform, "Body", TrapCommon.Frame("ArrowTrap"), Vector2.zero, new Vector2(1f, 1f),
                new Color(0.45f, 0.4f, 0.38f), 1);
            trap.body.flipX = trap.direction > 0f;
            trap.baseColor = trap.body.color;
            trap.timer = Interval * 0.6f;

            // 땅 마법을 받는 앞 둘레 (벽 면 밖으로 나오게)
            var zoneGo = new GameObject("PlugZone");
            zoneGo.transform.SetParent(go.transform, false);
            var zone = zoneGo.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(ArrowTrapPlugRule.ZoneReach, ArrowTrapPlugRule.ZoneHeight);
            zone.offset = new Vector2(trap.direction * ArrowTrapPlugRule.ZoneReach / 2f, 0f);
            zoneGo.AddComponent<ArrowTrapPlugZone>().Trap = trap;
            return trap;
        }

        private readonly System.Collections.Generic.List<SpriteRenderer> dotRenderers = new System.Collections.Generic.List<SpriteRenderer>();

        private void Update()
        {
            if (player == null)
            {
                if (warned) // 예고 중 플레이어가 사라지면(다시 시작) 가장자리 "!"·점선·붉은 몸이 남던 것 (버그 점검 2026-11-25)
                {
                    SetWarning(false);
                    body.color = baseColor;
                    timer = Mathf.Min(timer, Interval - WarnTime - 0.3f);
                }
                if (Time.time < nextLookup) return;
                nextLookup = Time.time + LookupInterval;
                var movement = FindFirstObjectByType<Player.PlayerMovement>();
                if (movement == null) return;
                player = movement.transform;
                playerHealth = movement.GetComponent<HealthSystem>();
            }

            if (ArrowTrapPlugRule.Plugged(pluggedUntil, Time.time))
            {
                timer = Mathf.Min(timer, Interval - WarnTime - 0.3f); // 뚫리면 예고부터
                body.color = PluggedColor;
                SetWarning(false);
                return;
            }

            if (!InRange())
            {
                timer = Mathf.Min(timer, Interval - WarnTime - 0.3f); // 다시 들어오면 바로 쏘지 않고 예고부터
                body.color = baseColor;
                SetWarning(false);
                return;
            }

            timer += Time.deltaTime;
            bool warning = timer >= Interval - WarnTime;
            bool blinkOn = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f;
            body.color = warning && blinkOn ? new Color(1f, 0.45f, 0.4f) : baseColor;
            SetWarning(warning);
            if (warning && dots != null)
            {
                float alpha = blinkOn ? 0.55f : 0.25f;
                var color = new Color(DotColor.r, DotColor.g, DotColor.b, alpha);
                foreach (var r in dotRenderers) // 점선 그림은 만들 때 담아 둔다 (예고 중 매 프레임 GetComponent 하던 것)
                    if (r != null) r.color = color;
            }

            if (timer >= Interval)
            {
                timer = 0f;
                SetWarning(false);
                Fire();
            }
        }

        // 땅 마법이 앞을 지나감 (ArrowTrapPlugZone). 예고 중이면 바로 멈추고, 막힌 시간을 처음부터 다시 잰다.
        public void Plug(Element element)
        {
            if (!ArrowTrapPlugRule.Plugs(element == Element.Earth)) return;
            bool fresh = !ArrowTrapPlugRule.Plugged(pluggedUntil, Time.time);
            pluggedUntil = Time.time + ArrowTrapPlugRule.PlugSeconds;
            timer = Mathf.Min(timer, Interval - WarnTime - 0.3f);
            SetWarning(false);
            body.color = PluggedColor;
            if (fresh && CameraNear()) GameAudio.PlaySfx("StoneCrack", 0.5f);
            if (fresh) Plugged?.Invoke();
        }

        // 예고 시작·끝. 시작할 때 소리와 점선을 만든다 (발판이 움직이거나 벽이 무너질 수 있으니 매번 다시 잰다).
        private void SetWarning(bool on)
        {
            if (on == warned) return;
            warned = on;
            if (on) Warning.Add(this);
            else Warning.Remove(this);
            if (dots != null)
            {
                Destroy(dots.gameObject);
                dots = null;
            }
            dotRenderers.Clear();
            if (!on) return;

            if (CameraNear())
            {
                GameAudio.PlaySfx("TrapWarn", 0.7f);
                TrapTips.Show(TrapTip.ArrowTrap);
            }
            BuildDots();
        }

        private void BuildDots()
        {
            var muzzle = (Vector2)transform.position + new Vector2(direction * MuzzleOffset, 0.05f);
            float length = Range;
            var hit = Physics2D.Raycast(muzzle, new Vector2(direction, 0f), Range, 1 << TrapCommon.GroundLayer);
            if (hit.collider != null) length = hit.distance;

            var go = new GameObject("WarnLine");
            go.transform.SetParent(transform, false);
            dots = go.transform;
            var square = SolidSpriteFactory.CreateSquare();
            for (float d = DotSpacing * 0.5f; d < length; d += DotSpacing)
            {
                var dot = new GameObject("Dot");
                dot.transform.SetParent(dots, false);
                dot.transform.position = muzzle + new Vector2(direction * d, 0f);
                dot.transform.localScale = new Vector3(DotSize * 1.6f, DotSize, 1f);
                var r = dot.AddComponent<SpriteRenderer>();
                r.sprite = square;
                r.color = new Color(DotColor.r, DotColor.g, DotColor.b, 0.4f);
                r.sortingOrder = 2;
                dotRenderers.Add(r);
            }
        }

        private void OnDisable()
        {
            SetWarning(false);
            if (body != null) body.color = baseColor; // 예고 중 붉은 몸이 남지 않게
        }

        private void OnDestroy() => Warning.Remove(this);

        private bool CameraNear()
        {
            var cam = Camera.main;
            return cam != null && Vector2.Distance(cam.transform.position, transform.position) < SoundRange;
        }

        private bool InRange()
        {
            if (playerHealth != null && playerHealth.IsDead) return false; // 쓰러진 뒤에는 예고·발사·HUD "!" 없음
            Vector2 offset = player.position - transform.position;
            return offset.x * direction > 0f && Mathf.Abs(offset.x) <= Range && Mathf.Abs(offset.y) <= HeightTolerance;
        }

        private void Fire()
        {
            var go = new GameObject("TrapArrow");
            go.transform.SetParent(transform.parent, false); // 방 아래에 둬서 방을 떠나 방이 치워지면 날던 화살도 같이 사라진다
            go.transform.position = transform.position + new Vector3(direction * MuzzleOffset, 0.05f, 0f);
            var look = EffectLibrary.CreateVisual(go.transform, "Visual", EffectLibrary.ArrowFrames, 12f, true, new Color(0.9f, 0.8f, 0.5f), 0.5f);
            var arrow = go.AddComponent<Projectile>();
            arrow.Launch(TrapCommon.Source, false, DamageKind.Physical, Element.Neutral, new Vector2(direction, 0f),
                ArrowSpeed, 0.2f, Range * 1.3f, false, DamageMultiplier);

            // 연출 (그림·소리만, 고블린 궁수 화살과 같은 GoblinArrowFx): 발사 "탁", 꼬리·스침 "슈웅", 벽에 박힘, 맞으면 나무 조각
            if (CameraNear()) GameAudio.PlaySfxPitched("BowTwang", 1.35f, 0.4f); // 시위 대신 기계 발사대: 높고 짧게
            IBlameYou.Enemies.GoblinArrowFx.Attach(go, player);
            var flight = new Vector2(direction, 0f);
            arrow.Impact = point => IBlameYou.Enemies.GoblinArrowFx.Stick(point, flight, look, go.transform.parent); // 박힌 화살도 방에 묶는다
            arrow.Hit = health => { if (!arrow.LastHitBlocked) IBlameYou.Enemies.GoblinArrowFx.Splinter(go.transform.position, flight); }; // 무적으로 막히면 조각 없이
        }
    }
}
