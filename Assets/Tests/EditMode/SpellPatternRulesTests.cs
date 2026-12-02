using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 벨 W/A/S/D 패턴 + 한붓그리기 단계 (SpellPatternRules, 2026-12-02 사람 결정)
    public class SpellPatternRulesTests
    {
        [Test]
        public void Ranks_MatchPersonDecision()
        {
            Assert.AreEqual(4, SpellPatternRules.LengthOf(0));
            Assert.AreEqual(-1, SpellPatternRules.CircleTierOf(0));       // 기본: 패턴만
            Assert.AreEqual(4, SpellPatternRules.LengthOf(1));
            Assert.AreEqual(0, SpellPatternRules.CircleTierOf(1));        // 중급: + 쉬움
            Assert.AreEqual(8, SpellPatternRules.LengthOf(2));
            Assert.AreEqual(1, SpellPatternRules.CircleTierOf(2));        // 대마법: + 중급
            Assert.AreEqual(12, SpellPatternRules.LengthOf(3));
            Assert.AreEqual(2, SpellPatternRules.CircleTierOf(3));        // 극대마법: + 고급
        }

        [Test]
        public void RankFor_ByCostOrderInElement()
        {
            var fire = new[] { 20f, 25f, 35f }; // 화염구 · 불꽃 장막 · 불꽃 비
            Assert.AreEqual(0, SpellPatternRules.RankFor(20f, fire));
            Assert.AreEqual(1, SpellPatternRules.RankFor(25f, fire));
            Assert.AreEqual(2, SpellPatternRules.RankFor(35f, fire));
            Assert.AreEqual(3, SpellPatternRules.RankFor(99f, new[] { 1f, 2f, 3f, 4f, 99f })); // 넘쳐도 극대마법까지
        }

        [Test]
        public void Tailwind_EasesCircleButNeverRemovesIt()
        {
            Assert.AreEqual(0, SpellPatternRules.CircleTierOf(2, true));
            Assert.AreEqual(0, SpellPatternRules.CircleTierOf(1, true));
            Assert.AreEqual(-1, SpellPatternRules.CircleTierOf(0, true));
            Assert.IsTrue(SpellPatternRules.UsesCircle(1));
            Assert.IsFalse(SpellPatternRules.UsesCircle(0));
        }

        [Test]
        public void Generate_LengthAndNoTripleRepeat()
        {
            var rng = new System.Random(3);
            for (int n = 0; n < 200; n++)
            {
                var keys = SpellPatternRules.Generate(12, rng);
                Assert.AreEqual(12, keys.Length);
                for (int i = 2; i < keys.Length; i++)
                    Assert.IsFalse(keys[i] == keys[i - 1] && keys[i] == keys[i - 2]);
            }
        }

        [Test]
        public void Mistakes_ReducePower_AndFailPastAllowance()
        {
            Assert.AreEqual(1f, SpellPatternRules.PowerOf(0), 1e-6);
            Assert.AreEqual(0.8f, SpellPatternRules.PowerOf(2), 1e-6);
            Assert.AreEqual(SpellPatternRules.MinPower, SpellPatternRules.PowerOf(20), 1e-6);
            Assert.IsFalse(SpellPatternRules.FailedBy(1, 4));
            Assert.IsTrue(SpellPatternRules.FailedBy(2, 4));
            Assert.IsFalse(SpellPatternRules.FailedBy(3, 12));
            Assert.IsTrue(SpellPatternRules.FailedBy(4, 12));
        }

        [Test]
        public void TimeLimit_GrowsWithLength()
        {
            Assert.Less(SpellPatternRules.TimeLimitOf(4), SpellPatternRules.TimeLimitOf(8));
            Assert.AreEqual(1.2f + 0.55f * 4, SpellPatternRules.TimeLimitOf(4), 1e-4);
        }

        [Test]
        public void State_WrongKeyStaysAndCounts_RightKeyAdvances()
        {
            var s = new PatternState();
            s.Begin(new[] { PatternKey.Up, PatternKey.Right, PatternKey.Down, PatternKey.Left });
            Assert.IsTrue(s.Press(PatternKey.Up, 0f));
            Assert.IsFalse(s.Press(PatternKey.Up, 0f));
            Assert.AreEqual(1, s.Index);
            Assert.AreEqual(1, s.Mistakes);
            s.Press(PatternKey.Right, 0f);
            s.Press(PatternKey.Down, 0f);
            s.Press(PatternKey.Left, 0f);
            Assert.IsTrue(s.Done);
            Assert.IsFalse(s.Failed);
            Assert.IsFalse(s.Press(PatternKey.Up, 0f)); // 끝난 뒤 입력은 무시
            Assert.AreEqual(1, s.Mistakes);
        }

        [Test]
        public void State_TimesOut()
        {
            var s = new PatternState();
            s.Begin(new[] { PatternKey.Up, PatternKey.Up, PatternKey.Left, PatternKey.Left });
            s.Tick(100f);
            Assert.IsTrue(s.TimedOut);
        }
    }
}
