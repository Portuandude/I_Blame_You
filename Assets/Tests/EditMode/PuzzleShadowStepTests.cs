using System.Linq;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // (파일 이름이 DisplayRulesTests보다 뒤여야 한다: 로컬 mcs 튜플 이름 문제, PuzzleCounterVaultTests 참고)
    // 퍼즐 방 "숨은 발판" (2026-12-08 가안): 마법이 비추면 드러나는 숨은 계단 발판 셋으로 높은 선반에 오른다.
    public class PuzzleShadowStepTests
    {
        private const int Ground = 7;

        private static ChunkData Make(int seed, int entry = Ground) =>
            ChunkGenerator.Generate(seed, 3, ChunkKind.ShadowStepPuzzle, 0.5f, entry, 0);

        [Test]
        public void StairsClimbToTheLedge()
        {
            bool sawLeft = false, sawRight = false;
            for (int seed = 0; seed < 60; seed++)
            {
                var chunk = Make(seed);
                var steps = chunk.Features.Where(f => f.Kind == FeatureKind.ShadowStep).OrderBy(f => f.Y).ToList();
                Assert.AreEqual(ShadowStepRules.StepCount, steps.Count, $"seed {seed}");
                var ledge = chunk.Features.Single(f => f.Kind == FeatureKind.ShadowLedge);
                Assert.AreEqual(Ground + ShadowStepRules.LedgeRise, ledge.Y);
                bool right = ledge.X > ChunkData.Width / 2;
                if (right) sawRight = true; else sawLeft = true;

                // 선반은 지형 한쪽 발판 (서는 칸 아래 줄)
                for (int x = ledge.X; x < ledge.X + ledge.Width; x++)
                    Assert.AreEqual(StageTile.Platform, chunk.Get(x, ledge.Y - 1), $"seed {seed} ledge x {x}");

                // 계단: 바닥 → 발판마다 +2 → 선반 +2. 이웃한 둘 사이 가로 틈은 2칸 이하 (걷기 점프로 닿는다)
                int prevRow = Ground, prevX0 = -100, prevX1 = 100;
                for (int i = 0; i < steps.Count; i++)
                {
                    var s = steps[i];
                    Assert.AreEqual(ShadowStepRules.StepRise, s.Y - prevRow, $"seed {seed} step {i}");
                    Assert.AreEqual(ShadowStepRules.StepWidth, s.Width);
                    Assert.That(s.X, Is.InRange(2, ChunkData.Width - 3 - s.Width));
                    if (i > 0) Assert.That(Gap(prevX0, prevX1, s.X, s.X + s.Width - 1), Is.LessThanOrEqualTo(2), $"seed {seed} step {i}");
                    prevRow = s.Y; prevX0 = s.X; prevX1 = s.X + s.Width - 1;
                }
                Assert.AreEqual(ShadowStepRules.StepRise, ledge.Y - prevRow);
                Assert.That(Gap(prevX0, prevX1, ledge.X, ledge.X + ledge.Width - 1), Is.LessThanOrEqualTo(2), $"seed {seed} last → ledge");
                Assert.That(ledge.Y + 3, Is.LessThan(ChunkData.Height), "선반 위 머리 공간");

                // 마력 안개가 마지막 발판과 선반을 덮는다 (순간이동·대시로 못 오름)
                var ward = chunk.Features.Single(f => f.Kind == FeatureKind.BlinkWard);
                Assert.LessOrEqual(ward.X, System.Math.Min(prevX0, ledge.X));
                Assert.GreaterOrEqual(ward.X + ward.Width - 1, System.Math.Max(prevX1, ledge.X + ledge.Width - 1));

                // 상자·장비(오른쪽 1.6칸)가 선반 위
                var chest = chunk.Features.Single(f => f.Kind == FeatureKind.PuzzleChest);
                Assert.AreEqual(ledge.Y, chest.Y);
                Assert.That(chest.X, Is.InRange(ledge.X, ledge.X + ledge.Width - 3));
                Assert.IsTrue(StageValidator.Validate(chunk, out string reason), $"seed {seed}: {reason}");
            }
            Assert.IsTrue(sawLeft && sawRight, "선반은 양쪽 다 나온다");
        }

        private static int Gap(int a0, int a1, int b0, int b1) => b0 > a1 ? b0 - a1 - 1 : a0 > b1 ? a0 - b1 - 1 : 0;

        [Test]
        public void RevealFadesAndStandingKeepsFaint()
        {
            Assert.AreEqual(1f, ShadowStepRules.Alpha(0f, 2.5f, false));
            Assert.AreEqual(ShadowStepRules.HiddenAlpha, ShadowStepRules.Alpha(10f, 2.5f, false));
            Assert.AreEqual(ShadowStepRules.HiddenAlpha, ShadowStepRules.Alpha(-1f, 2.5f, false));
            float fading = ShadowStepRules.Alpha(2.5f - ShadowStepRules.FadeSeconds / 2f, 2.5f, false);
            Assert.That(fading, Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(ShadowStepRules.StandAlpha, ShadowStepRules.Alpha(10f, 2.5f, true));
            Assert.Greater(ShadowStepRules.RadiusFor(true), ShadowStepRules.RadiusFor(false));
            Assert.Greater(ShadowStepRules.SecondsFor(true), ShadowStepRules.SecondsFor(false));
        }

        [Test]
        public void FallbackChunkStillHasThePuzzle()
        {
            var fallback = ChunkGenerator.Fallback(3, ChunkKind.ShadowStepPuzzle, 0.5f, Ground);
            Assert.AreEqual(ShadowStepRules.StepCount, fallback.Features.Count(f => f.Kind == FeatureKind.ShadowStep));
            Assert.AreEqual(1, fallback.Features.Count(f => f.Kind == FeatureKind.PuzzleChest));
            Assert.IsTrue(StageValidator.Validate(fallback, out string reason), reason);
        }

        [Test]
        public void ShadowRoomsAppearInLayoutsAndBuildValid()
        {
            int found = 0;
            for (int seed = 0; seed < 160 && found < 8; seed++)
            {
                var layout = RoomLayout.Generate(seed, 20f * 60f);
                var room = layout.Rooms.Find(r => r.Chunk == ChunkKind.ShadowStepPuzzle);
                if (room == null) continue;
                Assert.AreEqual(RoomKind.Puzzle, room.Kind, $"seed {seed}");
                var geometry = RoomShaper.Build(seed, room);
                Assert.IsTrue(geometry.Valid, $"seed {seed}: {geometry.Reason}");
                var chunk = geometry.Chunk;
                Assert.AreEqual(ShadowStepRules.StepCount, chunk.Features.Count(f => f.Kind == FeatureKind.ShadowStep), $"seed {seed}");
                Assert.IsFalse(chunk.Features.Any(f => f.Kind == FeatureKind.Enemy), $"seed {seed}");
                var ledge = chunk.Features.Single(f => f.Kind == FeatureKind.ShadowLedge);
                for (int x = ledge.X; x < ledge.X + ledge.Width; x++)
                {
                    Assert.AreEqual(StageTile.Platform, chunk.Get(x, ledge.Y - 1), $"seed {seed}: 선반이 방 모양 다듬기에 지워지지 않음");
                    for (int y = ledge.Y; y < ledge.Y + 3; y++) Assert.IsFalse(chunk.IsSolid(x, y), $"seed {seed}: 선반 위가 막힘");
                }
                foreach (var s in chunk.Features.Where(f => f.Kind == FeatureKind.ShadowStep))
                    for (int x = s.X; x < s.X + s.Width; x++)
                        for (int y = s.Y; y < s.Y + 2; y++) Assert.IsFalse(chunk.IsSolid(x, y), $"seed {seed}: 발판 위가 막힘");
                found++;
            }
            Assert.AreEqual(8, found);
        }

        [Test]
        public void FeatureTestStageHasShadowRoom()
        {
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.ShadowStepPuzzle, stage.Chunks[FeatureTestStage.ShadowArea].Kind);
            Assert.AreEqual("숨은 발판 방", FeatureTestStage.Names[FeatureTestStage.ShadowArea]);
        }
    }
}
