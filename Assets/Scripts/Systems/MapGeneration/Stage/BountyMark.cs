using System;
using IBlameYou.Core;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 현상금 표적 (2026-12-09 자동 개발 가안, 규칙·수치 Chunks/BountyRule). ArenaZone이 고른 적에게 붙인다.
    // 머리 위에 금빛 왕관과 남은 시간 막대. BountyRule.TimeLimit 안에 쓰러뜨리면 그 자리에서 골드가 튀어 플레이어에게 온다.
    // 시간이 다 되면 왕관이 흩어지고 그냥 적이 된다. 그림은 임시 (아트 규칙: 새 그림은 pixelfx 시안 → 사람 확인 뒤).
    public class BountyMark : MonoBehaviour
    {
        private static readonly Color CrownColor = new Color(1f, 0.82f, 0.2f);
        private static readonly Color BarBack = new Color(0f, 0f, 0f, 0.45f);
        private const float CrownWidth = 0.55f;
        private const float BarWidth = 0.8f;
        private const float BarHeight = 0.08f;
        private const float HeadGap = 0.35f;
        private const float BlinkUnder = 0.3f; // 남은 시간 비율이 이 아래면 깜빡인다

        // 제때 쓰러뜨려 골드를 받았다 (업적·한마디)
        public static event Action Claimed;

        private HealthSystem health;
        private Collider2D body;
        private Func<Transform> player;
        private int gold;
        private float startedAt;
        private bool done;
        private Transform holder;
        private SpriteRenderer[] crown;
        private Transform barFill;

        public bool Done => done;

        public static BountyMark Attach(HealthSystem enemy, Func<Transform> player, int gold)
        {
            if (enemy == null || enemy.IsDead || enemy.GetComponent<BountyMark>() != null) return null;
            var mark = enemy.gameObject.AddComponent<BountyMark>();
            mark.health = enemy;
            mark.body = enemy.GetComponent<Collider2D>();
            mark.player = player;
            mark.gold = gold;
            mark.startedAt = Time.time;
            enemy.HealthChanged += mark.OnHealthChanged;
            mark.Build();
            DamageNumbers.ShowText(mark.HeadTop() + Vector3.up * 0.5f, "현상금!", CrownColor, 0.8f);
            return mark;
        }

        private void Build()
        {
            holder = new GameObject("BountyMark").transform;
            holder.SetParent(transform, false);
            var square = SolidSpriteFactory.CreateSquare();
            // 왕관: 띠 하나 + 뾰족한 마름모 셋
            crown = new SpriteRenderer[4];
            crown[0] = Part(square, new Vector3(0f, 0f, 0f), new Vector3(CrownWidth, 0.14f, 1f), 0f, CrownColor);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * CrownWidth * 0.38f;
                float size = i == 1 ? 0.2f : 0.16f;
                crown[i + 1] = Part(square, new Vector3(x, 0.1f, 0f), new Vector3(size, size, 1f), 45f, CrownColor);
            }
            Part(square, new Vector3(0f, -0.2f, 0f), new Vector3(BarWidth, BarHeight, 1f), 0f, BarBack);
            var fill = new GameObject("Fill").transform;
            fill.SetParent(holder, false);
            fill.localPosition = new Vector3(-BarWidth / 2f, -0.2f, 0f);
            var fillSprite = fill.gameObject.AddComponent<SpriteRenderer>();
            fillSprite.sprite = SolidSpriteFactory.CreateLeftPivotSquare();
            fillSprite.color = CrownColor;
            fillSprite.sortingOrder = 21;
            fill.localScale = new Vector3(BarWidth, BarHeight, 1f);
            barFill = fill;
            Place();
        }

        private SpriteRenderer Part(Sprite sprite, Vector3 at, Vector3 scale, float angle, Color color)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 20;
            return sr;
        }

        private Vector3 HeadTop()
        {
            if (body != null && body.bounds.size.y > 0.01f) return new Vector3(body.bounds.center.x, body.bounds.max.y, 0f);
            return transform.position + Vector3.up * 1.4f;
        }

        // 적이 좌우로 뒤집혀도(scale.x 음수) 왕관은 똑바로: 월드 자리·크기를 매번 맞춘다
        private void Place()
        {
            if (holder == null) return;
            holder.position = HeadTop() + Vector3.up * (HeadGap + 0.06f * Mathf.Sin(Time.time * 4f));
            var parentScale = transform.lossyScale;
            holder.localScale = new Vector3(1f / NonZero(parentScale.x), 1f / NonZero(parentScale.y), 1f);
            holder.rotation = Quaternion.identity;
        }

        private static float NonZero(float v) => Mathf.Abs(v) < 0.0001f ? 1f : v;

        private void LateUpdate()
        {
            if (done) return;
            float elapsed = Time.time - startedAt;
            if (!BountyRule.Earns(elapsed))
            {
                Expire();
                return;
            }
            Place();
            float left = BountyRule.Remaining01(elapsed);
            if (barFill != null) barFill.localScale = new Vector3(BarWidth * left, BarHeight, 1f);
            bool visible = left > BlinkUnder || Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
            foreach (var part in crown) if (part != null) part.enabled = visible;
        }

        private void OnHealthChanged(float current, float max)
        {
            if (done || current > 0f) return;
            done = true;
            Unhook();
            var at = HeadTop();
            if (holder != null) Destroy(holder.gameObject);
            if (!BountyRule.Earns(Time.time - startedAt)) return;
            var target = player != null ? player() : null;
            var targetHealth = target != null ? target.GetComponent<HealthSystem>() : null;
            if (targetHealth == null || targetHealth.IsDead) return; // 쓰러진 뒤 날아간 마법으로 쓰러뜨렸으면 현상금 없음 (버그 점검 2026-12-09)
            int paid = RunGold.OnCoinPile(target, at, gold);
            if (paid <= 0) return;
            StageEvents.PostNotice($"현상금 표적 처치! 골드 +{paid}");
            GameAudio.PlaySfx("CoinPile", 0.5f);
            Claimed?.Invoke();
        }

        private void Expire()
        {
            done = true;
            Unhook();
            if (holder != null)
            {
                VfxPlayer.Dust(holder.position, 0.6f);
                Destroy(holder.gameObject);
            }
            DamageNumbers.ShowText(HeadTop() + Vector3.up * 0.4f, "놓쳤다…", new Color(0.8f, 0.8f, 0.8f), 0.7f);
        }

        private void Unhook()
        {
            if (health != null) health.HealthChanged -= OnHealthChanged;
        }

        private void OnDestroy() => Unhook();
    }
}
