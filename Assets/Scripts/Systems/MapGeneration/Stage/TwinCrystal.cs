using System;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 방 이벤트 쌍둥이 수정 (2026-12-08 자동 개발 가안, Chunks/TwinCrystalRule): 방 가운데 양옆에 떠 있는 수정 둘.
    // 한쪽은 아루 베기(IMeleeTouchReceiver), 다른 쪽은 벨 마법 탄(IElementReceiver, 투사체가 멈춤)으로 TwinCrystalRule.Window초 안에 맞히면 공명해 깨진다.
    // 맞힌 수정은 맞힌 쪽 색(베기 = 흰빛, 마법 = 하늘빛)으로 빛나며 남은 시간 동안 고리가 줄어든다.
    // 그림은 정식 그림 전 자리 표시 (단색 도형, 아트 BLOCKED).
    public class TwinCrystal : MonoBehaviour
    {
        private static readonly Color IdleColor = new Color(0.62f, 0.85f, 0.95f, 0.9f);
        private static readonly Color MeleeColor = new Color(1f, 0.97f, 0.85f);
        private static readonly Color MagicColor = new Color(0.55f, 0.8f, 1f);
        private static readonly Color RingColor = new Color(1f, 1f, 1f, 0.55f);

        private readonly TwinCrystalPair pair = new TwinCrystalPair();
        private readonly SpriteRenderer[] bodies = new SpriteRenderer[2];
        private readonly SpriteRenderer[] rings = new SpriteRenderer[2];
        private readonly Vector3[] basePositions = new Vector3[2];
        private Action<Vector3> onSolved;
        private bool hinted;
        private float lastHitSound = -1f;

        // 처음 맞혔을 때 한 번 띄우는 안내 (게임을 켤 때마다 한 번, 가안 끄면 수정 자체가 없다)
        public static bool HintShown { get; set; }

        // leftGround·rightGround: 두 수정이 뜰 바닥 위 자리 (월드). onSolved: 공명한 자리(두 수정 가운데)
        public static TwinCrystal Create(Transform parent, Vector2 leftGround, Vector2 rightGround, Action<Vector3> onSolved)
        {
            var go = new GameObject("TwinCrystals");
            go.transform.SetParent(parent, false);
            go.transform.position = (leftGround + rightGround) * 0.5f;
            var crystal = go.AddComponent<TwinCrystal>();
            crystal.onSolved = onSolved;
            crystal.MakeSide(0, leftGround);
            crystal.MakeSide(1, rightGround);
            return crystal;
        }

        private void MakeSide(int side, Vector2 ground)
        {
            var go = new GameObject(side == 0 ? "CrystalLeft" : "CrystalRight");
            go.transform.SetParent(transform, true);
            go.transform.position = new Vector3(ground.x, ground.y + TwinCrystalRule.HoverHeight, 0f);
            basePositions[side] = go.transform.position;

            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); // 마름모
            body.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SolidSpriteFactory.CreateSquare();
            bodyRenderer.color = IdleColor;
            bodyRenderer.sortingOrder = -2;
            bodies[side] = bodyRenderer;

            var ring = new GameObject("Ring");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = Vector3.zero;
            var ringRenderer = ring.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = SolidSpriteFactory.CreateCircle();
            ringRenderer.color = RingColor;
            ringRenderer.sortingOrder = -3;
            rings[side] = ringRenderer;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.9f, 1.2f);

            var receiver = go.AddComponent<TwinCrystalSide>();
            receiver.Owner = this;
            receiver.Side = side;
        }

        public void Hit(int side, CrystalHit kind)
        {
            if (pair.Solved) return;
            if (!hinted && !HintShown)
            {
                HintShown = true;
                StageEvents.PostNotice("쌍둥이 수정: 한쪽은 아루의 베기, 다른 쪽은 벨의 마법으로 동시에!");
            }
            hinted = true;
            hitTimes[side] = Time.time;
            bool solved = pair.Hit(side, kind, Time.time);
            var at = basePositions[side];
            EffectLibrary.PlayHit(kind == CrystalHit.Magic ? Element.Water : Element.Neutral, at, 0.6f);
            if (Time.time - lastHitSound > 0.08f)
            {
                lastHitSound = Time.time;
                GameAudio.PlaySfx("StarShard", 0.45f, 0f);
            }
            if (solved) Shatter();
        }

        private void Shatter()
        {
            var center = (basePositions[0] + basePositions[1]) * 0.5f;
            foreach (var at in basePositions) EffectLibrary.PlayHit(Element.Water, at, 1.4f);
            GameAudio.PlaySfx("StarShard", 0.8f, 0f);
            GameAudio.PlaySfxDelayed("StarShard", 0.14f, 0.6f);
            onSolved?.Invoke(center);
            Destroy(gameObject);
        }

        private void Update()
        {
            float now = Time.time;
            for (int side = 0; side < 2; side++)
            {
                var body = bodies[side];
                if (body == null) continue;
                float bob = Mathf.Sin(now * 2.2f + side * 1.7f) * 0.12f;
                body.transform.parent.position = basePositions[side] + new Vector3(0f, bob, 0f);
                bool primed = pair.IsPrimed(side, now);
                body.color = primed ? (pair.LastKind(side) == CrystalHit.Magic ? MagicColor : MeleeColor) : IdleColor;
                var ring = rings[side];
                if (ring == null) continue;
                // 남은 공명 시간만큼 줄어드는 고리 (맞힌 직후 크고, Window가 지나면 사라짐)
                float left = primed ? Mathf.Clamp01(1f - (now - LastHitTime(side)) / TwinCrystalRule.Window) : 0f;
                float size = 0.6f + 0.9f * left;
                ring.transform.localScale = primed ? new Vector3(size, size, 1f) : Vector3.zero;
            }
        }

        private readonly float[] hitTimes = { -10f, -10f };
        private float LastHitTime(int side) => hitTimes[side];
    }
}
