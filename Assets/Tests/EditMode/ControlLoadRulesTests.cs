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
            var a = ControlLoadSim.Run(ControlLoadSim.DecidedScheme(), 3, 7);
            var b = ControlLoadSim.Run(ControlLoadSim.DecidedScheme(), 3, 7);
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
        public void Sim_Decided_AruInTargetAndNotOnlyMoving() // 2026-12-02 결정: 아루 이동 + 근접 베기 + 마우스 대시
        {
            var m = ControlLoadSim.Run(ControlLoadSim.DecidedScheme()).Players[0];
            Assert.GreaterOrEqual(m.Ratio, ControlLoadRules.TargetMin);
            Assert.LessOrEqual(m.Ratio, ControlLoadRules.TargetMax);
            Assert.LessOrEqual(m.Monotony(out _), ControlLoadRules.MonotonyMax);
            Assert.Greater(m.KindTime(ControlKind.Melee) / m.Busy, 0.1);
        }

        [Test]
        public void Sim_Decided_BelleBetterThanBeforeButIdleWhileTraversing() // 벨은 패턴으로 나아졌지만 이동 구간에 할 일이 적다 (어림 약 82%)
        {
            float before = ControlLoadSim.Run(ControlLoadSim.CurrentScheme()).Ratio(1);
            float now = ControlLoadSim.Run(ControlLoadSim.DecidedScheme()).Ratio(1);
            Assert.Greater(now, before + 0.03f);
            Assert.Less(now, ControlLoadRules.TargetMin);
        }

        [Test]
        public void Sim_DecidedWithMeditation_AboutTarget() // 2026-12-02 결정: 벨 명상을 더하면 벨이 목표(90%) 근처 (어림이라 ±2%)
        {
            var baseRun = ControlLoadSim.Run(ControlLoadSim.DecidedScheme());
            var r = ControlLoadSim.Run(ControlLoadSim.WithMeditation(ControlLoadSim.DecidedScheme()));
            Assert.Greater(r.Ratio(1), baseRun.Ratio(1) + 0.05f);
            for (int p = 0; p < 2; p++)
            {
                Assert.GreaterOrEqual(r.Ratio(p), ControlLoadRules.TargetMin - 0.02f, $"P{p + 1}");
                Assert.LessOrEqual(r.Ratio(p), ControlLoadRules.TargetMax, $"P{p + 1}");
                Assert.LessOrEqual(r.Players[p].Monotony(out _), ControlLoadRules.MonotonyMax, $"P{p + 1}");
            }
        }

        [Test]
        public void Sim_Decided_CircleIsOccasional() // 벨이 게임 내내 마법진만 그리지 않게
        {
            var m = ControlLoadSim.Run(ControlLoadSim.DecidedScheme()).Players[1];
            Assert.Less(m.KindTime(ControlKind.Circle) / m.Busy, 0.15);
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
