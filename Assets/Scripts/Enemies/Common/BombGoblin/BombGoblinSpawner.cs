using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 폭탄 고블린 구성의 단일 출처 (2026-12-06 가안). 고블린 그림을 붉게 물들이고 등에 검은 폭탄(원 + 심지 점)을 단다 — 임시 그림 (아트 규칙).
    // 체력은 고블린보다 낮고(쉽게 쓰러지지만 불이 붙은 채면 터진다) 조금 빠르다. 접촉 피해는 없다 (폭발로만 다친다).
    public static class BombGoblinSpawner
    {
        private const float StunDuration = 0.3f;
        private static readonly Vector2 BodySize = new Vector2(0.5f, 0.85f);
        private static readonly Color Tint = new Color(1f, 0.72f, 0.62f);
        private static readonly Color BombColor = new Color(0.18f, 0.16f, 0.2f);
        private static readonly Color WickColor = new Color(1f, 0.6f, 0.2f);

        public static BombGoblinController Spawn(Vector3 position, LevelArtConfig artConfig = null)
        {
            return EnemySpawner.Spawn<BombGoblinController>(null, () => Build(artConfig), position, "BombGoblin");
        }

        private static StatBlock Stats
        {
            get
            {
                var stats = StatTable.Goblin;
                stats.maxHealth = 55;
                stats.defense = 4;
                stats.moveSpeed = 2.3f;
                stats.experience = 30;
                return stats;
            }
        }

        private static GameObject Build(LevelArtConfig artConfig)
        {
            var go = EnemySpawner.CreateBody("BombGoblin");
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

            // 등에 멘 폭탄: 몸 뒤쪽 어깨 높이 (몸이 돌면 같이 뒤집힌다)
            var bomb = new GameObject("Bomb");
            bomb.transform.SetParent(go.transform, false);
            bomb.transform.localPosition = new Vector3(-0.26f, 0.62f, 0f);
            bomb.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            var bombRenderer = bomb.AddComponent<SpriteRenderer>();
            bombRenderer.sprite = SolidSpriteFactory.CreateCircle();
            bombRenderer.color = BombColor;
            bombRenderer.sortingOrder = 0; // 몸(1) 뒤
            var wick = new GameObject("Wick");
            wick.transform.SetParent(bomb.transform, false);
            wick.transform.localPosition = new Vector3(0.25f, 0.55f, 0f);
            wick.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
            var wickRenderer = wick.AddComponent<SpriteRenderer>();
            wickRenderer.sprite = SolidSpriteFactory.CreateCircle();
            wickRenderer.color = WickColor;
            wickRenderer.sortingOrder = 0;

            EnemySpawner.AddStats(go, Stats, StunDuration);
            var goblin = go.AddComponent<BombGoblinController>();
            goblin.ConfigureContactDamage(0f, 1f);
            goblin.Configure(EnemySpawner.GroundMask());
            EnemySpawner.AssignEnemyLayer(go);
            return go;
        }
    }
}
