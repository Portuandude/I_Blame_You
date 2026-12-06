using System.Collections.Generic;
using System.Linq;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // (파일 이름이 DisplayRulesTests보다 뒤여야 한다: 로컬 mcs 튜플 이름 문제, PuzzleCounterVaultTests 참고)
    // 퍼즐 방 "떠도는 정령" (2026-12-07 가안): 색 없는 정령 셋이 서로 다른 길로 떠다니고, 벽화의 길 모양 색으로 속성을 맞혀 켠다.
    public class PuzzleWispTests
    {
        private const int Ground = 7;

        private static ChunkData Make(int seed, int entry = Ground) =>
            ChunkGenerator.Generate(seed, 3, ChunkKind.WispPuzzle, 0.5f, entry, 0);

        [Test]
        public void ThreeWispsWithDistinctElementsAndPaths()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var chunk = Make(seed);
                var wisps = chunk.Features.Where(f => f.Kind == FeatureKind.Wisp).ToList();
                Assert.AreEqual(WispPuzzleRules.Count, wisps.Count, $"seed {seed}");
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, wisps.Select(w => w.ElementIndex), "불·물·바람 하나씩");
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, wisps.Select(w => w.Direction), "길 모양 셋 다 다름");
                CollectionAssert.AreEquivalent(new[] { Ground, Ground + ChunkGenerator.LanternMidRise, Ground + ChunkGenerator.LanternHighRise },
                    wisps.Select(w => w.Y), "세 높이");
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.WispMural));
                Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.PuzzleChest));
                Assert.IsTrue(StageValidator.Validate(chunk, out string reason), $"seed {seed}: {reason}");
            }
        }

        [Test]
        public void EveryPathCrossesTheShootableBand()
        {
            // 등불과 같은 판정 띠(선 칸 바닥 위 0.1~1.8): 어느 길이든 한 바퀴 안에 그 띠를 지나야 선 자리에서 쏴 맞힐 수 있다.
            foreach (WispPath path in new[] { WispPath.Bob, WispPath.Sway, WispPath.Circle })
            {
                bool crosses = false;
                float lowest = float.MaxValue;
                for (int i = 0; i < 64; i++)
                {
                    var (dx, dy) = WispPuzzleRules.Offset(path, i / 64f);
                    float y = WispPuzzleRules.BaseHeight + dy;
                    lowest = System.Math.Min(lowest, y - WispPuzzleRules.HitSize / 2f);
                    if (y + WispPuzzleRules.HitSize / 2f >= 0.1f && y - WispPuzzleRules.HitSize / 2f <= 1.8f) crosses = true;
                    Assert.That(System.Math.Abs(dx), Is.LessThanOrEqualTo(WispPuzzleRules.SwayAmplitude + 1e-4f));
                }
                Assert.IsTrue(crosses, $"{path}");
                Assert.That(lowest, Is.GreaterThan(-1f), $"{path} 바닥 아래로 깊이 들어가지 않음");
            }
            var (bx, by) = WispPuzzleRules.Offset(WispPath.Bob, 0.25f);
            Assert.AreEqual(0f, bx, 1e-4);
            Assert.AreEqual(WispPuzzleRules.BobAmplitude, by, 1e-4);
            var (sx, sy) = WispPuzzleRules.Offset(WispPath.Sway, 0.25f);
            Assert.AreEqual(WispPuzzleRules.SwayAmplitude, sx, 1e-4);
            Assert.AreEqual(0f, sy, 1e-4);
        }

        [Test]
        public void ReactionRules()
        {
            Assert.AreEqual(WispReaction.Light, WispPuzzleRules.React(1, true, 1, false));
            Assert.AreEqual(WispReaction.ResetAll, WispPuzzleRules.React(0, true, 1, false), "틀린 속성 = 모두 꺼짐");
            Assert.AreEqual(WispReaction.Ignore, WispPuzzleRules.React(WispPuzzleRules.Neutral, true, 1, false), "무 속성은 튕김만");
            Assert.AreEqual(WispReaction.Ignore, WispPuzzleRules.React(1, false, 1, false), "평타");
            Assert.AreEqual(WispReaction.Ignore, WispPuzzleRules.React(0, true, 1, true), "이미 켜진 정령");
        }

        [Test]
        public void LaterStagesMoveFaster()
        {
            Assert.AreEqual(WispPuzzleRules.Period, WispPuzzleRules.PeriodFor(1));
            Assert.AreEqual(WispPuzzleRules.Period, WispPuzzleRules.PeriodFor(2));
            Assert.Less(WispPuzzleRules.PeriodFor(3), WispPuzzleRules.PeriodFor(2));
            Assert.AreEqual(WispPuzzleRules.PeriodFor(3), WispPuzzleRules.PeriodFor(5));
        }

        [Test]
        public void FallbackChunkStillHasThePuzzle()
        {
            var fallback = ChunkGenerator.Fallback(3, ChunkKind.WispPuzzle, 0.5f, Ground);
            Assert.AreEqual(WispPuzzleRules.Count, fallback.Features.Count(f => f.Kind == FeatureKind.Wisp));
            Assert.AreEqual(1, fallback.Features.Count(f => f.Kind == FeatureKind.PuzzleChest));
            Assert.IsTrue(StageValidator.Validate(fallback, out string reason), reason);
        }

        [Test]
        public void WispRoomsAppearInLayoutsAndBuildValid()
        {
            int found = 0;
            for (int seed = 0; seed < 120 && found < 8; seed++)
            {
                var layout = RoomLayout.Generate(seed, 20f * 60f);
                var room = layout.Rooms.Find(r => r.Chunk == ChunkKind.WispPuzzle);
                if (room == null) continue;
                Assert.AreEqual(RoomKind.Puzzle, room.Kind, $"seed {seed}");
                var geometry = RoomShaper.Build(seed, room);
                Assert.IsTrue(geometry.Valid, $"seed {seed}: {geometry.Reason}");
                Assert.AreEqual(WispPuzzleRules.Count, geometry.Chunk.Features.Count(f => f.Kind == FeatureKind.Wisp), $"seed {seed}");
                Assert.IsFalse(geometry.Chunk.Features.Any(f => f.Kind == FeatureKind.Enemy), $"seed {seed}");
                found++;
            }
            Assert.AreEqual(8, found);
        }

        [Test]
        public void FeatureTestStageHasWispRoom()
        {
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.WispPuzzle, stage.Chunks[FeatureTestStage.WispArea].Kind);
            Assert.AreEqual("떠도는 정령 방", FeatureTestStage.Names[FeatureTestStage.WispArea]);
            Assert.AreEqual(WispPuzzleRules.Count, stage.Chunks[FeatureTestStage.WispArea].Features.Count(f => f.Kind == FeatureKind.Wisp));
        }
    }
}
