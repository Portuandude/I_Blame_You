using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkData(타일 격자)를 씬 오브젝트로 만든다: 땅은 직사각형으로 묶어 한 청크당 콜라이더 하나(CompositeCollider2D)로 합치고,
    // 발판은 위에서만 밟히는 판(PlatformEffector2D)으로 만든다. 함정/적/전투 구역은 ChunkStreamer가 붙인다.
    public static class ChunkBuilder
    {
        public const float PlatformThickness = 0.3f;

        private static readonly Color FallbackGround = new Color(0.36f, 0.31f, 0.27f);

        public static Transform Build(ChunkData chunk, Transform parent, Sprite groundTile)
        {
            return Build(chunk, parent, groundTile, new Vector2(chunk.Index * ChunkData.Width, 0f));
        }

        // origin: 청크 왼쪽 아래의 월드 위치 (방 격자 모드에서는 방마다 다르다).
        public static Transform Build(ChunkData chunk, Transform parent, Sprite groundTile, Vector2 origin)
        {
            var root = new GameObject($"Chunk_{chunk.Index:00}_{chunk.Kind}").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(origin.x, origin.y, 0f);

            // 새 팔레트 지형 그림이 있으면 그것을 쓰고 외부 타일(groundTile)은 쓰지 않는다.
            var terrain = TerrainDresser.Load();
            BuildBackground(chunk, root);
            BuildSolids(chunk, root, terrain != null ? null : groundTile, terrain != null);
            BuildPlatforms(chunk, root, groundTile);
            terrain?.Dress(chunk, root);
            return root;
        }

        // 전투/휴식/동굴처럼 성격이 다른 청크는 시차 배경(ParallaxBackground) 위에 반투명 색을 덮어 멀리서도 알아보게 한다.
        private static void BuildBackground(ChunkData chunk, Transform root)
        {
            Color? tint = null;
            switch (chunk.Kind)
            {
                case ChunkKind.Arena: tint = new Color(0.55f, 0.12f, 0.2f, 0.28f); break;
                case ChunkKind.EliteArena: tint = new Color(0.7f, 0.25f, 0.1f, 0.32f); break;
                case ChunkKind.Boss: tint = new Color(0.6f, 0.06f, 0.08f, 0.25f); break;
                case ChunkKind.Rest: tint = new Color(0.2f, 0.6f, 0.65f, 0.22f); break;
                case ChunkKind.ElementGate: tint = new Color(0.25f, 0.85f, 0.75f, 0.22f); break; // 보라 배경과 겹치지 않게 청록
                case ChunkKind.MovingBridge:
                case ChunkKind.SwitchBridge: tint = new Color(0.35f, 0.75f, 1f, 0.3f); break;
                case ChunkKind.Cave: tint = new Color(0.06f, 0.05f, 0.09f, 0.88f); break; // 동굴은 배경을 거의 가린다
                case ChunkKind.Pillars: tint = new Color(1f, 0.62f, 0.35f, 0.16f); break; // 기둥 숲: 노을빛 (깊은 낭떠러지 느낌)
                case ChunkKind.TwinPath: tint = new Color(0.45f, 0.9f, 0.5f, 0.14f); break; // 두 갈래 길: 연두
                case ChunkKind.MirrorPuzzle:
                case ChunkKind.WispPuzzle: // 떠도는 정령 방도 어두운 남색 (빛나는 정령이 돋보이게)
                case ChunkKind.EchoBellPuzzle: // 메아리 종 방도 (빛나는 종이 돋보이게)
                case ChunkKind.LanternPuzzle: tint = new Color(0.12f, 0.1f, 0.3f, 0.45f); break; // 등불 순서 방: 어두운 남색 (켜진 등불이 돋보이게)
                case ChunkKind.ShadowStepPuzzle: tint = new Color(0.04f, 0.03f, 0.08f, 0.8f); break; // 숨은 발판 방: 거의 깜깜 (드러난 발판이 빛나 보이게)
                case ChunkKind.CounterPuzzle: tint = new Color(0.95f, 0.8f, 0.35f, 0.14f); break; // 상성 금고 방: 옅은 금빛 (금고·벽화가 돋보이게)
                case ChunkKind.WindBoxPuzzle: tint = new Color(0.45f, 0.95f, 0.8f, 0.16f); break; // 바람 상자 방: 옅은 바람빛 (돌 상자가 돋보이게)
            }

            if (!tint.HasValue) return;

            var go = new GameObject("Background");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(chunk.Cols / 2f, ChunkData.Height / 2f, 0f);
            go.transform.localScale = new Vector3(chunk.Cols, ChunkData.Height + 8f, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateSquare();
            renderer.color = tint.Value;
            renderer.sortingOrder = -10;
        }

        // 땅 타일을 큰 직사각형으로 묶는다 (가로로 최대한 늘린 뒤 같은 폭으로 위로 늘림).
        private static void BuildSolids(ChunkData chunk, Transform root, Sprite groundTile, bool dressed)
        {
            var solids = new GameObject("Ground");
            solids.transform.SetParent(root, false);
            solids.layer = TrapCommon.GroundLayer;

            var body = solids.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = solids.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.sharedMaterial = PhysicsMaterialFactory.Frictionless();

            var used = new bool[chunk.Cols, ChunkData.Height];
            for (int y = 0; y < ChunkData.Height; y++)
            {
                for (int x = 0; x < chunk.Cols; x++)
                {
                    if (used[x, y] || chunk.Tiles[x, y] != StageTile.Solid) continue;

                    int width = 1;
                    while (x + width < chunk.Cols && !used[x + width, y] && chunk.Tiles[x + width, y] == StageTile.Solid) width++;

                    int height = 1;
                    while (y + height < ChunkData.Height && RowFree(chunk, used, x, width, y + height)) height++;

                    for (int dy = 0; dy < height; dy++)
                        for (int dx = 0; dx < width; dx++)
                            used[x + dx, y + dy] = true;

                    CreateBlock(solids.transform, new Vector2(x, y), new Vector2(width, height), groundTile, dressed);
                }
            }
        }

        private static bool RowFree(ChunkData chunk, bool[,] used, int x, int width, int y)
        {
            for (int dx = 0; dx < width; dx++)
            {
                if (used[x + dx, y] || chunk.Tiles[x + dx, y] != StageTile.Solid) return false;
            }

            return true;
        }

        private static void CreateBlock(Transform parent, Vector2 bottomLeft, Vector2 size, Sprite groundTile, bool dressed)
        {
            var go = new GameObject("Block");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = bottomLeft + size / 2f;
            go.layer = parent.gameObject.layer;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.compositeOperation = Collider2D.CompositeOperation.Merge;

            if (dressed)
            {
                TerrainDresser.Fill(go.transform, size);
                return;
            }

            if (groundTile != null)
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = groundTile;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = size;
                return;
            }

            // 타일 아트가 없을 때: 콜라이더 크기가 스케일에 영향받지 않도록 단색 그림만 자식으로 늘린다.
            var fill = new GameObject("Fill");
            fill.transform.SetParent(go.transform, false);
            fill.transform.localScale = new Vector3(size.x, size.y, 1f);
            var fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = SolidSpriteFactory.CreateSquare();
            fillRenderer.color = FallbackGround;
        }

        // 같은 행에 이어진 발판 칸을 하나의 판으로 만든다. 판은 칸의 윗부분에만 있어서 아래로 걸어 지나갈 수 있다.
        private static void BuildPlatforms(ChunkData chunk, Transform root, Sprite groundTile)
        {
            var plank = TrapCommon.Frame("Platform");
            for (int y = 0; y < ChunkData.Height; y++)
            {
                for (int x = 0; x < chunk.Cols; x++)
                {
                    if (chunk.Tiles[x, y] != StageTile.Platform) continue;
                    int start = x;
                    while (x + 1 < chunk.Cols && chunk.Tiles[x + 1, y] == StageTile.Platform) x++;
                    CreatePlatform(root, start, x - start + 1, y + 1f, plank, groundTile);
                }
            }
        }

        private static void CreatePlatform(Transform root, int x, int width, float top, Sprite plank, Sprite groundTile)
        {
            var go = new GameObject("Platform");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(x + width / 2f, top - PlatformThickness / 2f, 0f);
            go.layer = TrapCommon.GroundLayer;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, PlatformThickness);
            collider.usedByEffector = true;
            collider.sharedMaterial = PhysicsMaterialFactory.Frictionless();
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            for (int i = 0; i < width; i++)
            {
                var sprite = plank != null ? plank : groundTile;
                var renderer = TrapCommon.AddSprite(go.transform, $"Plank_{i}", sprite, new Vector2(i - (width - 1) / 2f, 0f),
                    new Vector2(1f, PlatformThickness + 0.1f), new Color(0.65f, 0.5f, 0.32f), 0);
                if (plank == null && groundTile != null)
                {
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.size = new Vector2(1f, PlatformThickness + 0.1f);
                }
            }
        }
    }
}
