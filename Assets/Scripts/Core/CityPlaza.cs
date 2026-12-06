using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 걸어 다니는 도시 광장 (Docs/CityDesign.md 6-1, 2026-11-24 사람 결정 D1·A2: 숲 다음 큰 줄기, 출시 전에 넣어 테스트).
    // CityMenu가 열릴 때 만들어 판과 같은 조작(A 이동·점프, B 평타)으로 걷는다. 자리·범위는 순수 규칙 CityPlazaRule, 몸통은 HubRoom.
    // 건물 앞에서 W(↑) 톡 → SpotChosen (CityPlazaSpot 번호: 수정 탑·아카데미 창, 성문 = 출발).
    // 그림은 모두 자리 표시: 아카데미 = 마을 상점 그림에 푸른 색조, 수정 탑 = 단색 마름모 수정, 성문 = 출구 빛 문.
    // 정식 그림은 pixelfx 시안을 사람이 확인한 뒤 바꾼다 (Docs/AutoDev/BACKLOG.md 아트 규칙).
    public class CityPlaza : HubRoom
    {
        private Transform crystalHolder;
        private SpriteRenderer crystalGlow;

        private static readonly Color CrystalColor = new Color(0.72f, 0.62f, 1f);
        private static readonly Color AcademyTint = new Color(0.78f, 0.86f, 1f);
        private const float CrystalHeight = 5.2f;

        // 어떻게 왔는지 (아루·벨 한마디가 판을 마치고 왔을 때만 말한다 — Core/Banter)
        public CityArrival Arrival { get; private set; }

        // 광장을 만들고 플레이어·카메라를 준비한다. 무엇이 빠져 만들 수 없으면 null (CityMenu는 예전 메뉴 창만 쓴다).
        public static CityPlaza Create(CityArrival arrival, int towerLevels)
        {
            return CreateSafely<CityPlaza>("CityPlaza", plaza => plaza.Build(arrival, towerLevels));
        }

        private void Build(CityArrival arrival, int towerLevels)
        {
            Arrival = arrival;
            BuildRoom(new Vector2(CityPlazaRule.OriginX, CityPlazaRule.OriginY), CityPlazaRule.Cols, CityPlazaRule.WallWidth, CityPlazaRule.FloorTop,
                CityPlazaRule.ViewHeight, CityPlazaRule.SpotXs(), CityPlazaRule.InteractHalfWidth, CityPlazaRule.StartX(arrival));
            float ground = origin.y + CityPlazaRule.FloorTop;
            BuildDecor(ground);
            BuildAcademy(ground);
            BuildTower(ground, towerLevels);
            BuildMonument(ground);
            BuildGate(ground);
        }

        private void BuildDecor(float ground)
        {
            // 판 마을과 같은 가로등·꽃 (Resources/Village). 건물 문 앞은 비운다
            float[] lamps = { 6f, 15f, 20f, 28f, 31.5f, 40f }; // 업적 비석(35.5칸) 앞은 비운다
            foreach (float x in lamps) Place(VillageSprite("Lamp"), x, ground, -4, Color.white);
            float[] flowers = { 4f, 13f, 17.5f, 30f, 38.5f };
            for (int i = 0; i < flowers.Length; i++) Place(VillageSprite("Flowers" + (i % 3)), flowers[i], ground, -1, Color.white);
        }

        private void BuildAcademy(float ground)
        {
            float x = CityPlazaRule.SpotX(CityPlazaSpot.Academy);
            Place(VillageSprite("Shop"), x, ground, -3, AcademyTint);
            Label(CityPlazaRule.Name(CityPlazaSpot.Academy), origin.x + x, ground + 4.4f, 0.042f, new Color(0.75f, 0.88f, 1f));
            AddPrompt((int)CityPlazaSpot.Academy, CityPlazaRule.Prompt(CityPlazaSpot.Academy), ground + 3.7f);
        }

        // 수정 탑: 돌 받침 위에 떠 있는 금 간 수정 (CityMenu 수정 탑 창의 그림과 같은 모양). 탑 단계가 오를수록 밝다.
        private void BuildTower(float ground, int towerLevels)
        {
            float x = origin.x + CityPlazaRule.SpotX(CityPlazaSpot.Tower);
            var pedestal = TrapCommon.AddSprite(transform, "TowerPedestal", null, Vector2.zero, new Vector2(3f, 1.2f), new Color(0.42f, 0.38f, 0.5f), -3);
            pedestal.transform.position = new Vector3(x, ground + 0.6f, 0f);
            var pillar = TrapCommon.AddSprite(transform, "TowerPillar", null, Vector2.zero, new Vector2(1.6f, 2.4f), new Color(0.5f, 0.46f, 0.6f), -4);
            pillar.transform.position = new Vector3(x, ground + 2.4f, 0f);

            crystalHolder = new GameObject("TowerCrystal").transform;
            crystalHolder.SetParent(transform, false);
            crystalHolder.position = new Vector3(x, ground + CrystalHeight, 0f);
            float brightness = Mathf.Lerp(0.45f, 1f, towerLevels / (float)CrystalTowerRule.TotalLevels);
            crystalGlow = TrapCommon.AddSprite(crystalHolder, "Glow", null, Vector2.zero, new Vector2(3.4f, 4.2f), new Color(0.75f, 0.6f, 1f, 0.18f * brightness), -6);
            var crystal = TrapCommon.AddSprite(crystalHolder, "Crystal", null, Vector2.zero, new Vector2(1.6f, 1.6f), Color.white, -2);
            crystal.color = new Color(CrystalColor.r * brightness, CrystalColor.g * brightness, CrystalColor.b * brightness, 1f);
            crystal.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            crystalHolder.localScale = new Vector3(0.75f, 1.25f, 1f); // 세로로 긴 마름모

            // 남은 금 (CityTalkRule.Cracks): 자리는 늘 같게
            int cracks = CityTalkRule.Cracks(towerLevels);
            var random = new System.Random(77);
            for (int i = 0; i < CrystalTowerRule.TotalLevels; i++)
            {
                float cx = ((float)random.NextDouble() - 0.5f) * 1.1f;
                float cy = ((float)random.NextDouble() - 0.5f) * 1.1f;
                float angle = (float)random.NextDouble() * 180f;
                if (i >= cracks) continue;
                var crack = TrapCommon.AddSprite(crystalHolder, "Crack", null, new Vector2(cx, cy), new Vector2(0.4f, 0.05f), new Color(0.25f, 0.15f, 0.4f, 0.85f), -1);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            Label(CityPlazaRule.Name(CityPlazaSpot.Tower), x, ground + 7.6f, 0.042f, new Color(0.94f, 0.72f, 1f));
            AddPrompt((int)CityPlazaSpot.Tower, CityPlazaRule.Prompt(CityPlazaSpot.Tower), ground + 3.9f);
        }

        // 업적 비석 (2026-12-06, 자리 표시 그림): 회색 돌판 위에 달성한 업적 수만큼 금별 (최대 한 줄 8개 × 3줄), 돌판 아래쪽에 "업적 N/M".
        private void BuildMonument(float ground)
        {
            float x = origin.x + CityPlazaRule.SpotX(CityPlazaSpot.Monument);
            var stone = TrapCommon.AddSprite(transform, "MonumentStone", null, Vector2.zero, new Vector2(2.2f, 3f), new Color(0.46f, 0.44f, 0.52f), -3);
            stone.transform.position = new Vector3(x, ground + 1.5f, 0f);
            var cap = TrapCommon.AddSprite(transform, "MonumentCap", null, Vector2.zero, new Vector2(2.6f, 0.4f), new Color(0.38f, 0.36f, 0.44f), -2);
            cap.transform.position = new Vector3(x, ground + 3.1f, 0f);
            bool dev = GameSession.DevMode;
            int unlocked = Achievements.UnlockedCount(dev);
            int stars = Mathf.Min(unlocked, 24);
            for (int i = 0; i < stars; i++)
            {
                int row = i / 8, col = i % 8;
                var star = TrapCommon.AddSprite(transform, "MonumentStar", null, Vector2.zero, new Vector2(0.16f, 0.16f), new Color(1f, 0.82f, 0.3f), -1);
                star.transform.position = new Vector3(x - 0.77f + col * 0.22f, ground + 2.6f - row * 0.3f, 0f);
                star.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Label(CityPlazaRule.Name(CityPlazaSpot.Monument), x, ground + 4.4f, 0.04f, new Color(1f, 0.86f, 0.45f));
            Label($"업적 {AchievementRule.Summary(unlocked)}", x, ground + 1.1f, 0.03f, new Color(1f, 0.95f, 0.8f));
            AddPrompt((int)CityPlazaSpot.Monument, CityPlazaRule.Prompt(CityPlazaSpot.Monument), ground + 3.8f);
        }

        private void BuildGate(float ground)
        {
            float x = origin.x + CityPlazaRule.SpotX(CityPlazaSpot.Gate);
            var portal = EffectLibrary.CreateVisual(transform, "GatePortal", TrapCommon.Frames("Exit"), 10f, true, new Color(1f, 0.9f, 0.4f), 1.4f, 1);
            portal.transform.position = new Vector3(x, ground + 1.5f, 0f);
            Label("성문 밖 → 스테이지", x, ground + 4.4f, 0.036f, new Color(1f, 0.85f, 0.45f));
            AddPrompt((int)CityPlazaSpot.Gate, CityPlazaRule.Prompt(CityPlazaSpot.Gate), ground + 3.6f);
        }

        // 수정이 천천히 떠오르내리고 빛이 숨 쉰다
        protected override void Animate(float time)
        {
            if (crystalHolder != null)
                crystalHolder.localPosition = new Vector3(crystalHolder.localPosition.x, CityPlazaRule.FloorTop + CrystalHeight + Mathf.Sin(time * 1.6f) * 0.12f, 0f);
            if (crystalGlow != null) crystalGlow.transform.localScale = new Vector3(3.4f, 4.2f, 1f) * (0.94f + 0.06f * Mathf.Sin(time * 2.5f));
        }
    }
}
