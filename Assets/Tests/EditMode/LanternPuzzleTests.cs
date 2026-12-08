using System.Collections.Generic;
using System.Linq;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 퍼즐 방 "등불 순서" 지형 (Docs/PuzzleRoomDesign.md 3절): 높이가 다른 등불 셋(속성·순번 모두 다름) + 계단 발판 + 벽화 + 상자 자리.
    public class LanternPuzzleTests
    {
        private static ChunkData Make(int seed, int entry = 7) =>
            ChunkGenerator.Generate(seed, 3, ChunkKind.LanternPuzzle, 0.5f, entry, 0);

        [Test]
        public void HasThreeLanternsWithDistinctElementsOrdersAndHeights()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var chunk = Make(seed);
                string at = $"seed {seed}";
                var lanterns = chunk.Features.Where(f => f.Kind == FeatureKind.Lantern).ToList();
                Assert.AreEqual(ChunkGenerator.LanternCount, lanterns.Count, at);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lanterns.Select(l => l.ElementIndex), at);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lanterns.Select(l => l.Direction), at);
                CollectionAssert.AreEquivalent(new[] { 7, 7 + ChunkGenerator.LanternMidRise, 7 + ChunkGenerator.LanternHighRise },
                    lanterns.Select(l => l.Y), at);
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.LanternMural), at);
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.PuzzleChest), at);
                Assert.IsFalse(chunk.Features.Any(f => f.Kind == FeatureKind.Enemy), at);
            }
        }

        // 섞기가 실제로 섞는지: 60시드에서 켜는 순서 6가지가 모두 나온다.
        [Test]
        public void OrdersVaryAcrossSeeds()
        {
            var orders = Enumerable.Range(0, 60).Select(seed => string.Join(",",
                Make(seed).Features.Where(f => f.Kind == FeatureKind.Lantern).OrderBy(f => f.Y).Select(f => f.Direction))).Distinct().Count();
            Assert.AreEqual(6, orders);
        }

        // 등불마다 그 높이에 설 수 있다 (쏘려면 같은 높이에 서야 한다). 방은 지나갈 수 있다 (등불·발판이 길을 막지 않는다).
        [Test]
        public void EveryLanternStandIsReachableAndRoomPasses()
        {
            foreach (int entry in new[] { ChunkGenerator.MinGround, 7, ChunkGenerator.MaxGround })
            {
                var chunk = Make(11, entry);
                Assert.IsTrue(StageValidator.Validate(chunk, out string reason), $"entry {entry}: {reason}");
                foreach (var l in chunk.Features.Where(f => f.Kind == FeatureKind.Lantern))
                {
                    Assert.IsTrue(chunk.IsSolid(l.X, l.Y - 1) || chunk.Get(l.X, l.Y - 1) == StageTile.Platform, $"entry {entry} lantern at {l.X},{l.Y}");
                    Assert.AreEqual(StageTile.Empty, chunk.Get(l.X, l.Y), $"entry {entry} lantern body {l.X},{l.Y}");
                    Assert.AreEqual(StageTile.Empty, chunk.Get(l.X, l.Y + 1), $"entry {entry} lantern body {l.X},{l.Y + 1}");
                }
            }
        }

        [Test]
        public void FallbackKeepsThePuzzle()
        {
            var chunk = ChunkGenerator.Fallback(3, ChunkKind.LanternPuzzle, 0.5f, 7);
            Assert.AreEqual(ChunkGenerator.LanternCount, chunk.Features.Count(f => f.Kind == FeatureKind.Lantern));
            Assert.IsTrue(StageValidator.Validate(chunk, out string reason), reason);
        }

        [Test]
        public void FeatureTestMapHasLanternRoom()
        {
            var stage = FeatureTestStage.Build();
            var chunk = stage.Chunks[FeatureTestStage.LanternArea];
            Assert.AreEqual(ChunkKind.LanternPuzzle, chunk.Kind);
            Assert.AreEqual(ChunkGenerator.LanternCount, chunk.Features.Count(f => f.Kind == FeatureKind.Lantern));
            Assert.AreEqual("등불 순서 방", FeatureTestStage.Names[FeatureTestStage.LanternArea]);
        }
    
        // 거울 룬: 바닥 등불 셋(왼쪽·가운데·오른쪽, 속성·순번 모두 다름) + 거울 + 상자 자리. 방은 지나갈 수 있다.
        [Test]
        public void MirrorPuzzleHasFloorLanternsAndMirror()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var chunk = ChunkGenerator.Generate(seed, 3, ChunkKind.MirrorPuzzle, 0.5f, 7, 0);
                string at = $"seed {seed}";
                var lanterns = chunk.Features.Where(f => f.Kind == FeatureKind.Lantern).ToList();
                Assert.AreEqual(ChunkGenerator.LanternCount, lanterns.Count, at);
                Assert.IsTrue(lanterns.All(l => l.Y == 7), at);
                CollectionAssert.AreEquivalent(new[] { ChunkGenerator.MirrorLeftX, ChunkGenerator.MirrorCenterX, ChunkGenerator.MirrorRightX }, lanterns.Select(l => l.X), at);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lanterns.Select(l => l.ElementIndex), at);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lanterns.Select(l => l.Direction), at);
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.MirrorMural), at);
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.PuzzleChest), at);
                Assert.IsTrue(StageValidator.Validate(chunk, out string reason), $"{at}: {reason}");
            }
            var fallback = ChunkGenerator.Fallback(3, ChunkKind.MirrorPuzzle, 0.5f, 7);
            Assert.AreEqual(ChunkGenerator.LanternCount, fallback.Features.Count(f => f.Kind == FeatureKind.Lantern));
        }

        // 둘째 퍼즐 방은 시드에 따라 등불 순서·거울 룬이 번갈아 나온다.
        [Test]
        public void BothDeductionPuzzlesAppearAcrossSeeds()
        {
            Assert.AreEqual(ChunkKind.LanternPuzzle, RoomLayout.DeductionPuzzle(0));
            Assert.AreEqual(ChunkKind.MirrorPuzzle, RoomLayout.DeductionPuzzle(1));
            Assert.AreEqual(RoomKind.Puzzle, RoomLayout.KindOf(ChunkKind.MirrorPuzzle));
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.MirrorPuzzle, stage.Chunks[FeatureTestStage.MirrorArea].Kind);
            Assert.AreEqual("거울 룬 방", FeatureTestStage.Names[FeatureTestStage.MirrorArea]);
        }
    
        // 첫 퍼즐 방 (2026-12-06, 이중 스위치 자리를 대신): 둘째와 다른 추리 퍼즐, 시드에 따라 나머지 둘이 모두 나온다.
        [Test]
        public void FirstPuzzleDiffersFromSecondAndVaries()
        {
            var seen = new HashSet<ChunkKind>();
            for (int seed = -60; seed < 300; seed++)
            {
                var first = RoomLayout.FirstPuzzle(seed);
                CollectionAssert.Contains(RoomLayout.SecondPuzzles, first, $"seed {seed}");
                Assert.AreNotEqual(RoomLayout.DeductionPuzzle(seed), first, $"seed {seed}");
                seen.Add(first);
            }
            Assert.AreEqual(RoomLayout.SecondPuzzles.Length, seen.Count, "모든 추리 퍼즐이 첫 퍼즐로도 나온다");
            for (int k = 0; k < RoomLayout.SecondPuzzles.Length; k++)
            {
                var pairs = new HashSet<ChunkKind>();
                for (int seed = 0; seed < 300; seed++)
                    if (RoomLayout.DeductionPuzzle(seed) == RoomLayout.SecondPuzzles[k]) pairs.Add(RoomLayout.FirstPuzzle(seed));
                Assert.AreEqual(RoomLayout.SecondPuzzles.Length - 1, pairs.Count, $"둘째가 {RoomLayout.SecondPuzzles[k]}일 때 첫째는 나머지 모두");
            }
        }

        [Test]
        // 방어막 다리 방은 방어막과 함께 빠졌다 (2026-11-16). 바람 상자(2026-11-22)·상성 금고(2026-12-06)·떠도는 정령(2026-12-07)이 더해졌다:
        // 숨은 발판(2026-12-08)·메아리 종(2026-12-08 20:22)도 더해져 둘째 퍼즐은 일곱 중 하나 (시드 % 7)
        public void SecondPuzzleCyclesThroughSevenKinds()
        {
            Assert.AreEqual(ChunkKind.WindBoxPuzzle, RoomLayout.DeductionPuzzle(2));
            Assert.AreEqual(ChunkKind.CounterPuzzle, RoomLayout.DeductionPuzzle(3));
            Assert.AreEqual(ChunkKind.WispPuzzle, RoomLayout.DeductionPuzzle(4));
            Assert.AreEqual(ChunkKind.ShadowStepPuzzle, RoomLayout.DeductionPuzzle(5));
            Assert.AreEqual(ChunkKind.EchoBellPuzzle, RoomLayout.DeductionPuzzle(6));
            Assert.AreEqual(ChunkKind.LanternPuzzle, RoomLayout.DeductionPuzzle(7));
            Assert.AreEqual(ChunkKind.EchoBellPuzzle, RoomLayout.DeductionPuzzle(-1));
            Assert.AreEqual(ChunkKind.ShadowStepPuzzle, RoomLayout.DeductionPuzzle(-2));
            for (int seed = 0; seed < 20; seed++)
                CollectionAssert.Contains(RoomLayout.SecondPuzzles, RoomLayout.DeductionPuzzle(seed));
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.Rest, stage.Chunks[FeatureTestStage.TowerArea].Kind);
            Assert.AreEqual("버섯 탑 방", FeatureTestStage.Names[FeatureTestStage.TowerArea]);
            Assert.AreEqual(FeatureTestStage.Order.Length, FeatureTestStage.Names.Length);
        }
    }
}
