using System;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 걷는 쉬는 방의 공통 몸통 (도시 광장 CityPlaza, 쉼터 RestArea): 평평한 바닥 + 양쪽 벽, 플레이어·카메라, 건물 앞 "[W] 이름" 안내,
    // W(↑) 톡 → SpotChosen(건물 번호). 창이 열린 동안은 메뉴 쪽이 Lock(true)로 몸을 묶는다. 적·함정 없음.
    // 판 스테이지(방 격자, 0 이상 좌표)와 겹치지 않게 먼 음수 자리에 만든다. 떠날 때 Teardown이 플레이어까지 끄고 치운다.
    public abstract class HubRoom : MonoBehaviour
    {
        public event Action<int> SpotChosen;

        protected Vector2 origin;
        protected PlayerMovement player;
        private PlayerControlState control;
        private GameObject[] prompts;
        private float[] spotXs;
        private float halfWidth;
        private bool locked;
        private bool tornDown;

        protected static readonly Color Cream = new Color(1f, 0.957f, 0.839f);

        public PlayerMovement Body => player;

        // 바닥·벽·플레이어·카메라. spots: 건물 가운데 x (방 왼쪽에서 칸), startX: 들어올 때 서는 x
        protected void BuildRoom(Vector2 roomOrigin, int cols, int wallWidth, int floorTop, float viewHeight, float[] spots, float interactHalfWidth, float startX)
        {
            origin = roomOrigin;
            transform.position = origin;
            spotXs = spots;
            halfWidth = interactHalfWidth;
            prompts = new GameObject[spots.Length];
            var artConfig = Resources.Load<LevelArtConfig>("LevelArtConfig");

            // 바닥 + 양쪽 벽: 스테이지와 같은 청크 생성기로 (지형 그림·콜라이더·Ground 층이 판과 같다)
            var chunk = new ChunkData(cols) { Kind = ChunkKind.Start, Stage = 1 };
            for (int x = 0; x < cols; x++)
            {
                bool wall = x < wallWidth || x >= cols - wallWidth;
                chunk.FillColumn(x, wall ? ChunkData.Height : floorTop);
            }
            chunk.EntryHeight = floorTop;
            chunk.ExitHeight = floorTop;
            ChunkBuilder.Build(chunk, transform, artConfig != null ? artConfig.groundTile : null, origin);

            var start = new Vector3(origin.x + startX, origin.y + floorTop + ChunkStreamer.SpawnLift, 0f);
            player = PlayerSpawner.Spawn(start, artConfig);
            control = player.GetComponent<PlayerControlState>();
            SetupCamera(new Rect(origin.x, origin.y, cols, viewHeight));
        }

        private void SetupCamera(Rect bounds)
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
            StageEvents.Depth = 0f; // 지난 판 깊이로 배경이 어둡게 남지 않게 (배경 색조는 깊이를 본다)
            var background = ParallaxBackground.Attach(cam, bounds);
            background.SetRoom(-1);
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.SetBounds(bounds);
            follow.SetTarget(player.transform);
            follow.SnapToTarget();
        }

        // 건물 머리 위 "[W] 이름" (앞에 섰을 때만 보인다)
        protected void AddPrompt(int spot, string text, float worldY)
        {
            var mesh = Label(text, origin.x + spotXs[spot], worldY, 0.05f, Cream);
            mesh.gameObject.SetActive(false);
            prompts[spot] = mesh.gameObject;
        }

        protected TextMesh Label(string text, float x, float y, float size, Color color)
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

        // 그림 하나를 바닥(발 아래 가운데) 자리에. localX는 방 왼쪽에서 칸
        protected SpriteRenderer Place(Sprite sprite, float localX, float worldY, int order, Color tint)
        {
            if (sprite == null) return null;
            var go = new GameObject(sprite.name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(origin.x + localX, worldY, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = tint;
            return renderer;
        }

        // 마을 그림 (Resources/Village, 16픽셀 = 1유닛, 발 아래 가운데 기준). 한 번 만든 Sprite는 다시 쓴다 (올 때마다 쌓이지 않게)
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> sprites = new System.Collections.Generic.Dictionary<string, Sprite>();

        protected static Sprite VillageSprite(string name)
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

        public bool Locked => locked; // 창이 열려 있는지 (아루·벨 한마디가 창 뒤에서 흘러가지 않게 — Core/Banter)

        // 창이 열린 동안 몸을 묶는다 (판의 HUD 창과 같은 PlayerControlState.Locked)
        public void Lock(bool value)
        {
            locked = value;
            if (control != null) control.Locked = value;
        }

        protected virtual void Animate(float time) { }

        private void Update()
        {
            if (tornDown || player == null || spotXs == null) return;
            float t = Time.unscaledTime;
            Animate(t);

            int spot = HubRoomRule.SpotAt(player.transform.position.x - origin.x, spotXs, halfWidth);
            for (int i = 0; i < prompts.Length; i++)
            {
                if (prompts[i] == null) continue;
                bool show = !locked && spot == i;
                if (prompts[i].activeSelf != show) prompts[i].SetActive(show);
                if (show) prompts[i].transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 6f));
            }

            if (control == null) return;
            // W 톡 기록(RoleInput)은 매 프레임 불러야 정확하다: 건물 앞에 닿기 전에 누른 W를 떼어도 톡으로 친다 (2026-12-05 점검)
            bool interact = RoleInput.InteractDown(control);
            if (locked || spot < 0 || Time.timeScale <= 0f || !interact) return;
            GameAudio.PlaySfx("UiClick", 0.7f, 0.04f);
            SpotChosen?.Invoke(spot);
        }

        // 방·플레이어를 치운다. 같은 프레임에 새 판이 시작되므로(출발) 먼저 꺼서 물리·FindObjects에서 바로 빠지게 한다.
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
            // B 평타가 남긴 마력탄 (이 방에서 쏜 것: 판 방 격자는 0 이상 좌표라 음수 쪽만)
            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (projectile.transform.position.x < -100f) Destroy(projectile.gameObject);
            }
            // 땅에 남는 마법(불꽃 벽·땅 가시·물안개)도 같은 규칙으로 (PlaytestBootstrap.TeardownWorld와 같게, 2026-12-05 점검)
            foreach (var wall in FindObjectsByType<FireWall>(FindObjectsSortMode.None))
                if (wall.transform.position.x < -100f) Destroy(wall.gameObject);
            foreach (var spike in FindObjectsByType<GroundSpike>(FindObjectsSortMode.None))
                if (spike.transform.position.x < -100f) Destroy(spike.gameObject);
            foreach (var mist in FindObjectsByType<MistZone>(FindObjectsSortMode.None))
                if (mist.transform.position.x < -100f) Destroy(mist.gameObject);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // 만들다 실패하면 치우고 null (메뉴 쪽은 예전 창만 쓴다)
        protected static T CreateSafely<T>(string name, Action<T> build) where T : HubRoom
        {
            var go = new GameObject(name);
            var room = go.AddComponent<T>();
            try
            {
                build(room);
                return room;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{name}] 걷는 방을 만들지 못해 메뉴 창으로 엽니다: {e.Message}");
                room.Teardown();
                return null;
            }
        }
    }
}
