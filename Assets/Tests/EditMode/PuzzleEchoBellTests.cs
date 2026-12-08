using System;
using System.Linq;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 퍼즐 방 "메아리 종" (2026-12-08 가안, Chunks/EchoBellRules): 가락 규칙, 치기 판정, 지형·방 배치.
    public class PuzzleEchoBellTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void MelodyMixesBothPlayersWithoutRepeats()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var melody = EchoBellRules.Melody(new Random(seed));
                Assert.AreEqual(EchoBellRules.Length, melody.Length);
                Assert.IsTrue(melody.Any(b => EchoBellRules.Requires(b) == CrystalHit.Melee), $"seed {seed}: 베기 종");
                Assert.IsTrue(melody.Any(b => EchoBellRules.Requires(b) == CrystalHit.Magic), $"seed {seed}: 마법 종");
                for (int i = 1; i < melody.Length; i++) Assert.AreNotEqual(melody[i - 1], melody[i], $"seed {seed}");
                foreach (int b in melody) Assert.That(b, Is.InRange(0, EchoBellRules.BellCount - 1));
            }
        }

        [Test]
        public void RingingInOrderSolvesAndWrongKindIsIgnored()
        {
            var seq = new EchoSequence(new[] { 0, 2, 1, 3 });
            Assert.AreEqual(EchoRing.Ignored, seq.Ring(0, CrystalHit.Magic), "베기 종을 마법으로");
            Assert.AreEqual(0, seq.Progress);
            Assert.AreEqual(EchoRing.Advanced, seq.Ring(0, CrystalHit.Melee));
            Assert.AreEqual(EchoRing.Ignored, seq.Ring(2, CrystalHit.Melee), "마법 종을 베기로");
            Assert.AreEqual(1, seq.Progress);
            Assert.AreEqual(EchoRing.Advanced, seq.Ring(2, CrystalHit.Magic));
            Assert.AreEqual(EchoRing.Advanced, seq.Ring(1, CrystalHit.Melee));
            Assert.AreEqual(EchoRing.Solved, seq.Ring(3, CrystalHit.Magic));
            Assert.IsTrue(seq.Solved);
            Assert.AreEqual(EchoRing.Ignored, seq.Ring(0, CrystalHit.Melee));
        }

        [Test]
        public void MarkedSolvedIgnoresRings()
        {
            var seq = new EchoSequence(new[] { 0, 2 });
            seq.MarkSolved();
            Assert.IsTrue(seq.Solved);
            Assert.AreEqual(EchoRing.Ignored, seq.Ring(0, CrystalHit.Melee));
        }

        [Test]
        public void WrongBellRestarts()
        {
            var seq = new EchoSequence(new[] { 0, 2, 1, 3 });
            seq.Ring(0, CrystalHit.Melee);
            seq.Ring(2, CrystalHit.Magic);
            Assert.AreEqual(EchoRing.Wrong, seq.Ring(0, CrystalHit.Melee));
            Assert.AreEqual(0, seq.Progress);
            Assert.AreEqual(EchoRing.Advanced, seq.Ring(0, CrystalHit.Melee));
        }

        [Test]
        public void ChunkHasBellsMelodyMuralChestAndBuildsValid()
        {
            var chunk = ChunkGenerator.Generate(5, 3, ChunkKind.EchoBellPuzzle, 0.5f, 8, 0)
                ?? ChunkGenerator.Fallback(3, ChunkKind.EchoBellPuzzle, 0.5f, 8);
            Assert.AreEqual(EchoBellRules.BellCount, chunk.Features.Count(f => f.Kind == FeatureKind.EchoBell));
            Assert.AreEqual(EchoBellRules.Length, chunk.Features.Count(f => f.Kind == FeatureKind.EchoNote));
            Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.EchoMural));
            Assert.AreEqual(1, chunk.Features.Count(f => f.Kind == FeatureKind.PuzzleChest));
            Assert.IsFalse(chunk.Features.Any(f => f.Kind == FeatureKind.Enemy));
            var fallback = ChunkGenerator.Fallback(3, ChunkKind.EchoBellPuzzle, 0.5f, 8);
            Assert.AreEqual(EchoBellRules.BellCount, fallback.Features.Count(f => f.Kind == FeatureKind.EchoBell), "대체 청크에도 종");
        }

        [Test]
        public void EchoRoomsAppearInLayoutsAndBuildValid()
        {
            int found = 0;
            for (int seed = 0; seed < 200 && found < 8; seed++)
            {
                var layout = RoomLayout.Generate(seed, 20f * 60f);
                var room = layout.Rooms.Find(r => r.Chunk == ChunkKind.EchoBellPuzzle);
                if (room == null) continue;
                Assert.AreEqual(RoomKind.Puzzle, room.Kind, $"seed {seed}");
                var geometry = RoomShaper.Build(seed, room);
                Assert.IsTrue(geometry.Valid, $"seed {seed}: {geometry.Reason}");
                Assert.AreEqual(EchoBellRules.BellCount, geometry.Chunk.Features.Count(f => f.Kind == FeatureKind.EchoBell), $"seed {seed}");
                found++;
            }
            Assert.AreEqual(8, found);
        }

        [Test]
        public void DraftOffRemovesEchoRooms()
        {
            DraftFeatures.Set(DraftFeature.EchoBellPuzzle, false);
            for (int seed = -20; seed < 100; seed++)
            {
                Assert.AreNotEqual(ChunkKind.EchoBellPuzzle, RoomLayout.DeductionPuzzle(seed));
                Assert.AreNotEqual(ChunkKind.EchoBellPuzzle, RoomLayout.FirstPuzzle(seed));
            }
        }

        [Test]
        public void FeatureTestStageHasEchoRoom()
        {
            var stage = FeatureTestStage.Build();
            Assert.AreEqual(ChunkKind.EchoBellPuzzle, stage.Chunks[FeatureTestStage.EchoArea].Kind);
            Assert.AreEqual("메아리 종 방", FeatureTestStage.Names[FeatureTestStage.EchoArea]);
        }
    }
}
