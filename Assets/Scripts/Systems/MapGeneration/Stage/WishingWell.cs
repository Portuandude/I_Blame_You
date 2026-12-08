using System;
using IBlameYou.Player;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 소원 우물 (2026-12-09 자동 개발 가안, Chunks/WishingWellRule): 세로 전투 방 바닥의 작은 돌 우물.
    // 앞에 서면 "[W] 소원 빌기 (골드 N)"이 뜨고, W(또는 ↑)를 누르면 ChunkStreamer가 골드를 받고 소원을 이룬다 (onUse가 true면 물빛이 꺼진다).
    // 쓸 수 없을 때(싸우는 중·골드 모자람) 흐린 글자와 안내. 그림은 정식 그림 전 자리 표시 (단색 도형, 아트 BLOCKED). 구조는 ChallengeTablet과 같다.
    public class WishingWell : MonoBehaviour
    {
        private const float PromptHeight = 2.0f;
        private static readonly Color StoneColor = new Color(0.45f, 0.45f, 0.5f);
        private static readonly Color GlowColor = new Color(0.35f, 0.75f, 1f, 0.85f);
        private static readonly Color SpentGlow = new Color(0.35f, 0.35f, 0.4f, 0.6f);
        private static readonly Color PromptOn = new Color(1f, 0.957f, 0.839f);
        private static readonly Color PromptOff = new Color(0.7f, 0.7f, 0.75f);

        private Func<bool> usable;      // 지금 쓸 수 있는지 (싸우는 중 아님 + 골드 넉넉)
        private Func<bool> onUse;       // 소원을 빌었으면 true
        private Func<string> blockedNotice; // 쓸 수 없을 때 알림
        private int cost;
        private bool spent;
        private PlayerMovement touching;
        private PlayerControlState control;
        private TextMesh prompt;
        private SpriteRenderer glow;
        private Vector3 glowScale;

        public static WishingWell Create(Transform parent, Vector2 groundCenter, int cost, bool alreadySpent, Func<bool> usable, Func<string> blockedNotice, Func<bool> onUse)
        {
            var go = new GameObject("WishingWell");
            go.transform.SetParent(parent, false);
            go.transform.position = groundCenter;

            var body = new GameObject("Stone");
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(1.6f, 0.7f, 1f);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SolidSpriteFactory.CreateSquare();
            bodyRenderer.color = StoneColor;
            bodyRenderer.sortingOrder = -3; // 플레이어 뒤

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            glowGo.transform.localScale = new Vector3(1.2f, 0.22f, 1f); // 물 위 빛
            var glowRenderer = glowGo.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SolidSpriteFactory.CreateCircle();
            glowRenderer.color = GlowColor;
            glowRenderer.sortingOrder = -2;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 2f);
            trigger.offset = new Vector2(0f, 1f);

            var stone = go.AddComponent<WishingWell>();
            stone.usable = usable;
            stone.onUse = onUse;
            stone.blockedNotice = blockedNotice;
            stone.cost = cost;
            stone.glow = glowRenderer;
            stone.glowScale = glowGo.transform.localScale;
            stone.prompt = CreatePrompt(go.transform);
            stone.prompt.gameObject.SetActive(false);
            if (alreadySpent) stone.Spend();
            return stone;
        }

        // 소원을 빈 우물: 물빛이 꺼지고 더 반응하지 않는다
        public void Spend()
        {
            spent = true;
            if (glow != null) glow.color = SpentGlow;
            if (prompt != null) prompt.gameObject.SetActive(false);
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
            if (glow != null && !spent) glow.transform.localScale = new Vector3(glowScale.x * (1f + Mathf.Sin(Time.time * 2f) * 0.06f), glowScale.y, 1f);
            if (touching == null)
            {
                control = null;
                if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false);
                return;
            }
            if (spent)
            {
                if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false);
                return;
            }
            bool can = usable == null || usable();
            if (prompt != null)
            {
                if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
                prompt.text = $"[W] 소원 빌기 (골드 {cost})";
                prompt.color = can ? PromptOn : PromptOff;
                prompt.transform.localPosition = new Vector3(0f, PromptHeight + Mathf.Sin(Time.time * 4f) * 0.06f, 0f);
            }
            if (Time.timeScale <= 0f || control == null || !RoleInput.InteractDown(control)) return;
            var health = touching.GetComponent<HealthSystem>();
            if (health == null || health.IsDead) return;
            if (!can)
            {
                StageEvents.PostNotice(blockedNotice != null ? blockedNotice() : "지금은 소원을 빌 수 없다");
                return;
            }
            if (onUse != null && onUse()) Spend();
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
