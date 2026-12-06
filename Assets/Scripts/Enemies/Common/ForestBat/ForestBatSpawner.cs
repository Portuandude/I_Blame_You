using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 덤불 박쥐 구성의 단일 출처 (2026-12-07 가안). 중력 없는 몸 + 단색 원 그림(몸·날개 둘·눈 둘) — 임시 그림 (아트 규칙).
    // 체력은 낮고(맞히기 어려운 대신) 내리꽂기만 아프다.
    public static class ForestBatSpawner
    {
        private const float StunDuration = 0.25f;
        private static readonly Vector2 BodySize = new Vector2(0.6f, 0.5f);
        private static readonly Color BodyColor = new Color(0.42f, 0.3f, 0.5f);
        private static readonly Color WingColor = new Color(0.3f, 0.22f, 0.38f);
        private static readonly Color EyeColor = new Color(1f, 0.85f, 0.3f);

        public static ForestBatController Spawn(Vector3 position, LevelArtConfig artConfig = null) =>
            EnemySpawner.Spawn<ForestBatController>(null, Build, position, "ForestBat");

        private static StatBlock Stats
        {
            get
            {
                var stats = StatTable.Goblin;
                stats.maxHealth = 45;
                stats.defense = 2;
                stats.moveSpeed = 3f;
                stats.experience = 26;
                return stats;
            }
        }

        private static GameObject Build()
        {
            var go = EnemySpawner.CreateBody("ForestBat", 0f);
            EnemySpawner.AddBoxBody(go, BodySize);

            var body = Blob(go.transform, "Visual", new Vector3(0f, BodySize.y / 2f, 0f), new Vector3(0.6f, 0.52f, 1f), BodyColor, 2);
            var left = Blob(go.transform, "WingL", new Vector3(-0.42f, BodySize.y / 2f + 0.06f, 0f), new Vector3(0.55f, 0.32f, 1f), WingColor, 1);
            var right = Blob(go.transform, "WingR", new Vector3(0.42f, BodySize.y / 2f + 0.06f, 0f), new Vector3(0.55f, 0.32f, 1f), WingColor, 1);
            Blob(body.transform, "EyeL", new Vector3(0.12f, 0.12f, 0f), new Vector3(0.14f, 0.16f, 1f), EyeColor, 3);
            Blob(body.transform, "EyeR", new Vector3(0.32f, 0.12f, 0f), new Vector3(0.14f, 0.16f, 1f), EyeColor, 3);

            EnemySpawner.AddStats(go, Stats, StunDuration);
            var bat = go.AddComponent<ForestBatController>();
            bat.ConfigureContactDamage(ForestBatRule.SwoopDamageMultiplier, 0.8f);
            bat.Configure(left.transform, right.transform, body);
            EnemySpawner.AssignEnemyLayer(go);
            return go;
        }

        private static SpriteRenderer Blob(Transform parent, string name, Vector3 position, Vector3 scale, Color color, int order)
        {
            var blob = new GameObject(name);
            blob.transform.SetParent(parent, false);
            blob.transform.localPosition = position;
            blob.transform.localScale = scale;
            var renderer = blob.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateCircle();
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
