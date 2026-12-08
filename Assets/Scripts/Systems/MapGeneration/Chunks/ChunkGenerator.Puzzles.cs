using System;

namespace IBlameYou.Systems
{
    // ChunkGenerator 나눈 파일: 퍼즐 방 지형 — 등불 순서·거울 룬·바람 상자 (Docs/PuzzleRoomDesign.md).
    public static partial class ChunkGenerator
    {
        // 퍼즐 방 "등불 순서" (2026-11-14, Docs/PuzzleRoomDesign.md 3절). 평지 + 아래에서 뚫고 오르는 발판 둘(계단):
        // 바닥(낮음) · 가운데 발판(선 칸 = 바닥 + 2) · 높은 발판(바닥 + 4)에 등불 하나씩. 속성과 켜는 순서는 난수로 섞는다.
        // 벽화는 오른쪽 벽 쪽에 켜는 순서대로 등불 그림을 높이로 그린다 (색 없음 → 높이로 속성을 알아내는 추리).
        // 등불 판정은 선 칸 바닥 위 0.1~1.8유닛이라 그 높이에 서서 쏘아야 맞는다. 문은 막지 않는다 (못 풀어도 지나간다).
        public const int LanternLowX = 4;
        public const int LanternMidX = 11;
        public const int LanternHighX = 18;
        public const int LanternMidPlatformX0 = 8, LanternMidPlatformX1 = 13;   // 발판 행 = 바닥 + 1 (선 칸 바닥 + 2)
        public const int LanternHighPlatformX0 = 15, LanternHighPlatformX1 = 20; // 발판 행 = 바닥 + 3 (선 칸 바닥 + 4)
        public const int LanternMidRise = 2;
        public const int LanternHighRise = 4;
        public const int LanternChestX = 24;
        public const int LanternMuralX = 28;
        public const int LanternCount = 3;

        private static void BuildLanternPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddLanternPuzzle(chunk, ground, rng);
        }

        // 지형이 평평한 청크에 발판 둘 + 등불 셋 + 벽화 + 상자 자리를 놓는다 (대체 청크도 같은 모양).
        private static void AddLanternPuzzle(ChunkData chunk, int ground, Random rng)
        {
            chunk.SetRow(LanternMidPlatformX0, LanternMidPlatformX1, ground + LanternMidRise - 1, StageTile.Platform);
            chunk.SetRow(LanternHighPlatformX0, LanternHighPlatformX1, ground + LanternHighRise - 1, StageTile.Platform);

            // 속성: 불·물·바람을 섞어 낮음·가운데·높음에. 순서: 0~2를 섞어 낮음·가운데·높음이 몇 번째로 켜지는지.
            var elements = Shuffled(rng, LanternCount);
            var order = Shuffled(rng, LanternCount);
            int[] xs = { LanternLowX, LanternMidX, LanternHighX };
            int[] rises = { 0, LanternMidRise, LanternHighRise };
            for (int i = 0; i < LanternCount; i++)
                chunk.Features.Add(new ChunkFeature
                {
                    Kind = FeatureKind.Lantern, X = xs[i], Y = ground + rises[i], Width = 1,
                    ElementIndex = elements[i], Direction = order[i]
                });
            chunk.AddFeature(FeatureKind.LanternMural, LanternMuralX, ground);
            chunk.AddFeature(FeatureKind.PuzzleChest, LanternChestX, ground);
        }

        // 퍼즐 방 "거울 룬" (2026-11-14, Docs/PuzzleRoomDesign.md 2절 3번): 평지 바닥에 등불 셋(왼쪽·가운데·오른쪽, 속성·순서 섞임).
        // 방 가운데 위에 걸린 거울이 켜는 순서를 "좌우가 뒤집힌 자리"의 작은 등불 그림을 차례로 깜빡여 보인다 (색 없음).
        // → 거울에서 오른쪽 그림이 먼저 깜빡이면 실제로는 왼쪽 등불이 먼저. 기억 + 거울 뒤집기 추리. 등불 순서와 같은 판정(LanternPuzzle).
        // 바닥 등불은 마법이 처음 닿는 트리거라, 먼 등불을 쏘려면 A가 가까운 등불을 지나 그 옆으로 가야 한다.
        public const int MirrorLeftX = 5;
        public const int MirrorCenterX = 16;
        public const int MirrorRightX = 26;
        public const int MirrorChestX = 11;

