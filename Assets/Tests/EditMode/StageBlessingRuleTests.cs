using System.Collections.Generic;
using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 출발의 축복 (2026-12-09 가안, Player/Equipment/Data/StageBlessingRule): 스테이지 시드마다 서로 다른 셋, 같은 시드는 같은 셋, 모든 축복이 나온다.
    public class StageBlessingRuleTests
    {
        [Test]
        public void ThreeDistinctAndStablePerSeed()
        {
            for (int seed = -50; seed < 200; seed++)
            {
                var a = StageBlessingRule.OptionsFor(seed);
                var b = StageBlessingRule.OptionsFor(seed);
                Assert.AreEqual(StageBlessingRule.OptionCount, a.Length);
                var ids = new HashSet<BlessingId>();
                for (int i = 0; i < a.Length; i++)
                {
                    Assert.IsTrue(ids.Add(a[i].Id), $"seed {seed}: 같은 축복이 두 번");
                    Assert.AreSame(a[i], b[i]);
                }
            }
        }

        [Test]
        public void EveryBlessingShowsUpAndSetsVary()
        {
            var seen = new HashSet<BlessingId>();
            var firsts = new HashSet<BlessingId>();
            for (int seed = 0; seed < 300; seed++)
            {
                var options = StageBlessingRule.OptionsFor(seed);
                foreach (var o in options) seen.Add(o.Id);
                firsts.Add(options[0].Id);
            }
            Assert.AreEqual(StageBlessingRule.All.Count, seen.Count);
            Assert.AreEqual(StageBlessingRule.All.Count, firsts.Count); // 첫 줄도 늘 같은 축복이 아니다
        }

        [Test]
        public void OptionTextsAreShortAndHavePositiveStats()
        {
            foreach (var b in StageBlessingRule.All)
            {
                StringAssert.StartsWith(b.Name, b.OptionText);
                Assert.That(b.OptionText.Length, Is.LessThanOrEqualTo(32), b.OptionText);
                Assert.IsNotEmpty(b.Stats);
                foreach (var s in b.Stats)
                    Assert.IsTrue(s.Stat == EquipStat.ManaCost ? s.Value < 0f : s.Value > 0f, $"{b.Name} {s.Stat}");
            }
            var texts = StageBlessingRule.OptionTexts(StageBlessingRule.OptionsFor(7));
            Assert.AreEqual(3, texts.Length);
        }
    }
}
