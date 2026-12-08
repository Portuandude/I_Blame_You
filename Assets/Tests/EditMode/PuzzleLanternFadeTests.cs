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

        // 플레이어가 방 밖에 있는 동안은 꺼지는 시간이 멈춘다 (2026-12-08 버그 점검).
        [Test]
        public void FadeTimerPausesWhileOutsideRoom()
        {
            Assert.AreEqual(5f, LanternFadeRule.PausedStart(5f, 0.1f, true, 1, false), 0.0001f, "방 안: 그대로 흐름");
            Assert.AreEqual(5.1f, LanternFadeRule.PausedStart(5f, 0.1f, false, 1, false), 0.0001f, "방 밖: 멈춤");
            Assert.AreEqual(5f, LanternFadeRule.PausedStart(5f, 0.1f, false, 0, false), 0.0001f, "켠 등불 없음");
            Assert.AreEqual(5f, LanternFadeRule.PausedStart(5f, 0.1f, false, 2, true), 0.0001f, "이미 풂");

            // 10초 켜 두고 30초 나갔다 와도 남은 시간은 그대로
            float s = LanternFadeRule.FadeSeconds(3), start = 0f, now = 0f;
            for (int i = 0; i < 100; i++) { now += 0.1f; start = LanternFadeRule.PausedStart(start, 0.1f, true, 1, false); }
            for (int i = 0; i < 300; i++) { now += 0.1f; start = LanternFadeRule.PausedStart(start, 0.1f, false, 1, false); }
            Assert.IsFalse(LanternFadeRule.ShouldFade(s, 1, false, now - start));
            Assert.AreEqual(10f, now - start, 0.01f);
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
