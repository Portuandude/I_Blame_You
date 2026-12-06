using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 땅굴 코볼트 구성의 단일 출처 (2026-12-07 가안). 코볼트보다 흙빛으로 물들인 고블린 그림 + 땅속에서만 보이는 흙더미(단색 원) — 임시 그림 (아트 규칙).
    // 체력·공격은 코볼트와 비슷하고 조금 단단하다 (튀어나온 뒤 멍한 틈에 때리는 적).
    public static class BurrowKoboldSpawner
    {
        private const float StunDuration = 0.3f;
        private static readonly Vector2 BodySize = new Vector2(0.55f, 0.85f);
        private static readonly Color Tint = new Color(0.8f, 0.62f, 0.42f);
        private static readonly Color MoundColor = new Color(0.45f, 0.32f, 0.2f);
        private static readonly Color PebbleColor = new Color(0.62f, 0.5f, 0.36f);

        public static BurrowKoboldController Spawn(Vector3 position, LevelArtConfig artConfig = null) =>
            EnemySpawner.Spawn<BurrowKoboldController>(null, () => Build(artConfig), position, "BurrowKobold");

        private static StatBlock Stats
        {
            get
            {
                var stats = StatTable.Kobold;
                stats.maxHealth = Mathf.RoundToInt(stats.maxHealth * 1.15f);
                stats.experience += 6;
                return stats;
            }
        }

        private static GameObject Build(LevelArtConfig artConfig)
        {
            var go = EnemySpawner.CreateBody("BurrowKobold");
            EnemySpawner.AddBoxBody(go, BodySize);

            var sprite = artConfig != null ? artConfig.goblinDefaultSprite : null;
            var visual = EnemySpawner.AddVisual(go, sprite, artConfig != null ? artConfig.goblinAnimatorController : null, 1f, Vector3.zero, Tint);
            if (sprite == null)
            {
                visual.transform.localScale = new Vector3(BodySize.x, BodySize.y, 1f);
                visual.transform.localPosition = new Vector3(0f, BodySize.y / 2f, 0f);
            }
            else
            {
                visual.GetComponent<SpriteRenderer>().color = Tint;
            }

            // 흙더미: 땅에 반쯤 묻힌 납작한 원 + 작은 자갈 두 개. 땅속일 때만 켠다 (컨트롤러가 켜고 끈다)
            var mound = new GameObject("Mound");
            mound.transform.SetParent(go.transform, false);
            mound.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            AddBlob(mound.transform, Vector3.zero, new Vector3(0.95f, 0.38f, 1f), MoundColor, 1);
            AddBlob(mound.transform, new Vector3(-0.22f, 0.1f, 0f), new Vector3(0.16f, 0.14f, 1f), PebbleColor, 2);
            AddBlob(mound.transform, new Vector3(0.18f, 0.14f, 0f), new Vector3(0.12f, 0.1f, 1f), PebbleColor, 2);

            EnemySpawner.AddStats(go, Stats, StunDuration);
            var kobold = go.AddComponent<BurrowKoboldController>();
            kobold.ConfigureContactDamage(0.3f, 1f);
            kobold.Configure(EnemySpawner.GroundMask(), mound.transform);
            EnemySpawner.AssignEnemyLayer(go);
            return go;
        }

        private static void AddBlob(Transform parent, Vector3 position, Vector3 scale, Color color, int order)
        {
            var blob = new GameObject("Blob");
            blob.transform.SetParent(parent, false);
            blob.transform.localPosition = position;
            blob.transform.localScale = scale;
            var renderer = blob.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateCircle();
            renderer.color = color;
            renderer.sortingOrder = order;
        }
    }
}
