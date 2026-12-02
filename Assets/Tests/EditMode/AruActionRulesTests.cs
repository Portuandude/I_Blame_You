using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 아루 근접 베기·마우스 대시 (AruActionRules, 2026-12-02)
    public class AruActionRulesTests
    {
        [Test]
        public void Melee_CooldownGate()
        {
            Assert.IsFalse(AruActionRules.MeleeReady(1.2f, 1f));
            Assert.IsTrue(AruActionRules.MeleeReady(1.5f, 1f));
        }

        [Test]
        public void Melee_ManaOncePerSwing()
        {
            Assert.AreEqual(0f, AruActionRules.ManaFor(0));
            Assert.AreEqual(AruActionRules.MeleeManaGain, AruActionRules.ManaFor(1));
            Assert.AreEqual(AruActionRules.MeleeManaGain, AruActionRules.ManaFor(5));
        }

        [Test]
        public void Dash_FollowsMouseSide()
        {
            AruActionRules.DashDirection(-3f, 0f, 1f, out float x, out float y);
            Assert.AreEqual(-1f, x, 1e-4);
            Assert.AreEqual(0f, y, 1e-4);
        }

        [Test]
        public void Dash_ClampsSteepAngles()
        {
            AruActionRules.DashDirection(0.5f, 10f, 1f, out float x, out float y); // 거의 바로 위
            Assert.AreEqual(System.Math.Sin(30 * System.Math.PI / 180), y, 1e-4);
            Assert.Greater(x, 0f);
            AruActionRules.DashDirection(-1f, -10f, 1f, out x, out y);       // 왼쪽 아래
            Assert.Less(x, 0f);
            Assert.AreEqual(-System.Math.Sin(30 * System.Math.PI / 180), y, 1e-4);
        }

        [Test]
        public void Dash_ShallowAngleKept_UnitLength()
        {
            AruActionRules.DashDirection(4f, 1f, -1f, out float x, out float y);
            Assert.AreEqual(1f, x * x + y * y, 1e-4);
            Assert.AreEqual(System.Math.Atan2(1, 4), System.Math.Atan2(y, x), 1e-4);
        }

        [Test]
        public void Dash_MouseOnCharacter_UsesFacing()
        {
            AruActionRules.DashDirection(0f, 0f, -1f, out float x, out float y);
            Assert.AreEqual(-1f, x);
            Assert.AreEqual(0f, y);
        }

        [Test]
        public void Leap_OnlyAirborneOncePastCoyote()
        {
            Assert.IsTrue(AruActionRules.CanLeap(false, false, false, false));
            Assert.IsFalse(AruActionRules.CanLeap(true, false, false, false));  // 땅
            Assert.IsFalse(AruActionRules.CanLeap(false, true, false, false));  // 코요테 중 (아루 점프가 먼저)
            Assert.IsFalse(AruActionRules.CanLeap(false, false, true, false));  // 이미 씀
            Assert.IsFalse(AruActionRules.CanLeap(false, false, false, true));  // 대쉬 중
            Assert.Less(AruActionRules.LeapRatio, 1f);
        }
    }
}
