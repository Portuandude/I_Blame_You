using System;
using IBlameYou.Player;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 도전 석판 (2026-12-08 자동 개발 가안, Chunks/ChallengeTabletRule): 좌우 일반 전투 방 가운데에 서는 회색 석판.
    // 앞에 서면 "[W] 도전 석판"이 뜨고, W(또는 ↑)를 누르면 ChunkStreamer가 A·B 선택지를 연다 (onUse가 true면 석판은 어두워져 더 쓰지 않는다).
    // 쓸 수 없을 때(이미 싸움) 흐린 글자. 그림은 정식 그림 전 자리 표시 (단색 도형, 아트 BLOCKED). 구조는 WarpStone·BloodAltar와 같다.
    public class ChallengeTablet : MonoBehaviour
    {
        private const float PromptHeight = 2.0f;
        private static readonly Color StoneColor = new Color(0.5f, 0.5f, 0.55f);
        private static readonly Color GlowColor = new Color(1f, 0.6f, 0.25f, 0.8f);
        private static readonly Color SpentGlow = new Color(0.35f, 0.35f, 0.4f, 0.6f);
        private static readonly Color PromptOn = new Color(1f, 0.957f, 0.839f);
        private static readonly Color PromptOff = new Color(0.7f, 0.7f, 0.75f);

        private Func<bool> usable;      // 지금 쓸 수 있는지 (싸우기 전)
        private Func<bool> onUse;       // 선택지를 열었으면 true
        private bool spent;
        private bool canCached;
        private float canCheckedAt = -1f;
        private const float UsableCheckInterval = 0.2f; // usable()이 방 전투 구역을 다 찾으므로 매 프레임 말고 가끔 (버그 점검 LOW)
        private PlayerMovement touching;
        private PlayerControlState control;
        private TextMesh prompt;
        private SpriteRenderer glow;
        private Vector3 glowScale;

        public static ChallengeTablet Create(Transform parent, Vector2 groundCenter, bool alreadySpent, Func<bool> usable, Func<bool> onUse)
        {
            var go = new GameObject("ChallengeTablet");
            go.transform.SetParent(parent, false);
            go.transform.position = groundCenter;

            var body = new GameObject("Stone");
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            body.transform.localScale = new Vector3(1.0f, 1.4f, 1f);
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = SolidSpriteFactory.CreateSquare();
            bodyRenderer.color = StoneColor;
            bodyRenderer.sortingOrder = -3; // 플레이어 뒤

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            glowGo.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            var glowRenderer = glowGo.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SolidSpriteFactory.CreateCircle();
            glowRenderer.color = GlowColor;
            glowRenderer.sortingOrder = -2;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 2f);
            trigger.offset = new Vector2(0f, 1f);

            var stone = go.AddComponent<ChallengeTablet>();
            stone.usable = usable;
            stone.onUse = onUse;
            stone.glow = glowRenderer;
            stone.glowScale = glowGo.transform.localScale;
            stone.prompt = CreatePrompt(go.transform);
            stone.prompt.gameObject.SetActive(false);
            if (alreadySpent) stone.Spend();
            return stone;
        }

        // 다 쓴 석판: 빛이 꺼지고 더 반응하지 않는다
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
            if (glow != null && !spent) glow.transform.localScale = glowScale * (1f + Mathf.Sin(Time.time * 3f) * 0.12f);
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
            if (canCheckedAt < 0f || Time.unscaledTime - canCheckedAt >= UsableCheckInterval)
            {
                canCached = usable == null || usable();
                canCheckedAt = Time.unscaledTime;
            }
            bool can = canCached;
            if (prompt != null)
            {
                if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
                prompt.text = "[W] 도전 석판";
                prompt.color = can ? PromptOn : PromptOff;
                prompt.transform.localPosition = new Vector3(0f, PromptHeight + Mathf.Sin(Time.time * 4f) * 0.06f, 0f);
            }
            if (Time.timeScale <= 0f || control == null || !RoleInput.InteractDown(control)) return;
            can = usable == null || usable(); // 누른 순간은 바로 다시 본다
            canCached = can;
            var health = touching.GetComponent<HealthSystem>();
            if (health == null || health.IsDead) return;
            if (!can)
            {
                StageEvents.PostNotice("도전 석판: 싸움이 이미 시작됐거나 끝났다");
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
