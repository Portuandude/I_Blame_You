using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 숲 덤불 박쥐 (2026-12-07 가안, Chunks/ForestBatRule·StageRoster): 슬라임 자리의 일부, 깊이 0.25부터. 코볼트 비율은 그대로.
    public class StageRosterBatTests
    {
        [Test]
        public void BatsOnlyInForestSlimeSlotsFromDepth()
        {
            for (int i = 0; i < 2000; i++)
            {
                double roll = i / 2000.0;
                Assert.AreNotEqual(StageEnemy.ForestBat, StageRoster.Adapt(StageEnemy.Slime, 1, 0.9f, roll), "스테이지 1");
                Assert.AreNotEqual(StageEnemy.ForestBat, StageRoster.Adapt(StageEnemy.Slime, 2, ForestBatRule.MinDifficulty - 0.01f, roll), "얕은 방");
                Assert.AreNotEqual(StageEnemy.ForestBat, StageRoster.Adapt(StageEnemy.Goblin, 2, 0.9f, roll), "고블린 자리");
            }
        }

        [Test]
        public void BatShareAndOthersKeepTheirShape()
        {
            foreach (float d in new[] { 0.3f, 0.6f, 0.9f })
            {
                int n = 20000, kobold = 0, bat = 0, bomb = 0;
                for (int i = 0; i < n; i++)
                {
                    var kind = StageRoster.Adapt(StageEnemy.Slime, 2, d, (i + 0.5) / n);
                    if (kind == StageEnemy.Kobold) kobold++;
                    if (kind == StageEnemy.ForestBat) bat++;
                    if (kind == StageEnemy.BombGoblin) bomb++;
                }
                float kc = StageRoster.KoboldChance(d);
                Assert.AreEqual(kc, kobold / (float)n, 0.002f, $"{d}: 코볼트");
                Assert.AreEqual(ForestBatRule.Chance * (1f - kc), bat / (float)n, 0.003f, $"{d}: 박쥐");
                float bombShare = d >= StageRoster.BombGoblinMinDifficulty ? StageRoster.BombGoblinChance * (1f - ForestBatRule.Chance) * (1f - kc) : 0f;
                Assert.AreEqual(bombShare, bomb / (float)n, 0.003f, $"{d}: 폭탄 고블린");
            }
        }

        [Test]
        public void SteerSlowsNearTarget()
        {
            ForestBatRule.Steer(10f, 0f, ForestBatRule.HoverSpeed, out float vx, out float vy);
            Assert.AreEqual(ForestBatRule.HoverSpeed, vx, 1e-4f);
            Assert.AreEqual(0f, vy, 1e-4f);
            ForestBatRule.Steer(0.1f, 0f, ForestBatRule.HoverSpeed, out vx, out vy);
            Assert.Less(vx, ForestBatRule.HoverSpeed);
            ForestBatRule.Steer(0f, 0f, 5f, out vx, out vy);
            Assert.AreEqual(0f, vx);
            Assert.LessOrEqual(System.Math.Abs(ForestBatRule.SwayOffset(1.7f, 0.3f)), ForestBatRule.HoverSway + 1e-4f);
        }
    }
}
