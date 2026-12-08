using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 퍼즐 방 "숨은 발판"의 발판 하나 (2026-12-08 가안, 규칙·수치 Chunks/ShadowStepRules).
    // 늘 밟히는 한쪽 발판이지만 그림은 거의 투명하다. 플레이어 마법이 둘레(트리거)를 지나가면 잠깐 드러나고,
    // 불이면 더 오래, 가까운 다른 숨은 발판까지 함께 드러난다 (빛). 위에 서 있는 동안은 희미하게 보인다.
    // 떨어졌을 때 돌아갈 "안전한 땅"으로는 치지 않는다 (UnsafeGround: 보이지 않는 곳으로 되돌리지 않게).
    public class ShadowStep : MonoBehaviour, IElementTouchReceiver
    {
        private const float Thickness = 0.35f;
        private static readonly Color Body = new Color(0.78f, 0.7f, 1f);

        private static readonly List<ShadowStep> active = new List<ShadowStep>();
        public static event System.Action FireRevealed; // 불 마법이 숨은 발판을 비췄다 (한마디, 같은 순간은 스테이지에 한 번이라 여러 번 불러도 됨)

        private SpriteRenderer[] renderers;
        private BoxCollider2D solid;
        private float revealedAt = -100f;
        private float revealSeconds = ShadowStepRules.RevealSeconds;
        private float standingUntil = -10f;
        private float lastAlpha = -1f;

        // topLeft: 발판 윗면 왼쪽 끝 (월드), width: 칸 수.
        public static ShadowStep Create(Transform parent, Vector2 topLeft, int width)
        {
            var go = new GameObject("ShadowStep");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topLeft.x + width / 2f, topLeft.y - Thickness / 2f, 0f);
            go.layer = TrapCommon.GroundLayer;
            go.AddComponent<UnsafeGround>();

            var step = go.AddComponent<ShadowStep>();
            step.solid = go.AddComponent<BoxCollider2D>();
            step.solid.size = new Vector2(width, Thickness);
            step.solid.usedByEffector = true;
            step.solid.sharedMaterial = PhysicsMaterialFactory.Frictionless();
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var sprite = TrapCommon.Frame("Crumble");
            for (int i = 0; i < width; i++)
                TrapCommon.AddSprite(visual, $"Tile_{i}", sprite, new Vector2(i - (width - 1) / 2f, -0.05f),
                    new Vector2(1f, Thickness + 0.1f), Body, 0);
            step.renderers = visual.GetComponentsInChildren<SpriteRenderer>();

            // 빛을 받는 둘레: 발판 가운데 반경 RevealRadius 트리거 (땅 층이 아니라 발밑 판정·벽에 걸리지 않는다)
            var glow = new GameObject("RevealZone");
            glow.transform.SetParent(go.transform, false);
            var zone = glow.AddComponent<CircleCollider2D>();
            zone.isTrigger = true;
            zone.radius = ShadowStepRules.RevealRadius;
            glow.AddComponent<ShadowStepZone>().Step = step;

            step.Apply();
            return step;
        }

        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() => active.Remove(this);

        // 플레이어 마법이 둘레를 지나감 (ShadowStepZone이 넘겨 준다). 같은 마법이 여러 번 불러도 시간만 다시 잰다.
        public void TouchElement(Element element)
        {
            bool fire = element == Element.Fire;
            if (!fire)
            {
                Reveal(false);
                return;
            }
            float radius = ShadowStepRules.FireRevealRadius;
            foreach (var other in active)
                if (other != null && ((Vector2)(other.transform.position - transform.position)).sqrMagnitude <= radius * radius) other.Reveal(true);
            FireRevealed?.Invoke();
        }

        private void Reveal(bool fire)
        {
            bool wasHidden = !Shown;
            float seconds = ShadowStepRules.SecondsFor(fire);
            // 이미 더 오래 드러나 있는 중이면 줄이지 않는다
            float left = revealSeconds - (Time.time - revealedAt);
            if (left > seconds) return;
            revealedAt = Time.time;
            revealSeconds = seconds;
            if (wasHidden) GameAudio.PlaySfx("Switch_Tick", 0.5f, 0.1f); // 드러날 때 작은 "팅"
        }

        private bool Shown => Time.time - revealedAt < revealSeconds;

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (TrapCommon.PlayerFrom(collision.collider) == null) return;
            var feet = collision.collider.bounds;
            if (feet.min.y < solid.bounds.max.y - 0.12f) return; // 아래에서 뚫고 오르는 중
            standingUntil = Time.time + 0.15f;
        }

        private void Update() => Apply();

        private void Apply()
        {
            float alpha = ShadowStepRules.Alpha(Time.time - revealedAt, revealSeconds, Time.time < standingUntil);
            if (Mathf.Approximately(alpha, lastAlpha)) return;
            lastAlpha = alpha;
            if (renderers == null) return;
            foreach (var r in renderers)
                if (r != null) r.color = new Color(Body.r, Body.g, Body.b, alpha);
        }
    }
}
