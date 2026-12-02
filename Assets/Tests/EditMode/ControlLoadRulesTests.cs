using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 두 플레이어 조작 비율 (ControlLoadRules · BusyMeter · ControlLoadSim, 2026-12-02 사람 목표 90~99%)
    public class ControlLoadRulesTests
    {
        private const float Dt = 1f / 60f;

        private static void Run(BusyMeter m, float seconds, ControlKind? kind)
        {
            for (int i = 0; i < (int)(seconds / Dt); i++) m.Tick(Dt, kind);
        }

        [Test]
        public void Meter_CountsGraceAfterInput()
        {
            var m = new BusyMeter(0.5f);
            Run(m, 1f, ControlKind.Move);
            Run(m, 2f, null); // 처음 0.5초만 조작 중
            Assert.AreEqual(1.5 / 3.0, m.Ratio, 0.02);
        }

        [Test]
        public void Meter_NoInputYet_IsNotBusy()
        {
            var m = new BusyMeter();
            Run(m, 2f, null);
            Assert.AreEqual(0f, m.Ratio, 1e-6);
        }

        [Test]
        public void Meter_ZeroDt_IsIgnored() // 일시정지(timeScale 0)는 세지 않는다
        {
            var m = new BusyMeter();
            m.Tick(0f, ControlKind.Aim);
            Assert.AreEqual(0.0, m.Total, 1e-9);
        }

        [Test]
        public void Meter_Monotony_IsShareOfTopKind()
        {
            var m = new BusyMeter(0.1f);
            Run(m, 3f, ControlKind.Move);
            Run(m, 1f, ControlKind.Melee);
            float share = m.Monotony(out var top);
            Assert.AreEqual(ControlKind.Move, top);
            Assert.AreEqual(0.75f, share, 0.02f);
        }

        [Test]
        public void Meter_Reset_ClearsEverything()
        {
            var m = new BusyMeter();
            Run(m, 1f, ControlKind.Circle);
            m.Reset();
            Assert.AreEqual(0.0, m.Total, 1e-9);
            Assert.AreEqual(0.0, m.KindTime(ControlKind.Circle), 1e-9);
        }

        [Test]
        public void Sim_SameSeed_SameResult()
        {
            var a = ControlLoadSim.Run(ControlLoadSim.SplitHandsScheme(), 3, 7);
            var b = ControlLoadSim.Run(ControlLoadSim.SplitHandsScheme(), 3, 7);
            Assert.AreEqual(a.Ratio(0), b.Ratio(0), 1e-6);
            Assert.AreEqual(a.Ratio(1), b.Ratio(1), 1e-6);
        }

        [Test]
        public void Sim_CurrentScheme_BelleIsIdleTooOften() // 지금 분담: 벨은 이동 구간에 할 일이 거의 없다
        {
            var r = ControlLoadSim.Run(ControlLoadSim.CurrentScheme());
            Assert.Less(r.Ratio(1), ControlLoadRules.TargetMin);
        }

        [Test]
        public void Sim_CurrentScheme_AruOnlyMoves() // 지금 분담: 아루의 조작은 전부 이동 계열
        {
            var m = ControlLoadSim.Run(ControlLoadSim.CurrentScheme()).Players[0];
            double fight = m.KindTime(ControlKind.Melee) + m.KindTime(ControlKind.Interact);
            Assert.AreEqual(0.0, fight, 1e-9);
        }

        [Test]
        public void Sim_SplitHands_BothInTarget()
        {
            var r = ControlLoadSim.Run(ControlLoadSim.SplitHandsScheme());
            for (int p = 0; p < 2; p++)
            {
                Assert.GreaterOrEqual(r.Ratio(p), ControlLoadRules.TargetMin, $"P{p + 1}");
                Assert.LessOrEqual(r.Ratio(p), ControlLoadRules.TargetMax, $"P{p + 1} (쉴 틈이 전혀 없으면 피로)");
            }
        }

        [Test]
        public void Sim_SplitHands_NoSingleKindDominates()
        {
            var r = ControlLoadSim.Run(ControlLoadSim.SplitHandsScheme());
            for (int p = 0; p < 2; p++)
                Assert.LessOrEqual(r.Players[p].Monotony(out _), ControlLoadRules.MonotonyMax, $"P{p + 1}");
        }

        [Test]
        public void Sim_SplitHands_CircleIsOccasional() // 벨이 게임 내내 마법진만 그리지 않게
        {
            var m = ControlLoadSim.Run(ControlLoadSim.SplitHandsScheme()).Players[1];
            Assert.Less(m.KindTime(ControlKind.Circle) / m.Busy, 0.10);
        }

        [Test]
        public void Line_TintsByTarget()
        {
            string line = ControlLoadRules.Line(0.95f, 0.8f);
            StringAssert.Contains("7dff7a>95%", line);
            StringAssert.Contains("ffa040>80%", line);
        }
    }
}
