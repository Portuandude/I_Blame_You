using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 숲 정예 코볼트 주술사 구성의 단일 출처 (2026-12-07 가안). 고블린 그림을 보랏빛으로 물들이고 머리 위에 작은 북(원)을 띄운다 — 임시 그림 (아트 규칙).
    // 정예라 체력이 높지만(대전사보다 조금 낮게) 방어는 약하다. 몸으로 부딪혀서는 다치지 않는다 (가시 씨앗·부하로만).
    public static class KoboldShamanSpawner
    {
        private const float StunDuration = 0.25f;
        private static readonly Vector2 BodySize = new Vector2(0.55f, 0.95f);
        private static readonly Color Tint = new Color(0.72f, 0.55f, 0.95f);
        private static readonly Color DrumColor = new Color(0.85f, 0.65f, 0.35f);

        public static KoboldShamanController Spawn(Vector3 position, LevelArtConfig artConfig = null) =>
            EnemySpawner.Spawn<KoboldShamanController>(null, () => Build(artConfig), position, "KoboldShaman");

        private static StatBlock Stats
        {
            get
            {
                var stats = StatTable.Kobold;
                stats.maxHealth = 210;
                stats.defense = 10;
                stats.moveSpeed = 1.8f;
                stats.physicalDamage = 24;
                stats.experience = 420;
                return stats;
            }
        }

        private static GameObject Build(LevelArtConfig artConfig)
        {
            var go = EnemySpawner.CreateBody("KoboldShaman");
            EnemySpawner.AddBoxBody(go, BodySize);

            var sprite = artConfig != null ? artConfig.goblinDefaultSprite : null;
            var visual = EnemySpawner.AddVisual(go, sprite, artConfig != null ? artConfig.goblinAnimatorController : null, 1.05f, Vector3.zero, Tint);
            if (sprite == null)
            {
                visual.transform.localScale = new Vector3(BodySize.x, BodySize.y, 1f);
                visual.transform.localPosition = new Vector3(0f, BodySize.y / 2f, 0f);
            }
            else
            {
                visual.GetComponent<SpriteRenderer>().color = Tint;
            }

            // 머리 위 작은 북 (주술사 표시)
            var drum = new GameObject("Drum");
            drum.transform.SetParent(go.transform, false);
            drum.transform.localPosition = new Vector3(0.05f, BodySize.y + 0.3f, 0f);
            drum.transform.localScale = new Vector3(0.38f, 0.26f, 1f);
            var drumRenderer = drum.AddComponent<SpriteRenderer>();
            drumRenderer.sprite = SolidSpriteFactory.CreateCircle();
            drumRenderer.color = DrumColor;
            drumRenderer.sortingOrder = 2;

            EnemySpawner.AddStats(go, Stats, StunDuration);
            var shaman = go.AddComponent<KoboldShamanController>();
            shaman.ConfigureContactDamage(0f, 1f);
            shaman.Configure(EnemySpawner.GroundMask());
            EnemySpawner.AssignEnemyLayer(go);
            return go;
        }
    }
}
