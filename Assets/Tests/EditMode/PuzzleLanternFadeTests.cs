using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 꺼지는 등불 (LanternFadeRule, 가안): 스테이지 3부터 첫 등불을 켠 뒤 시간이 지나면 모두 꺼진다.
    public class PuzzleLanternFadeTests
    {
        [Test]
        public void EarlyStagesNeverFade()
        {
            Assert.AreEqual(0f, LanternFadeRule.FadeSeconds(1));
            Assert.AreEqual(0f, LanternFadeRule.FadeSeconds(2));
            Assert.IsFalse(LanternFadeRule.ShouldFade(LanternFadeRule.FadeSeconds(2), 2, false, 999f));
        }

        [Test]
        public void LaterStagesFadeFasterButStayGenerous()
        {
            float prev = float.MaxValue;
            for (int stage = 3; stage <= 6; stage++)
            {
                float s = LanternFadeRule.FadeSeconds(stage);
                Assert.Greater(s, LanternFadeRule.WarnSeconds * 2f, "경고 구간보다 넉넉해야 함 (스테이지 " + stage + ")");
                Assert.LessOrEqual(s, prev);
                prev = s;
            }
            Assert.AreEqual(LanternFadeRule.FadeSeconds(5), LanternFadeRule.FadeSeconds(9));
        }

        [Test]
        public void FadesOnlyWhilePartlyLit()
        {
            float s = LanternFadeRule.FadeSeconds(3);
            Assert.IsFalse(LanternFadeRule.ShouldFade(s, 0, false, s + 1f), "아무것도 안 켰으면 꺼질 게 없음");
            Assert.IsFalse(LanternFadeRule.ShouldFade(s, 2, true, s + 1f), "푼 퍼즐은 그대로");
            Assert.IsFalse(LanternFadeRule.ShouldFade(s, 2, false, s - 0.01f));
            Assert.IsTrue(LanternFadeRule.ShouldFade(s, 1, false, s));
        }

        [Test]
        public void WarnTicksCountUpOncePerSecondBeforeFade()
        {
            float s = LanternFadeRule.FadeSeconds(4);
            Assert.AreEqual(-1, LanternFadeRule.WarnTick(s, 1, false, 0f));
            Assert.AreEqual(-1, LanternFadeRule.WarnTick(s, 1, false, s - LanternFadeRule.WarnSeconds - 0.1f));
            Assert.AreEqual(0, LanternFadeRule.WarnTick(s, 1, false, s - LanternFadeRule.WarnSeconds + 0.1f));
            Assert.AreEqual(3, LanternFadeRule.WarnTick(s, 1, false, s - 0.2f));
            Assert.AreEqual(-1, LanternFadeRule.WarnTick(s, 1, false, s));
            Assert.AreEqual(-1, LanternFadeRule.WarnTick(s, 0, false, s - 1f));
            Assert.AreEqual(-1, LanternFadeRule.WarnTick(0f, 1, false, 1f));
        }

        // 상성 금고 힌트도 스테이지 3부터 늦게 (CounterPuzzleRules.HintAfterWrongFor, 가안).
        [Test]
        public void CounterHintComesLaterInLaterStages()
        {
            Assert.AreEqual(CounterPuzzleRules.HintAfterWrong, CounterPuzzleRules.HintAfterWrongFor(1));
            Assert.AreEqual(CounterPuzzleRules.HintAfterWrong, CounterPuzzleRules.HintAfterWrongFor(2));
            Assert.AreEqual(4, CounterPuzzleRules.HintAfterWrongFor(3));
            Assert.AreEqual(5, CounterPuzzleRules.HintAfterWrongFor(4));
            Assert.AreEqual(6, CounterPuzzleRules.HintAfterWrongFor(5));
            Assert.AreEqual(6, CounterPuzzleRules.HintAfterWrongFor(9), "상한");
        }
    }
}
