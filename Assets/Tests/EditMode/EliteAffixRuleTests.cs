using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 스테이지 3~5 정예 변이 (2026-12-07 가안, Chunks/EliteAffixRule).
    public class EliteAffixRuleTests
    {
        [Test]
        public void NoAffixBeforeStageThreeOrOnNormalEnemies()
        {
            for (int i = 0; i < 1000; i++)
            {
                double roll = i / 1000.0;
                Assert.AreEqual(EliteAffix.None, EliteAffixRule.For(StageEnemy.GoblinWarrior, 1, roll));
                Assert.AreEqual(EliteAffix.None, EliteAffixRule.For(StageEnemy.KoboldShaman, 2, roll));
                Assert.AreEqual(EliteAffix.None, EliteAffixRule.For(StageEnemy.Kobold, 5, roll), "일반 적");
                Assert.AreEqual(EliteAffix.None, EliteAffixRule.For(StageEnemy.KoboldChief, 5, roll), "보스");
            }
        }

        [Test]
        public void ShareGrowsWithStageAndAffixesAreEven()
        {
            foreach (int stage in new[] { 3, 4, 5 })
            {
                int n = 30000, any = 0;
                var counts = new int[4];
                for (int i = 0; i < n; i++)
                {
                    var affix = EliteAffixRule.For(StageEnemy.MotherSlime, stage, (i + 0.5) / n);
                    counts[(int)affix]++;
                    if (affix != EliteAffix.None) any++;
                }
                double chance = EliteAffixRule.ChanceFor(stage);
                Assert.AreEqual(chance, any / (double)n, 0.002, $"스테이지 {stage} 변이 비율");
                for (int a = 1; a < 4; a++)
                    Assert.AreEqual(chance / 3.0, counts[a] / (double)n, 0.003, $"스테이지 {stage} 성질 {a}");
            }
            Assert.AreEqual(1.0, EliteAffixRule.ChanceFor(5));
        }

        [Test]
        public void FrenzyStartsBelowHalfAndRollIsStable()
        {
            Assert.IsFalse(EliteAffixRule.Frenzies(100f, 100f));
            Assert.IsFalse(EliteAffixRule.Frenzies(50f, 100f));
            Assert.IsTrue(EliteAffixRule.Frenzies(49f, 100f));
            Assert.IsFalse(EliteAffixRule.Frenzies(0f, 100f), "쓰러진 뒤는 아님");
            Assert.AreEqual(EliteAffixRule.Roll(42, 10, 3), EliteAffixRule.Roll(42, 10, 3));
            Assert.AreNotEqual(EliteAffixRule.Roll(42, 10, 3), EliteAffixRule.Roll(43, 10, 3));
            foreach (EliteAffix a in new[] { EliteAffix.Swift, EliteAffix.Tough, EliteAffix.Frenzied })
                Assert.IsNotEmpty(EliteAffixRule.Prefix(a));
            Assert.IsNull(EliteAffixRule.Prefix(EliteAffix.None));
        }
    }
}