        private static void BuildMirrorPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddMirrorPuzzle(chunk, ground, rng);
        }

        private static void AddMirrorPuzzle(ChunkData chunk, int ground, Random rng)
        {
            var elements = Shuffled(rng, LanternCount);
            var order = Shuffled(rng, LanternCount);
            int[] xs = { MirrorLeftX, MirrorCenterX, MirrorRightX };
            for (int i = 0; i < LanternCount; i++)
                chunk.Features.Add(new ChunkFeature
                {
                    Kind = FeatureKind.Lantern, X = xs[i], Y = ground, Width = 1, ElementIndex = elements[i], Direction = order[i]
                });
            chunk.AddFeature(FeatureKind.MirrorMural, MirrorCenterX, ground);
            chunk.AddFeature(FeatureKind.PuzzleChest, MirrorChestX, ground);
        }

        // 퍼즐 방 "바람 상자" (2026-11-22, Docs/PuzzleRoomDesign.md 2절 4번, 기본안 = 칸 단위로 미는 상자):
        // 평지 한쪽 위에 걸린 한쪽 발판 선반(서는 칸 = 바닥 + WindLedgeRise)에 회복 구슬 + 동전 무더기. 걷기 점프(약 2.45칸)로는 못 오른다.
        // 반대쪽 바닥에 돌 상자 하나: B의 바람 마법에 맞으면 맞은 반대쪽으로 한 칸 미끄러진다 (WindBoxRules).
        // 상자를 선반 아래나 바로 옆까지 밀면 A가 상자 위(바닥 + 1)에서 뛰어 선반에 오른다. 선반 둘레는 마력 안개라 순간이동·대시로 못 건너뛴다.
        // 선반은 한쪽 발판이라 아래로 걸어 지나가고, 상자가 선반 밑에 들어가도 길을 막지 않는다 (상자 1칸 + 위가 발판).
        // 상자 없이도 방은 지나갈 수 있다 (검증기는 상자를 무시). 선반이 왼쪽/오른쪽인지는 시드로.
        public const int WindLedgeWidth = 4;
        public const int WindLedgeRise = 3;      // 선반 위 서는 칸 = 바닥 + 3 (발판 행 = 바닥 + 2)
        public const int WindLedgeRightX0 = 20;  // 오른쪽 선반의 왼쪽 열 (왼쪽 선반은 좌우 거울 자리)
        public const int WindBoxStartGap = 7;    // 상자 처음 자리 = 선반 가까운 끝에서 이만큼 떨어진 열 (바람 6번이면 선반 옆)
        public const int WindWardMargin = 5;     // 선반 양옆 마력 안개 폭 (순간이동 4칸 + 낙하 중 옆으로 흐르는 거리(약 2.3칸)보다 넉넉히. 4면 여유 0.8칸뿐이라 5)

        public static int WindLedgeX0(bool right) => right ? WindLedgeRightX0 : W - WindLedgeRightX0 - WindLedgeWidth;

        private static void BuildWindBoxPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddWindBoxPuzzle(chunk, ground, rng);
        }

        private static void AddWindBoxPuzzle(ChunkData chunk, int ground, Random rng)
        {
            bool right = rng.Next(2) == 0;
            int x0 = WindLedgeX0(right);
            int x1 = x0 + WindLedgeWidth - 1;
            chunk.SetRow(x0, x1, ground + WindLedgeRise - 1, StageTile.Platform);
            chunk.AddFeature(FeatureKind.BlinkWard, x0 - WindWardMargin, 0, WindLedgeWidth + 2 * WindWardMargin);
            chunk.AddFeature(FeatureKind.Reward, x0 + 1, ground + WindLedgeRise);
            chunk.AddFeature(FeatureKind.CoinPile, x0 + 2, ground + WindLedgeRise);
            int boxX = right ? x0 - WindBoxStartGap : x1 + WindBoxStartGap;
            chunk.AddFeature(FeatureKind.WindBox, boxX, ground, WindLedgeWidth, x0);
        }

        // 퍼즐 방 "떠도는 정령" (2026-12-07 가안, WispPuzzleRules): 등불 순서 방과 같은 평지 + 발판 둘(바닥·바닥 + 2·바닥 + 4 서는 칸).
        // 세 자리에 정령 하나씩 (속성·길 모양 섞음). 길 가운데 높이가 그 자리 선 칸 + 1이라 그 높이에 서서 쏘면 길 위 어딘가에서 맞는다.
        // 벽화는 등불 벽화 자리(오른쪽)에, 상자는 등불 상자 자리에.
        private static void BuildWispPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddWispPuzzle(chunk, ground, rng);
        }

        private static void AddWispPuzzle(ChunkData chunk, int ground, Random rng)
        {
            chunk.SetRow(LanternMidPlatformX0, LanternMidPlatformX1, ground + LanternMidRise - 1, StageTile.Platform);
            chunk.SetRow(LanternHighPlatformX0, LanternHighPlatformX1, ground + LanternHighRise - 1, StageTile.Platform);
            var elements = Shuffled(rng, WispPuzzleRules.Count);
            var paths = Shuffled(rng, WispPuzzleRules.Count);
            int[] xs = { LanternLowX, LanternMidX, LanternHighX };
            int[] rises = { 0, LanternMidRise, LanternHighRise };
            for (int i = 0; i < WispPuzzleRules.Count; i++)
                chunk.Features.Add(new ChunkFeature
                {
                    Kind = FeatureKind.Wisp, X = xs[i], Y = ground + rises[i], Width = 1,
                    ElementIndex = elements[i], Direction = paths[i]
                });
            chunk.AddFeature(FeatureKind.WispMural, LanternMuralX, ground);
            chunk.AddFeature(FeatureKind.PuzzleChest, LanternChestX, ground);
        }

        // 퍼즐 방 "숨은 발판" (2026-12-08 가안, ShadowStepRules): 평지 + 한쪽(시드) 높은 선반(지형 한쪽 발판) 위 유물 상자 자리.
        // 선반으로 오르는 계단 발판 셋은 지형이 아니라 씬에서만 생기는 숨은 발판(ShadowStep)이다 — 검증기는 보지 않는다 (못 풀어도 지나감).
        // 마지막 발판 왼쪽 한 칸 ~ 선반 오른쪽 한 칸은 마력 안개 (순간이동·대시로 선반에 못 오른다).
        private static void BuildShadowStepPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddShadowStepPuzzle(chunk, ground, rng);
        }

        private static void AddShadowStepPuzzle(ChunkData chunk, int ground, Random rng)
        {
            bool right = rng.Next(2) == 0;
            int pattern = rng.Next(ShadowStepRules.PatternCount);
            int ledgeX0 = ShadowStepRules.LedgeX0(right, W);
            int ledgeX1 = ledgeX0 + ShadowStepRules.LedgeWidth - 1;
            int ledgeRow = ground + ShadowStepRules.LedgeRise;
            chunk.SetRow(ledgeX0, ledgeX1, ledgeRow - 1, StageTile.Platform);
            for (int i = 0; i < ShadowStepRules.StepCount; i++)
                chunk.AddFeature(FeatureKind.ShadowStep, ShadowStepRules.StepX0(pattern, i, right, W), ShadowStepRules.StepRow(ground, i), ShadowStepRules.StepWidth);
            int lastX0 = ShadowStepRules.StepX0(pattern, ShadowStepRules.StepCount - 1, right, W);
            int wardX0 = Math.Min(lastX0, ledgeX0) - ShadowStepRules.WardMargin;
            int wardX1 = Math.Max(lastX0 + ShadowStepRules.StepWidth - 1, ledgeX1) + ShadowStepRules.WardMargin;
            chunk.AddFeature(FeatureKind.BlinkWard, wardX0, 0, wardX1 - wardX0 + 1);
            chunk.AddFeature(FeatureKind.ShadowLedge, ledgeX0, ledgeRow, ShadowStepRules.LedgeWidth);
            chunk.AddFeature(FeatureKind.PuzzleChest, ledgeX0 + (right ? 1 : 2), ledgeRow); // 장비는 상자 오른쪽 1.6칸 (선반 안)
        }

        // 퍼즐 방 "메아리 종" (2026-12-08 가안, EchoBellRules): 등불 순서 방과 같은 평지 + 발판 둘. 종 넷(낮은 종 = 베기, 높은 종 = 마법),
        // 가락(EchoNote 음들), 오른쪽 끝 악보 돌, 가운데 상자 자리. 종·돌은 몸이 없어 검증기는 보지 않는다 (못 풀어도 지나감).
        private static void BuildEchoBellPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddEchoBellPuzzle(chunk, ground, rng);
        }

        private static void AddEchoBellPuzzle(ChunkData chunk, int ground, Random rng)
        {
            chunk.SetRow(LanternMidPlatformX0, LanternMidPlatformX1, ground + LanternMidRise - 1, StageTile.Platform);
            chunk.SetRow(LanternHighPlatformX0, LanternHighPlatformX1, ground + LanternHighRise - 1, StageTile.Platform);
            for (int bell = 0; bell < EchoBellRules.BellCount; bell++)
                chunk.Features.Add(new ChunkFeature
                {
                    Kind = FeatureKind.EchoBell, X = EchoBellRules.BellX[bell], Y = ground + EchoBellRules.BellRise[bell], Width = 1, Direction = bell
                });
            var melody = EchoBellRules.Melody(rng);
            for (int i = 0; i < melody.Length; i++)
                chunk.Features.Add(new ChunkFeature { Kind = FeatureKind.EchoNote, X = i, Y = ground, Width = 1, Direction = melody[i] });
            chunk.AddFeature(FeatureKind.EchoMural, EchoBellRules.MuralX, ground);
            chunk.AddFeature(FeatureKind.PuzzleChest, EchoBellRules.ChestX, ground);
        }

        // 퍼즐 방 "상성 금고" (2026-12-06, Docs/PuzzleRoomDesign.md 2절 5번). 한쪽(시드)에 선반 위 금고: 바닥 위로 뜬 단단한 바닥·뒷벽·지붕 안에
        // 유물 상자 자리가 있고, 앞을 봉인문(CounterGate)이 막는다. 문의 두 문양은 "막는 속성"이고, 여는 것은 그 속성을 이기는 마법이다
        // (물 > 불 > 무 > 바람 > 땅 > 물, CounterPuzzleRules). 반대쪽 벽에는 상성 고리 벽화(CounterMural)가 단서로 걸린다.
        // A가 계단 발판으로 선반에 데려가야 문에 마법이 닿는 높이가 된다 (문은 선반 위에만 서 있음). 금고 밑은 걸어서 지나간다 (못 풀어도 지나감).
        // 금고 둘레는 마력 안개라 순간이동으로 문을 건너뛰지 못한다.
        public const int CounterStepX0 = 11, CounterStepX1 = 14; // 오른쪽 금고 기준. 계단 발판 (서는 칸 = 바닥 + 2)
        public const int CounterShelfX0 = 16, CounterShelfX1 = 21; // 한쪽 발판 선반 (서는 칸 = 바닥 + CounterRise)
        public const int CounterGateX = 22;   // 문 열 (금고 바닥 첫 열)
        public const int CounterVaultX1 = 27; // 금고 바닥 끝 열
        public const int CounterBackX = 28;   // 금고 뒷벽 열
        public const int CounterChestX = 25;
        public const int CounterMuralX = 5;
        public const int CounterStepRise = 2;
        public const int CounterRise = 4;     // 선반·금고 서는 칸 = 바닥 + 4 (발판 행 = 바닥 + 3)
        public const int CounterInside = 3;   // 금고 안 높이 (문 높이)
        public const int CounterWardMargin = 2;

        // 오른쪽 금고 기준 열을 실제 열로 (왼쪽 금고면 좌우 거울).
        public static int CounterX(bool right, int x) => right ? x : W - 1 - x;

        private static void BuildCounterPuzzle(ChunkData chunk, int[] heights, Random rng)
        {
            int ground = chunk.EntryHeight;
            Flat(heights, ground);
            ApplyHeights(chunk, heights);
            AddCounterPuzzle(chunk, ground, rng);
        }

        private static void AddCounterPuzzle(ChunkData chunk, int ground, Random rng)
        {
            bool right = rng.Next(2) == 0;
            int floorRow = ground + CounterRise - 1;
            int roofRow = ground + CounterRise + CounterInside;
            CounterRow(chunk, right, CounterStepX0, CounterStepX1, ground + CounterStepRise - 1, StageTile.Platform);
            CounterRow(chunk, right, CounterShelfX0, CounterShelfX1, floorRow, StageTile.Platform);
            CounterRow(chunk, right, CounterGateX, CounterBackX, floorRow, StageTile.Solid);  // 금고 바닥 (아래에서 뚫고 오르지 못하게 단단히)
            CounterRow(chunk, right, CounterGateX, CounterBackX, roofRow, StageTile.Solid);   // 지붕 (문 위로 넘지 못하게)
            for (int row = floorRow; row <= roofRow; row++) CounterRow(chunk, right, CounterBackX, CounterBackX, row, StageTile.Solid); // 뒷벽

            var shown = CounterPuzzleRules.PickShown(rng);
            chunk.Features.Add(new ChunkFeature
            {
                Kind = FeatureKind.CounterGate, X = CounterX(right, CounterGateX), Y = ground + CounterRise, Width = 1,
                ElementIndex = shown[0], HasSecondElement = true, SecondElementIndex = shown[1]
            });
            chunk.AddFeature(FeatureKind.PuzzleChest, CounterX(right, CounterChestX), ground + CounterRise);
            chunk.AddFeature(FeatureKind.CounterMural, CounterX(right, CounterMuralX), ground);
            int wardA = CounterX(right, CounterShelfX1 - CounterWardMargin), wardB = CounterX(right, CounterBackX + 1);
            chunk.AddFeature(FeatureKind.BlinkWard, Math.Min(wardA, wardB), 0, Math.Abs(wardB - wardA) + 1);
        }

        // 오른쪽 금고 기준 열 a~b를 실제 열로 바꿔 한 행을 칠한다.
        private static void CounterRow(ChunkData chunk, bool right, int a, int b, int row, StageTile tile)
        {
            int x0 = CounterX(right, a), x1 = CounterX(right, b);
            chunk.SetRow(Math.Min(x0, x1), Math.Max(x0, x1), row, tile);
        }

        // 0 ~ count-1을 섞은 배열 (Fisher-Yates).
        private static int[] Shuffled(Random rng, int count)
        {
            var values = new int[count];
            for (int i = 0; i < count; i++) values[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = values[i];
                values[i] = values[j];
                values[j] = t;
            }
            return values;
        }
    }
}
