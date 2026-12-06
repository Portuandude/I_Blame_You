using System.Collections.Generic;
using System.Threading.Tasks;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 씬 나누기 (I5): 쉼터에서 다음 스테이지를 다른 스레드로 미리 만들어도 BuildWorld가 직접 만든 것과 똑같아야 한다.
    public class StagePrebuildTests
    {
        private static void AssertSame(StagePrebuild a, StagePrebuild b)
        {
            Assert.AreEqual(a.Layout.Rooms.Count, b.Layout.Rooms.Count);
            Assert.AreEqual(a.Layout.MidBoss, b.Layout.MidBoss);
            Assert.AreEqual(a.Invalid, b.Invalid);
            for (int i = 0; i < a.Layout.Rooms.Count; i++)
            {
                var ra = a.Layout.Rooms[i];
                var rb = b.Layout.Rooms[i];
                Assert.AreEqual(ra.X, rb.X);
                Assert.AreEqual(ra.Y, rb.Y);
                Assert.AreEqual(ra.Kind, rb.Kind);
                Assert.AreEqual(ra.Doors, rb.Doors);
                var ga = a.Geometries[i];
                var gb = b.Geometries[i];
                Assert.AreEqual(ga.Valid, gb.Valid);
                Assert.AreEqual(ga.Chunk.Tiles.GetLength(0), gb.Chunk.Tiles.GetLength(0));
                for (int x = 0; x < ga.Chunk.Tiles.GetLength(0); x++)
                    for (int y = 0; y < ga.Chunk.Tiles.GetLength(1); y++)
                        Assert.AreEqual(ga.Chunk.Tiles[x, y], gb.Chunk.Tiles[x, y], $"방 {i} ({x},{y})");
                Assert.AreEqual(ga.Chunk.Features.Count, gb.Chunk.Features.Count);
            }
        }

        [Test]
        public void SameAsDirectBuild()
        {
            for (int stage = 1; stage <= 5; stage++)
            {
                int seed = RunFlowRule.StageSeed(4242, stage);
                var prebuilt = StagePrebuild.Build(seed, 1200f, stage);
                var layout = RoomLayout.Generate(seed, 1200f, stage);
                Assert.AreEqual(layout.Rooms.Count, prebuilt.Layout.Rooms.Count);
                Assert.AreEqual(layout.Rooms.Count, prebuilt.Geometries.Count);
                for (int i = 0; i < layout.Rooms.Count; i++)
                {
                    var direct = RoomShaper.Build(seed, layout.Rooms[i]);
                    Assert.AreEqual(direct.Valid, prebuilt.Geometries[i].Valid);
                    Assert.AreEqual(direct.Chunk.Tiles.GetLength(0), prebuilt.Geometries[i].Chunk.Tiles.GetLength(0));
                }
            }
        }

        [Test]
        public void ParallelThreadsGiveSameResult()
        {
            // 여러 스레드에서 동시에 만들어도 (정적 상태 없음) 한 스레드에서 차례로 만든 것과 같다
            var seeds = new[] { 11, 2027, 90001, 777777, 31337, 424242 };
            var sequential = new List<StagePrebuild>();
            foreach (var seed in seeds) sequential.Add(StagePrebuild.Build(seed, 1200f, 1 + seed % 5));
            var tasks = new List<Task<StagePrebuild>>();
            foreach (var seed in seeds)
            {
                int s = seed;
                tasks.Add(Task.Run(() => StagePrebuild.Build(s, 1200f, 1 + s % 5)));
            }
            Task.WaitAll(tasks.ToArray());
            for (int i = 0; i < seeds.Length; i++) AssertSame(sequential[i], tasks[i].Result);
        }

        [Test]
        public void MatchesOnlySameKey()
        {
            var prebuilt = StagePrebuild.Build(500, 1200f, 3);
            Assert.IsTrue(prebuilt.Matches(500, 1200f, 3));
            Assert.IsFalse(prebuilt.Matches(501, 1200f, 3));
            Assert.IsFalse(prebuilt.Matches(500, 1100f, 3));
            Assert.IsFalse(prebuilt.Matches(500, 1200f, 4));
        }
    }
}
