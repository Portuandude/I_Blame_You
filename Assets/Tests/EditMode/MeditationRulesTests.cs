using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 벨 명상 (MeditationRules, 2026-12-02 사람 결정: 고정 W/A/S/D 패턴 완료마다 마나 +1)
    public class MeditationRulesTests
    {
        private static int Run(MeditationState s, float t, params PatternKey[] keys)
        {
            int cycles = 0;
            foreach (var k in keys) if (s.Press(k, t)) cycles++;
            return cycles;
        }

        [Test]
        public void FullCycle_GivesOne()
        {
            var s = new MeditationState();
            Assert.AreEqual(1, Run(s, 0f, PatternKey.Up, PatternKey.Right, PatternKey.Down, PatternKey.Left));
            Assert.AreEqual(1, s.Cycles);
            Assert.AreEqual(0, s.Index);
            Assert.AreEqual(1f, MeditationRules.ManaPerCycle);
        }

        [Test]
        public void TwoCyclesInARow()
        {
            var s = new MeditationState();
            var c = new[] { PatternKey.Up, PatternKey.Right, PatternKey.Down, PatternKey.Left };
            Assert.AreEqual(2, Run(s, 0f, c[0], c[1], c[2], c[3], c[0], c[1], c[2], c[3]));
        }

        [Test]
        public void WrongKey_Restarts()
        {
            var s = new MeditationState();
            Assert.AreEqual(0, Run(s, 0f, PatternKey.Up, PatternKey.Right, PatternKey.Left));
            Assert.AreEqual(0, s.Index);
            Assert.AreEqual(1, Run(s, 0f, PatternKey.Up, PatternKey.Right, PatternKey.Down, PatternKey.Left));
        }

        [Test]
        public void WrongKeyThatIsFirstKey_StartsNewCycle()
        {
            var s = new MeditationState();
            Run(s, 0f, PatternKey.Up, PatternKey.Right, PatternKey.Up);
            Assert.AreEqual(1, s.Index);
        }

        [Test]
        public void LongPause_Restarts()
        {
            var s = new MeditationState();
            s.Press(PatternKey.Up, 0f);
            s.Press(PatternKey.Right, 0.2f);
            s.Press(PatternKey.Down, 0.2f + MeditationRules.ResetAfterSeconds + 0.1f); // 쉬고 난 S는 첫 키가 아니라 틀림
            Assert.AreEqual(0, s.Index);
        }
    }
}
