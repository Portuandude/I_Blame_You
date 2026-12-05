using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 걸어 다니는 쉼터 (2026-11-24 사람 결정 C2, Chunks/RestAreaRule): RestMenu가 열릴 때 만들어 걷는다. 몸통은 HubRoom.
    // 왼쪽 샘(W = 한 모금) · 가운데 떠돌이 상인(W = 쉼터 창) · 오른쪽 다음 스테이지 문(W = 출발).
    // 쉼터는 판을 치운 상태(저장 데이터만)라 이 몸은 걷기용이다: 체력 바만 저장의 체력으로 맞춰 샘 효과가 눈에 보이게 한다.
    // 그림은 모두 자리 표시 (마을 분수·상인·가로등, 출구 빛 문). 정식 쉼터 그림은 pixelfx 시안을 사람이 확인한 뒤.
    public class RestArea : HubRoom
    {
        private SpriteRenderer merchant;
        private Sprite[] merchantFrames;

        public static RestArea Create(int nextStage, float health, float maxHealth)
        {
            return CreateSafely<RestArea>("RestArea", area => area.Build(nextStage, health, maxHealth));
        }

        private void Build(int nextStage, float health, float maxHealth)
        {
            BuildRoom(new Vector2(RestAreaRule.OriginX, RestAreaRule.OriginY), RestAreaRule.Cols, RestAreaRule.WallWidth, RestAreaRule.FloorTop,
                RestAreaRule.ViewHeight, RestAreaRule.SpotXs(), RestAreaRule.InteractHalfWidth, RestAreaRule.StartX);
            float ground = origin.y + RestAreaRule.FloorTop;
            ShowHealth(health, maxHealth);

            float[] lamps = { 5f, 14f, 24f, 29f };
            foreach (float x in lamps) Place(VillageSprite("Lamp"), x, ground, -4, Color.white);
            float[] flowers = { 3.5f, 12f, 22f, 26.5f };
            for (int i = 0; i < flowers.Length; i++) Place(VillageSprite("Flowers" + (i % 3)), flowers[i], ground, -1, Color.white);

            float spring = RestAreaRule.SpotX(RestAreaSpot.Spring);
            Place(VillageSprite("Fountain"), spring, ground, -2, new Color(0.8f, 0.95f, 1f));
            Label("회복 샘", origin.x + spring, ground + 3.4f, 0.04f, new Color(0.62f, 0.9f, 1f));
            AddPrompt((int)RestAreaSpot.Spring, RestAreaRule.Prompt(RestAreaSpot.Spring), ground + 2.7f);

            float shop = RestAreaRule.SpotX(RestAreaSpot.Merchant);
            merchantFrames = new[] { VillageSprite("NpcMerchant_0"), VillageSprite("NpcMerchant_1"), VillageSprite("NpcMerchant_2"), VillageSprite("NpcMerchant_3") };
            merchant = Place(merchantFrames[0], shop, ground, -1, Color.white);
            Label("떠돌이 상인", origin.x + shop, ground + 2.8f, 0.04f, new Color(1f, 0.85f, 0.45f));
            AddPrompt((int)RestAreaSpot.Merchant, RestAreaRule.Prompt(RestAreaSpot.Merchant), ground + 2.1f);

            float door = origin.x + RestAreaRule.SpotX(RestAreaSpot.Door);
            var portal = EffectLibrary.CreateVisual(transform, "NextStageDoor", TrapCommon.Frames("Exit"), 10f, true, new Color(1f, 0.9f, 0.4f), 1.4f, 1);
            portal.transform.position = new Vector3(door, ground + 1.5f, 0f);
            Label($"스테이지 {nextStage} →", door, ground + 4.4f, 0.04f, new Color(1f, 0.85f, 0.45f));
            AddPrompt((int)RestAreaSpot.Door, RestAreaRule.Prompt(RestAreaSpot.Door), ground + 3.6f);
        }

        // 저장의 체력을 몸의 체력 바에 (샘을 마시면 RestMenu가 다시 부른다)
        public void ShowHealth(float health, float maxHealth)
        {
            if (player == null) return;
            var body = player.GetComponent<HealthSystem>();
            float max = Mathf.Max(1f, maxHealth, health);
            if (body != null) body.SetValues(Mathf.Clamp(health, 1f, max), max);
        }

        // 상인이 꼼지락 (마을 NPC 그림 4장, 0.25초마다)
        protected override void Animate(float time)
        {
            if (merchant == null || merchantFrames == null) return;
            var frame = merchantFrames[(int)(time * 4f) % merchantFrames.Length];
            if (frame != null && merchant.sprite != frame) merchant.sprite = frame;
        }
    }
}
