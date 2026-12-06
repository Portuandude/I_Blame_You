using System.Collections.Generic;
using System.Linq;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // (파일 이름이 DisplayRulesTests보다 뒤여야 한다: 로컬 mcs가 RoomShaper의 이름 없는 (int, int)를 먼저 보면 DisplayRules 튜플 이름을 잃는다)
    // 퍼즐 방 "상성 금고" (2026-12-06, Docs/PuzzleRoomDesign.md 2절 5번): 선반 위 금고 + 봉인문(보이는 속성을 이기는 마법으로 열림) + 상성 고리 벽화.
    public class PuzzleCounterVaultTests
    {
        private const int Ground = 7;

        private static ChunkData Make(int seed, int entry = Ground) =>
            ChunkGenerator.Generate(seed, 3, ChunkKind.CounterPuzzle, 0.5f, entry, 0);

        // 규칙은 확정 상성(ElementAffinity)과 같다: Counter(x)는 x를 이긴다.
        [Test]
        public void CounterMatchesElementAffinity()
        {
            for (int e = 0; e <= 4; e++)
                Assert.AreEqual((Element)e, ElementAffinity.Beats((Element)CounterPuzzleRules.Counter(e)), $"{(Element)e}");
            Assert.AreEqual(0, (int)Element.Fire);
            Assert.AreEqual(1, (int)Element.Water);
            Assert.AreEqual(2, (int)Element.Wind);
            Assert.AreEqual(3, (int)Element.Earth);
            Assert.AreEqual(4, (int)Element.Neutral);
        }

        // 봉인문은 투사체 마법(불·물·바람)으로만 맞으므로 여는 속성은 늘 그 셋 중 하나. 보이는 두 속성은 서로 다르다.
        [Test]
        public void ShownElementsAreOpenableByProjectiles()
        {
            var seen = new HashSet<int>();
            var rng = new System.Random(5);
            for (int i = 0; i < 500; i++)
            {
                var shown = CounterPuzzleRules.PickShown(rng);
                Assert.AreEqual(CounterPuzzleRules.Steps, shown.Length);
                Assert.AreNotEqual(shown[0], shown[1]);
                foreach (int s in shown)
                {
                    seen.Add(s);
                    int open = CounterPuzzleRules.Counter(s);
                    Assert.That(open, Is.InRange(0, ChunkGenerator.GateElementCount - 1), $"{(Element)s} → {(Element)open}");
                    Assert.AreNotEqual(s, open, "같은 색으로는 열리지 않는다");
                }
            }
            CollectionAssert.AreEquivalent(CounterPuzzleRules.ShownPool, seen);
        }

        [Test]
        public void RingFollowsAffinityClockwise()
        {
            var ring = CounterPuzzleRules.Ring;
            Assert.AreEqual(5, ring.Distinct().Count());
            for (int i = 0; i < ring.Length; i++)
                Assert.AreEqual((Element)ring[(i + 1) % ring.Length], ElementAffinity.Beats((Element)ring[i]), $"slot {i}");
        }

        [Test]
        public void VaultShelfGateAndChestAreBuilt()
        {
            bool sawLeft = false, sawRight = false;
            for (int seed = 0; seed < 80; seed++)
            {
                var chunk = Make(seed);
                string at = $"seed {seed}";
                Assert.IsTrue(StageValidator.Validate(chunk, out string reason), $"{at}: {reason}");
                Assert.IsFalse(chunk.Features.Any(f => f.Kind == FeatureKind.Enemy), at);

                var gate = chunk.Features.Single(f => f.Kind == FeatureKind.CounterGate);
                bool right = gate.X == ChunkGenerator.CounterX(true, ChunkGenerator.CounterGateX);
                Assert.IsTrue(right || gate.X == ChunkGenerator.CounterX(false, ChunkGenerator.CounterGateX), at);
                if (right) sawRight = true; else sawLeft = true;

                // 문: 선반 위에 서고 지붕까지 CounterInside칸. 보이는 두 속성은 서로 다름
                Assert.AreEqual(Ground + ChunkGenerator.CounterRise, gate.Y, at);
                Assert.AreEqual(ChunkGenerator.CounterInside, chunk.GateHeight(gate.X, gate.Y), at);
                Assert.IsTrue(gate.HasSecondElement, at);
                Assert.AreNotEqual(gate.ElementIndex, gate.SecondElementIndex, at);
                CollectionAssert.Contains(CounterPuzzleRules.ShownPool, gate.ElementIndex, at);
                CollectionAssert.Contains(CounterPuzzleRules.ShownPool, gate.SecondElementIndex, at);

                // 금고: 바닥·지붕 단단, 뒷벽, 안은 빈 칸. 상자 자리는 문과 뒷벽 사이
                int floor = Ground + ChunkGenerator.CounterRise - 1, roof = Ground + ChunkGenerator.CounterRise + ChunkGenerator.CounterInside;
                for (int x = ChunkGenerator.CounterGateX; x <= ChunkGenerator.CounterBackX; x++)
                {
                    Assert.AreEqual(StageTile.Solid, chunk.Get(ChunkGenerator.CounterX(right, x), floor), $"{at} floor {x}");
                    Assert.AreEqual(StageTile.Solid, chunk.Get(ChunkGenerator.CounterX(right, x), roof), $"{at} roof {x}");
                }
                for (int y = floor; y <= roof; y++) Assert.AreEqual(StageTile.Solid, chunk.Get(ChunkGenerator.CounterX(right, ChunkGenerator.CounterBackX), y), $"{at} back {y}");
                for (int x = ChunkGenerator.CounterGateX; x < ChunkGenerator.CounterBackX; x++)
                    for (int y = floor + 1; y < roof; y++)
                        Assert.AreEqual(StageTile.Empty, chunk.Get(ChunkGenerator.CounterX(right, x), y), $"{at} inside {x},{y}");
                var chest = chunk.Features.Single(f => f.Kind == FeatureKind.PuzzleChest);
                Assert.AreEqual(Ground + ChunkGenerator.CounterRise, chest.Y, at);
                Assert.That(right ? chest.X : -chest.X, Is.GreaterThan(right ? gate.X : -gate.X), $"{at}: 상자는 문 안쪽");
                Assert.That(right ? chest.X : -chest.X, Is.LessThan(right ? ChunkGenerator.CounterX(right, ChunkGenerator.CounterBackX) : -ChunkGenerator.CounterX(right, ChunkGenerator.CounterBackX)), at);

                // 계단: 바닥 → 계단 발판(+2) → 선반(+4). 한 번에 2칸씩만 오른다 (걷기 점프 약 2.45칸)
                for (int x = ChunkGenerator.CounterStepX0; x <= ChunkGenerator.CounterStepX1; x++)
                    Assert.AreEqual(StageTile.Platform, chunk.Get(ChunkGenerator.CounterX(right, x), Ground + ChunkGenerator.CounterStepRise - 1), $"{at} step {x}");
                for (int x = ChunkGenerator.CounterShelfX0; x <= ChunkGenerator.CounterShelfX1; x++)
                    Assert.AreEqual(StageTile.Platform, chunk.Get(ChunkGenerator.CounterX(right, x), floor), $"{at} shelf {x}");
                Assert.LessOrEqual(ChunkGenerator.CounterRise - ChunkGenerator.CounterStepRise, 2);
                Assert.LessOrEqual(ChunkGenerator.CounterStepRise, 2);

                // 금고 밑은 걸어서 지나간다 (바닥 위 세 칸 비어 있음)
                for (int x = ChunkGenerator.CounterShelfX0; x <= ChunkGenerator.CounterBackX; x++)
                    for (int y = Ground; y < floor; y++)
                        Assert.AreEqual(StageTile.Empty, chunk.Get(ChunkGenerator.CounterX(right, x), y), $"{at} under {x},{y}");

                // 마력 안개가 문과 금고를 덮는다 (순간이동으로 문을 건너뛰지 못하게)
                var ward = chunk.Features.Single(f => f.Kind == FeatureKind.BlinkWard);
                Assert.That(gate.X, Is.InRange(ward.X, ward.X + ward.Width - 1), at);
                Assert.That(ChunkGenerator.CounterX(right, ChunkGenerator.CounterBackX), Is.InRange(ward.X, ward.X + ward.Width - 1), at);

                // 벽화는 금고 반대쪽 바닥
                var mural = chunk.Features.Single(f => f.Kind == FeatureKind.CounterMural);
                Assert.AreEqual(Ground, mural.Y, at);
                Assert.AreEqual(ChunkGenerator.CounterX(right, ChunkGenerator.CounterMuralX), mural.X, at);
            }
            Assert.IsTrue(sawLeft && sawRight, "금고가 왼쪽·오른쪽 모두 나온다");
        }

        [Test]
        public void FallbackChunkStillHasThePuzzle()
        {
            var fallback = ChunkGenerator.Fallback(3, ChunkKind.CounterPuzzle, 0.5f, Ground);
            Assert.AreEqual(1, fallback.Features.Count(f => f.Kind == FeatureKind.CounterGate));
            Assert.AreEqual(1, fallback.Features.Count(f => f.Kind == FeatureKind.PuzzleChest));
            Assert.IsTrue(StageValidator.Validate(fallback, out string reason), reason);
        }

        [Test]
        public void CounterRoomsAppearInLayoutsAndBuildValid()
        {
            int found = 0;
            for (int seed = 0; seed < 80 && found < 8; seed++)
            {
                var layout = RoomLayout.Generate(seed, 20f * 60f);
                var room = layout.Rooms.Find(r => r.Chunk == ChunkKind.CounterPuzzle);
                if (room == null) continue;
                Assert.AreEqual(RoomKind.Puzzle, room.Kind, $"seed {seed}");
                var geometry = RoomShaper.Build(seed, room);
                Assert.IsTrue(geometry.Valid, $"seed {seed}: {geometry.Reason}");
                Assert.AreEqual(1, geometry.Chunk.Features.Count(f => f.Kind == FeatureKind.CounterGate), $"seed {seed}");
                Assert.IsFalse(geometry.Chunk.Features.Any(f => f.Kind == FeatureKind.Enemy), $"seed {seed}");
                found++;
            }
            Assert.AreEqual(8, found);
        }

        [Test]
        public void FeatureTestStageHasCounterRoom()
        {
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.CounterPuzzle, stage.Chunks[FeatureTestStage.CounterArea].Kind);
            Assert.AreEqual("상성 금고 방", FeatureTestStage.Names[FeatureTestStage.CounterArea]);
            Assert.AreEqual(1, stage.Chunks[FeatureTestStage.CounterArea].Features.Count(f => f.Kind == FeatureKind.CounterGate));
        }
    }
}
