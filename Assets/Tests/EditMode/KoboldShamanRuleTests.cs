using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 숲 정예 코볼트 주술사 (2026-12-07 가안): 거리 지키기·순간이동·부하·치유·불로 끊기, 숲 정예 자리 반반.
    public class KoboldShamanRuleTests
    {
        [Test]
        public void KeepsDistanceBand()
        {
            Assert.AreEqual(-1, KoboldShamanRule.MoveDirection(2f), "오른쪽 가까이 → 왼쪽으로 물러섬");
            Assert.AreEqual(1, KoboldShamanRule.MoveDirection(-2f), "왼쪽 가까이 → 오른쪽으로 물러섬");
            Assert.AreEqual(0, KoboldShamanRule.MoveDirection(5f), "띠 안 → 그대로");
            Assert.AreEqual(1, KoboldShamanRule.MoveDirection(9f), "멀면 다가감");
            Assert.AreEqual(-1, KoboldShamanRule.MoveDirection(-9f));
            Assert.AreNotEqual(0, KoboldShamanRule.MoveDirection(0f), "겹치면 물러섬");
        }

        [Test]
        public void BlinksOnlyWhenCloseAndOffCooldown()
        {
            Assert.IsTrue(KoboldShamanRule.ShouldBlink(1.5f, 10f, 0f));
            Assert.IsFalse(KoboldShamanRule.ShouldBlink(3f, 10f, 0f), "멀면 안 함");
            Assert.IsFalse(KoboldShamanRule.ShouldBlink(1f, 10f, 7f), "쿨타임");
            Assert.IsTrue(KoboldShamanRule.ShouldBlink(1f, 12f, 7f));
        }

        [Test]
        public void BlinkTargetMovesAwayInsideBounds()
        {
            // 열린 곳: 플레이어 반대쪽으로 BlinkDistance
            Assert.AreEqual(15f, KoboldShamanRule.BlinkTarget(10f, 9f, 0f, 30f), 1e-4);
            Assert.AreEqual(5f, KoboldShamanRule.BlinkTarget(10f, 11f, 0f, 30f), 1e-4);
            // 벽에 몰림(오른쪽 끝 11): 그쪽으로는 거의 못 가니 플레이어 너머 반대쪽
            float t = KoboldShamanRule.BlinkTarget(10.5f, 10f, 0f, 11f);
            Assert.AreEqual(5f, t, 1e-4);
            // 결과는 늘 구역 안
            for (float s = 1f; s < 20f; s += 0.5f)
                for (float p = 0f; p < 20f; p += 0.7f)
                {
                    float x = KoboldShamanRule.BlinkTarget(s, p, 1f, 19f);
                    Assert.That(x, Is.InRange(1f, 19f));
                }
        }

        [Test]
        public void SummonLimits()
        {
            Assert.IsTrue(KoboldShamanRule.CanSummon(0, 0, 5f, 5f));
            Assert.IsFalse(KoboldShamanRule.CanSummon(0, 0, 4f, 5f), "아직 시간 전");
            Assert.IsFalse(KoboldShamanRule.CanSummon(KoboldShamanRule.MaxAlive, 2, 9f, 5f), "살아 있는 부하 한도");
            Assert.IsFalse(KoboldShamanRule.CanSummon(0, KoboldShamanRule.MaxTotal, 9f, 5f), "한 마리당 총 한도");
        }

        [Test]
        public void HealCapsAtMissingHealth()
        {
            Assert.AreEqual(15f, KoboldShamanRule.HealAmount(100f, 50f), 1e-4);
            Assert.AreEqual(5f, KoboldShamanRule.HealAmount(100f, 95f), 1e-4);
            Assert.AreEqual(0f, KoboldShamanRule.HealAmount(100f, 100f), 1e-4);
            Assert.AreEqual(0f, KoboldShamanRule.HealAmount(100f, 0f), 1e-4, "쓰러진 적은 안 됨");
        }

        [Test]
        public void OnlyFireMagicInterrupts()
        {
            Assert.IsTrue(KoboldShamanRule.InterruptsHeal(0, true));
            Assert.IsFalse(KoboldShamanRule.InterruptsHeal(0, false), "물리는 아님");
            Assert.IsFalse(KoboldShamanRule.InterruptsHeal(1, true), "물은 아님");
        }

        [Test]
        public void ForestEliteSlotsSplitBetweenWarriorAndShaman()
        {
            int shaman = 0, warrior = 0;
            for (int id = 0; id < 2000; id++)
            {
                double roll = StageRoster.Roll(77, id);
                foreach (var elite in new[] { StageEnemy.MotherSlime, StageEnemy.GoblinWarrior })
                {
                    var kind = StageRoster.Adapt(elite, 2, 0.6f, roll);
                    if (kind == StageEnemy.KoboldShaman) shaman++;
                    else if (kind == StageEnemy.GoblinWarrior) warrior++;
                    else Assert.Fail($"숲 정예 자리에 {kind}");
                }
            }
            Assert.That(shaman / (float)(shaman + warrior), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(StageEnemy.MotherSlime, StageRoster.Adapt(StageEnemy.MotherSlime, 1, 0.6f, 0.1), "스테이지 1은 그대로");
            Assert.AreEqual(StageEnemy.GoblinWarrior, StageRoster.Adapt(StageEnemy.GoblinWarrior, 1, 0.6f, 0.1));
        }

        [Test]
        public void CodexKnowsShaman()
        {
            Assert.IsTrue(MonsterCodexRule.TryGet(StageEnemy.KoboldShaman, out var entry));
            Assert.AreEqual(MonsterRank.Elite, entry.Rank);
        }
    }
}
