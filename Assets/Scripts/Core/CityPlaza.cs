using System;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 걸어 다니는 도시 광장 (Docs/CityDesign.md 2절, 2026-11-24 사람 결정 D1·A2: 숲 다음 큰 줄기, 출시 전에 넣어 테스트).
    // CityMenu가 열릴 때 만들어 판과 같은 조작(A 이동·점프, B 평타)으로 걷는다. 자리·범위는 순수 규칙 CityPlazaRule.
    // 건물 앞에서 W(↑) 톡 → SpotChosen (수정 탑·아카데미 창, 성문 = 출발). 창이 열린 동안은 CityMenu가 Lock(true)로 몸을 묶는다.
    // 그림은 모두 자리 표시: 아카데미 = 마을 상점 그림에 푸른 색조, 수정 탑 = 단색 마름모 수정, 성문 = 출구 빛 문.
    // 정식 그림은 pixelfx 시안을 사람이 확인한 뒤 바꾼다 (Docs/AutoDev/BACKLOG.md 아트 규칙).
    public class CityPlaza : MonoBehaviour
    {
        public event Action<CityPlazaSpot> SpotChosen;

        private Vector2 origin;
        private PlayerMovement player;
        private PlayerControlState control;
        private readonly GameObject[] prompts = new GameObject[CityPlazaRule.SpotCount];
        private SpriteRenderer crystal;
        private SpriteRenderer crystalGlow;
        private bool locked;
        private bool tornDown;

        private static readonly Color CrystalColor = new Color(0.72f, 0.62f, 1f);
        private static readonly Color AcademyTint = new Color(0.78f, 0.86f, 1f);
        private static readonly Color Cream = new Color(1f, 0.957f, 0.839f);

        public GameObject Player => player != null ? player.gameObject : null;

        // 광장을 만들고 플레이어·카메라를 준비한다. 무엇이 빠져 만들 수 없으면 null (CityMenu는 예전 메뉴 창만 쓴다).
        public static CityPlaza Create(CityArrival arrival, int towerLevels)
        {
            var go = new GameObject("CityPlaza");
            var plaza = go.AddComponent<CityPlaza>();
            try
            {
                plaza.Build(arrival, towerLevels);
                return plaza;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CityPlaza] 광장을 만들지 못해 메뉴 창으로 엽니다: {e.Message}");
                plaza.Teardown();
                return null;
            }
        }

        private void Build(CityArrival arrival, int towerLevels)
        {
            origin = new Vector2(CityPlazaRule.OriginX, CityPlazaRule.OriginY);
            transform.position = origin;
            var artConfig = Resources.Load<LevelArtConfig>("LevelArtConfig");

            // 바닥 + 양쪽 벽: 스테이지와 같은 청크 생성기로 (지형 그림·콜라이더·Ground 층이 판과 같다)
            var chunk = new ChunkData(CityPlazaRule.Cols) { Kind = ChunkKind.Start, Stage = 1 };
            for (int x = 0; x < CityPlazaRule.Cols; x++)
            {
                bool wall = x < CityPlazaRule.WallWidth || x >= CityPlazaRule.Cols - CityPlazaRule.WallWidth;
                chunk.FillColumn(x, wall ? ChunkData.Height : CityPlazaRule.FloorTop);
            }
            chunk.EntryHeight = CityPlazaRule.FloorTop;
            chunk.ExitHeight = CityPlazaRule.FloorTop;
            ChunkBuilder.Build(chunk, transform, artConfig != null ? artConfig.groundTile : null, origin);

            float ground = origin.y + CityPlazaRule.FloorTop;
            BuildDecor(ground);
            BuildAcademy(ground);
            BuildTower(ground, towerLevels);
            BuildGate(ground);

            var start = new Vector3(origin.x + CityPlazaRule.StartX(arrival), ground + ChunkStreamer.SpawnLift, 0f);
            player = PlayerSpawner.Spawn(start, artConfig);
            control = player.GetComponent<PlayerControlState>();

            SetupCamera();
        }

        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cameraObject.AddComponent<Camera>();
                if (FindAnyObjectByType<AudioListener>() == null) cameraObject.AddComponent<AudioListener>();
                cam.orthographicSize = 6f;
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.165f, 0.13f, 0.31f);
            var bounds = new Rect(origin.x, origin.y, CityPlazaRule.Cols, CityPlazaRule.ViewHeight);
            StageEvents.Depth = 0f; // 지난 판 깊이로 배경이 어둡게 남지 않게 (배경 색조는 깊이를 본다)
            var background = ParallaxBackground.Attach(cam, bounds);
            background.SetRoom(-1);
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.SetBounds(bounds);
            follow.SetTarget(player.transform);
            follow.SnapToTarget();
        }

        // ---- 그림 (모두 자리 표시) ----

        private void BuildDecor(float ground)
        {
            // 판 마을과 같은 가로등·꽃 (Resources/Village). 건물 문 앞은 비운다
            float[] lamps = { 6f, 15f, 20f, 28f, 33f, 40f };
            foreach (float x in lamps) Place(VillageSprite("Lamp"), x, ground, -4, Color.white);
            float[] flowers = { 4f, 13f, 17.5f, 30.5f, 36f };
            for (int i = 0; i < flowers.Length; i++) Place(VillageSprite("Flowers" + (i % 3)), flowers[i], ground, -1, Color.white);
        }

        private void BuildAcademy(float ground)
        {
            float x = CityPlazaRule.SpotX(CityPlazaSpot.Academy);
            Place(VillageSprite("Shop"), x, ground, -3, AcademyTint);
            Label(CityPlazaRule.Name(CityPlazaSpot.Academy), x, ground + 4.4f, 0.042f, new Color(0.75f, 0.88f, 1f));
            prompts[(int)CityPlazaSpot.Academy] = Prompt(CityPlazaSpot.Academy, x, ground + 3.7f);
        }

        // 수정 탑: 돌 받침 위에 떠 있는 금 간 수정 (CityMenu 수정 탑 창의 그림과 같은 모양). 탑 단계가 오를수록 밝다.
        private void BuildTower(float ground, int towerLevels)
        {
            float x = CityPlazaRule.SpotX(CityPlazaSpot.Tower);
            var pedestal = TrapCommon.AddSprite(transform, "TowerPedestal", null, Vector2.zero, new Vector2(3f, 1.2f), new Color(0.42f, 0.38f, 0.5f), -3);
            pedestal.transform.position = new Vector3(x, ground + 0.6f, 0f);
            var pillar = TrapCommon.AddSprite(transform, "TowerPillar", null, Vector2.zero, new Vector2(1.6f, 2.4f), new Color(0.5f, 0.46f, 0.6f), -4);
            pillar.transform.position = new Vector3(x, ground + 2.4f, 0f);

            var holder = new GameObject("TowerCrystal").transform;
            holder.SetParent(transform, false);
            holder.position = new Vector3(x, ground + 5.2f, 0f);
            float brightness = Mathf.Lerp(0.45f, 1f, towerLevels / (float)CrystalTowerRule.TotalLevels);
            crystalGlow = TrapCommon.AddSprite(holder, "Glow", null, Vector2.zero, new Vector2(3.4f, 4.2f), new Color(0.75f, 0.6f, 1f, 0.18f * brightness), -6);
            crystal = TrapCommon.AddSprite(holder, "Crystal", null, Vector2.zero, new Vector2(1.6f, 1.6f), CrystalColor * brightness, -2);
            crystal.color = new Color(crystal.color.r, crystal.color.g, crystal.color.b, 1f);
            crystal.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            holder.localScale = new Vector3(0.75f, 1.25f, 1f); // 세로로 긴 마름모

            // 남은 금 (CityTalkRule.Cracks): 자리는 늘 같게
            int cracks = CityTalkRule.Cracks(towerLevels);
            var random = new System.Random(77);
            for (int i = 0; i < CrystalTowerRule.TotalLevels; i++)
            {
                float cx = ((float)random.NextDouble() - 0.5f) * 1.1f;
                float cy = ((float)random.NextDouble() - 0.5f) * 1.1f;
                float angle = (float)random.NextDouble() * 180f;
                if (i >= cracks) continue;
                var crack = TrapCommon.AddSprite(holder, "Crack", null, new Vector2(cx, cy), new Vector2(0.4f, 0.05f), new Color(0.25f, 0.15f, 0.4f, 0.85f), -1);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            Label(CityPlazaRule.Name(CityPlazaSpot.Tower), x, ground + 7.6f, 0.042f, new Color(0.94f, 0.72f, 1f));
            prompts[(int)CityPlazaSpot.Tower] = Prompt(CityPlazaSpot.Tower, x, ground + 3.9f);
        }

        private void BuildGate(float ground)
        {
            float x = CityPlazaRule.SpotX(CityPlazaSpot.Gate);
            var portal = EffectLibrary.CreateVisual(transform, "GatePortal", TrapCommon.Frames("Exit"), 10f, true, new Color(1f, 0.9f, 0.4f), 1.4f, 1);
            portal.transform.position = new Vector3(x, ground + 1.5f, 0f);
            Label("성문 밖 → 스테이지", x, ground + 4.4f, 0.036f, new Color(1f, 0.85f, 0.45f));
            prompts[(int)CityPlazaSpot.Gate] = Prompt(CityPlazaSpot.Gate, x, ground + 3.6f);
        }

        private GameObject Prompt(CityPlazaSpot spot, float x, float y)
        {
            var mesh = Label(CityPlazaRule.Prompt(spot), x, y, 0.05f, Cream);
            mesh.gameObject.SetActive(false);
            return mesh.gameObject;
        }

        private TextMesh Label(string text, float x, float y, float size, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, y, 0f);
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 48;
            mesh.fontStyle = FontStyle.Bold;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            if (font != null) renderer.sharedMaterial = font.material;
            renderer.sortingOrder = 5;
            return mesh;
        }

        private void Place(Sprite sprite, float localX, float ground, int order, Color tint)
        {
            if (sprite == null) return;
            var go = new GameObject(sprite.name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(origin.x + localX, ground, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = tint;
        }

        // 마을 그림 (16픽셀 = 1유닛, 발 아래 가운데 기준). 한 번 만든 Sprite는 다시 쓴다 (도시에 올 때마다 쌓이지 않게)
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> sprites = new System.Collections.Generic.Dictionary<string, Sprite>();

        private static Sprite VillageSprite(string name)
        {
            if (sprites.TryGetValue(name, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>("Village/" + name);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0f), VillageBuilding.PixelsPerUnit);
            sprite.name = name;
            sprites[name] = sprite;
            return sprite;
        }

        // ---- 걷기·고르기 ----

        // 창이 열린 동안 몸을 묶는다 (판의 HUD 창과 같은 PlayerControlState.Locked)
        public void Lock(bool value)
        {
            locked = value;
            if (control != null) control.Locked = value;
        }

        private void Update()
        {
            if (tornDown || player == null) return;
            float t = Time.unscaledTime;
            if (crystal != null) crystal.transform.parent.localPosition = new Vector3(crystal.transform.parent.localPosition.x, CityPlazaRule.FloorTop + 5.2f + Mathf.Sin(t * 1.6f) * 0.12f, 0f);
            if (crystalGlow != null) crystalGlow.transform.localScale = new Vector3(3.4f, 4.2f, 1f) * (0.94f + 0.06f * Mathf.Sin(t * 2.5f));

            var spot = CityPlazaRule.SpotAt(player.transform.position.x - origin.x);
            for (int i = 0; i < prompts.Length; i++)
            {
                if (prompts[i] == null) continue;
                bool show = !locked && (int)spot == i;
                if (prompts[i].activeSelf != show) prompts[i].SetActive(show);
                if (show) prompts[i].transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 6f));
            }

            if (locked || spot == CityPlazaSpot.None || control == null || Time.timeScale <= 0f) return;
            if (!RoleInput.InteractDown(control)) return;
            GameAudio.PlaySfx("UiClick", 0.7f, 0.04f);
            SpotChosen?.Invoke(spot);
        }

        // 광장·플레이어를 치운다. 같은 프레임에 새 판이 시작되므로(출발) 먼저 꺼서 물리·FindObjects에서 바로 빠지게 한다.
        public void Teardown()
        {
            if (tornDown) return;
            tornDown = true;
            if (player != null)
            {
                player.gameObject.SetActive(false);
                Destroy(player.gameObject);
            }
            player = null;
            // B 평타가 남긴 마력탄 (광장에서 쏜 것)
            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (projectile.transform.position.x < CityPlazaRule.OriginX + CityPlazaRule.Cols + 40f) Destroy(projectile.gameObject);
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
