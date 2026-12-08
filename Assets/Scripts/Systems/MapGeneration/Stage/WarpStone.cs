using System;
using IBlameYou.Player;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 워프석 (2026-12-08 자동 개발 가안, Chunks/WarpStoneRule): 시작 방·마을·회복 샘 방에 서는 보라빛 돌.
    // 앞에 서면 머리 위에 "[W] → 마을"처럼 갈 곳이 뜨고, W(또는 ↑)를 누르면 ChunkStreamer가 그 방 워프석 앞으로 옮긴다.
    // 갈 곳이 없으면(가 본 다른 워프석 없음) 흐린 "[W]"와 안내만. 그림은 정식 그림 전 자리 표시 (단색 도형, 아트 BLOCKED).
    public class WarpStone : MonoBehaviour
    {
        private const float PromptHeight = 2.6f;
        private static readonly Color StoneColor = new Color(0.55f, 0.45f, 0.85f);
        private static readonly Color GlowColor = new Color(0.78f, 0.62f, 1f, 0.8f);
        private static readonly Color PromptOn = new Color(1f, 0.957f, 0.839f);
        private static readonly Color PromptOff = new Color(0.7f, 0.7f, 0.75f);

        private Func<string> destination; // 갈 곳 이름 (없으면 null)
        private Action onWarp;
        private PlayerMovement touching;
        private PlayerControlState control;
        private TextMesh prompt;
        private SpriteRenderer glow;
        private Vector3 glowScale;

        public static WarpStone Create(Transform parent, Vector2 groundCenter, Func<string> destination, Action onWarp)
        {
            var go = new GameObject("WarpStone");
            go.transform.SetParent(parent, false);
            go.transform.position = groundCenter;

            var body = new GameObject("Stone");
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(0.7f, 1.5f, 1f);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SolidSpriteFactory.CreateSquare();
            bodyRenderer.color = StoneColor;
            bodyRenderer.sortingOrder = -3; // 플레이어 뒤

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            glowGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var glowRenderer = glowGo.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SolidSpriteFactory.CreateCircle();
            glowRenderer.color = GlowColor;
            glowRenderer.sortingOrder = -2;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 2f);
            trigger.offset = new Vector2(0f, 1f);

            var stone = go.AddComponent<WarpStone>();
            stone.destination = destination;
            stone.onWarp = onWarp;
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
            string to = destination != null ? destination() : null;
            if (prompt != null)
            {
                prompt.text = to != null ? $"[W] → {to}" : "[W]";
                prompt.color = to != null ? PromptOn : PromptOff;
                prompt.transform.localPosition = new Vector3(0f, PromptHeight + Mathf.Sin(Time.time * 4f) * 0.06f, 0f);
            }
            if (Time.timeScale <= 0f || control == null || !RoleInput.InteractDown(control)) return;
            var health = touching.GetComponent<HealthSystem>();
            if (health != null && health.IsDead) return;
            if (to == null)
            {
                StageEvents.PostNotice("워프석: 다른 워프석(시작 방·마을·회복 샘)을 찾으면 오갈 수 있다");
                return;
            }
            onWarp?.Invoke();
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
