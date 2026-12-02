using System;
using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 전투 방 설계 (2026-12-02 레벨 디자인 1단계, Docs 레벨 디자인 v2 "전투 방 모양·웨이브").
    // 목표: 2인 기준 스테이지 하나 10~20분, 난이도는 던그리드·스컬 정도. 예전 전투 방은 늘 같은 낮은 발판 둘 + 적 3~6마리 한 번에였다.
    // - 지형: 바닥은 평평하게 두고(중간보스·벽 위 궁수·땅속 매복이 바닥을 쓴다) 발판 배치만 5가지. 깊을수록 높은 층이 많은 모양이 열린다.
    //   발판은 6~25열 안에만 둔다 (2~5열·26~29열은 벽 위 궁수 선반 자리, 4층(바닥 + 4) 행도 그 선반 높이라 쓰지 않는다).
    //   한 층은 2칸씩 (플레이어 점프 약 2.45칸, 적 ChaseNavRule 최대 2.6칸).
    // - 적: 깊이에 따라 점수 예산 round(4 + 6·깊이)를 적 비용(슬라임·고블린 1, 궁수 1.5, 병사 2)으로 채우고 1~3차 웨이브로 나눈다.
    //   다음 웨이브는 앞 웨이브를 거의 다 쓰러뜨리면 나온다 (ArenaZone). 궁수는 높은 발판이 있으면 그 위에 선다.
    // 모양 고르기는 지형 난수열을 쓰지 않는다 (키 해시) — 같은 방의 다른 것은 그대로다.
    public static class ArenaPlanRule
    {
        public enum Shape
        {
            Twin,     // A 낮은 발판 둘 (예전 모양)
            Steps,    // B 양옆 낮은 발판 + 가운데 2층
            Hill,     // C 가운데 넓은 1층 + 그 위 2층
            Crown,    // D 양옆 1층 + 가운데 두 2층 (M자)
            Tower     // E 양옆 1층 + 가운데 2층 + 꼭대기 3층 (궁수 자리)
        }

        public struct Platform
        {
            public int X0, X1; // 열 (구역 왼쪽 끝이 2인 한 화면 기준)
            public int Rise;   // 발판 행 = 바닥 서는 칸 + Rise (1, 3, 5)
            public Platform(int x0, int x1, int rise) { X0 = x0; X1 = x1; Rise = rise; }
        }

        public const int MinX = 6;
        public const int MaxX = 25;

        // 모양이 열리는 깊이
        public static float MinDepth(Shape shape)
        {
            switch (shape)
            {
                case Shape.Hill: return 0.25f;
                case Shape.Crown: return 0.4f;
                case Shape.Tower: return 0.55f;
                default: return 0f;
            }
        }

        private static readonly Shape[] All = { Shape.Twin, Shape.Steps, Shape.Hill, Shape.Crown, Shape.Tower };

        // key: 방마다 다른 값 (시드·방 번호 해시). 열린 모양 중 고르되 깊이가 열어 준 가장 새 모양에 조금 더 무게를 준다.
        public static Shape PickShape(int key, float depth)
        {
            var open = new List<Shape>();
            foreach (var s in All) if (depth >= MinDepth(s)) open.Add(s);
            uint h = unchecked((uint)key * 2654435761u);
            h ^= h >> 15;
            int slots = open.Count + 1; // 마지막(가장 새) 모양은 두 칸
            int pick = (int)(h % (uint)slots);
            return open[Math.Min(pick, open.Count - 1)];
        }

        public static Platform[] Platforms(Shape shape)
        {
            switch (shape)
            {
                case Shape.Steps: return new[] { new Platform(6, 9, 1), new Platform(12, 19, 3), new Platform(22, 25, 1) };
                case Shape.Hill: return new[] { new Platform(10, 21, 1), new Platform(13, 18, 3) };
                case Shape.Crown: return new[] { new Platform(6, 9, 1), new Platform(11, 14, 3), new Platform(17, 20, 3), new Platform(22, 25, 1) };
                case Shape.Tower: return new[] { new Platform(7, 10, 1), new Platform(13, 18, 3), new Platform(21, 24, 1), new Platform(14, 17, 5) };
                default: return new[] { new Platform(7, 11, 1), new Platform(20, 24, 1) };
            }
        }

        // 가장 높은 발판 (궁수 자리)
        public static Platform Highest(Shape shape)
        {
            var all = Platforms(shape);
            var best = all[0];
            foreach (var p in all) if (p.Rise > best.Rise) best = p;
            return best;
        }

        // ------------------------------------------------------------------ 웨이브

        public static int Budget(float depth) => (int)Math.Round(4 + 6 * Clamp01(depth));

        public static float Cost(StageEnemy enemy)
        {
            switch (enemy)
            {
                case StageEnemy.GoblinArcher: return 1.5f;
                case StageEnemy.GoblinSoldier: return 2f;
                case StageEnemy.MotherSlime:
                case StageEnemy.GoblinWarrior: return 5f;
                default: return 1f;
            }
        }

        public static int WaveCount(float depth) => depth < 0.3f ? 1 : depth < 0.65f ? 2 : 3;

        public const int MinPerWave = 2;
        public const int MaxEnemies = 8;

        public struct Entry
        {
            public StageEnemy Enemy;
            public int Wave;
        }

        // pick: 깊이에 맞는 일반 적 하나 (ChunkGenerator.PickEnemy). 예산을 다 쓸 때까지 뽑고 웨이브로 나눈다.
        // 웨이브마다 MinPerWave 마리 이상이 되도록 웨이브 수를 줄인다.
        public static List<Entry> PlanWaves(float depth, Func<StageEnemy> pick)
        {
            var enemies = new List<StageEnemy>();
            float left = Budget(depth);
            while ((left > 0.5f || enemies.Count < 3) && enemies.Count < MaxEnemies)
            {
                var e = pick();
                if (Cost(e) > left + 0.01f && enemies.Count >= 3) break; // 예산을 넘는 마지막 적은 빼되 3마리는 채운다
                enemies.Add(e);
                left -= Cost(e);
            }

            int waves = Math.Max(1, Math.Min(WaveCount(depth), enemies.Count / MinPerWave));
            var plan = new List<Entry>(enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
                plan.Add(new Entry { Enemy = enemies[i], Wave = i * waves / enemies.Count });
            return plan;
        }

        // 정예 방: 1차 정예 + 호위 하나, 2차 일반 둘 (정예를 쓰러뜨린 뒤 숨 돌릴 틈 없이 마무리).
        public static List<Entry> PlanElite(StageEnemy elite, Func<StageEnemy> pick)
        {
            return new List<Entry>
            {
                new Entry { Enemy = elite, Wave = 0 },
                new Entry { Enemy = pick(), Wave = 0 },
                new Entry { Enemy = pick(), Wave = 1 },
                new Entry { Enemy = pick(), Wave = 1 }
            };
        }

        // 한 웨이브 n마리를 구역 바닥에 고르게 (8~26열). 웨이브마다 자리를 조금씩 엇갈린다.
        public static int SpreadX(int i, int n, int wave)
        {
            int offset = (wave % 2) * 2;
            if (n <= 1) return 15 + offset;
            return 8 + offset + (int)Math.Round(i * ((18.0 - offset) / (n - 1)));
        }

        // 다음 웨이브를 내보낼 때: 살아 있는 적이 이 수 이하
        public const int NextWaveAlive = 1;
        public static bool ReadyForNextWave(int alive) => alive <= NextWaveAlive;

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
