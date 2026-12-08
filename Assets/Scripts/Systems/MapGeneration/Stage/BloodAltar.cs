using System;
using IBlameYou.Player;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 피의 제단 (2026-12-08 자동 개발 가안, Chunks/BloodAltarRule): 좌우 전투 방 가운데에 서는 붉은 제단.
    // 앞에 서면 머리 위에 "[W] 피 바치기 (체력 N)"이 뜨고, W(또는 ↑)를 누르면 ChunkStreamer가 체력을 깎고 유물 상자를 놓는다 (onOffer가 true면 제단은 사라진다).
    // 체력이 모자라면 흐린 글자와 안내만. 그림은 정식 그림 전 자리 표시 (단색 도형, 아트 BLOCKED). 구조는 WarpStone과 같다.
    public class BloodAltar : MonoBehaviour
    {
        private const float PromptHeight = 2.0f;
        private static readonly Color StoneColor = new Color(0.42f, 0.16f, 0.2f);
        private static readonly Color GlowColor = new Color(0.95f, 0.22f, 0.25f, 0.8f);
        private static readonly Color PromptOn = new Color(1f, 0.957f, 0.839f);
        private static readonly Color PromptOff = new Color(0.7f, 0.7f, 0.75f);

        private Func<float> cost;       // 지금 바칠 체력 (최대 체력 × 비율)
        private Func<bool> onOffer;     // 바쳤으면 true (체력이 모자라면 false)
        private PlayerMovement touching;
        private PlayerControlState control;
        private TextMesh prompt;
        private SpriteRenderer glow;
        private Vector3 glowScale;

        public static BloodAltar Create(Transform parent, Vector2 groundCenter, Func<float> cost, Func<bool> onOffer)
        {
            var go = new GameObject("BloodAltar");
            go.transform.SetParent(parent, false);
            go.transform.position = groundCenter;

            var body = new GameObject("Stone");
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            body.transform.localScale = new Vector3(1.4f, 0.9f, 1f);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SolidSpriteFactory.CreateSquare();
            bodyRenderer.color = StoneColor;
            bodyRenderer.sortingOrder = -3; // 플레이어 뒤

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            glowGo.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            var glowRenderer = glowGo.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SolidSpriteFactory.CreateCircle();
            glowRenderer.color = GlowColor;
            glowRenderer.sortingOrder = -2;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 2f);
            trigger.offset = new Vector2(0f, 1f);

            var stone = go.AddComponent<BloodAltar>();
            stone.cost = cost;
            stone.onOffer = onOffer;
            stone.glow = glowRenderer;
            stone.glowScale = glowGo.transform.localScale;
            stone.prompt = CreatePrompt(go.transform);
            stone.prompt.gameObject.SetActive(false);
            return stone;
        }

        private static TextMesh CreatePrompt(Transform parent)
        {
            var go = new GameObject("Prompt");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, PromptHeight, 0f);
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.fontStyle = FontStyle.Bold;
            mesh.characterSize = 0.05f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            var renderer = go.GetComponent<MeshRenderer>();
            if (font != null) renderer.sharedMaterial = font.material;
            renderer.sortingOrder = 5;
            return mesh;
        }

        // 방금 옮겨 온 자리에 서 있으면 Enter가 오지 않을 수 있어 처음 한 번 직접 겹침을 본다 (VillageBuilding과 같음).
        private void Start()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;
            var center = (Vector2)transform.position + box.offset;
            foreach (var hit in Physics2D.OverlapBoxAll(center, box.size, 0f))
            {
                var player = TrapCommon.PlayerFrom(hit);
                if (player != null) { SetTouching(player); break; }
            }
        }

        private void Update()
        {
            if (glow != null) glow.transform.localScale = glowScale * (1f + Mathf.Sin(Time.time * 3f) * 0.12f);
            if (touching == null)
            {
                control = null;
                if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false);
                return;
            }
            var health = touching.GetComponent<HealthSystem>();
            float price = cost != null ? cost() : 0f;
            bool affordable = health != null && BloodAltarRule.CanOffer(health.Current, health.Max);
            if (prompt != null)
            {
                prompt.text = $"[W] 피 바치기 (체력 {price:0})";
                prompt.color = affordable ? PromptOn : PromptOff;
                prompt.transform.localPosition = new Vector3(0f, PromptHeight + Mathf.Sin(Time.time * 4f) * 0.06f, 0f);
            }
            if (Time.timeScale <= 0f || control == null || !RoleInput.InteractDown(control)) return;
            if (health == null || health.IsDead) return;
            if (!affordable)
            {
                StageEvents.PostNotice("피의 제단: 바칠 피가 모자라다...");
                return;
            }
            if (onOffer != null && onOffer()) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = TrapCommon.PlayerFrom(other);
            if (player != null) SetTouching(player);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var player = TrapCommon.PlayerFrom(other);
            if (player == null || player != touching) return;
            touching = null;
            control = null;
            if (prompt != null) prompt.gameObject.SetActive(false);
        }

        private void SetTouching(PlayerMovement player)
        {
            touching = player;
            control = player.GetComponent<PlayerControlState>();
            if (prompt != null) prompt.gameObject.SetActive(true);
        }
    }
}
