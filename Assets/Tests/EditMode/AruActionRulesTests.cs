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
        public void Melee_ComboOnlyRightAfterBelMagic()
        {
            Assert.IsFalse(AruActionRules.IsCombo(5f, -1f), "마법을 안 맞은 적");
            Assert.IsTrue(AruActionRules.IsCombo(5f, 4.5f));
            Assert.IsTrue(AruActionRules.IsCombo(5f, 5f - AruActionRules.ComboWindow));
            Assert.IsFalse(AruActionRules.IsCombo(5f, 5f - AruActionRules.ComboWindow - 0.01f), "너무 늦음");
            Assert.IsFalse(AruActionRules.IsCombo(1f, 3f), "시계가 되돌아간 지난 판 값");
            Assert.Greater(AruActionRules.ComboMultiplier, 1f);
        }

        [Test]
        public void Melee_ParryCircleIsSlightlyBiggerThanTheSwing()
        {
            float r = AruActionRules.MeleeRadius;
            Assert.IsTrue(AruActionRules.Parries(r, 0f, r, 0f), "베기 원 끝");
            Assert.IsTrue(AruActionRules.Parries(r + AruActionRules.ParryRadiusBonus + 0.1f, 0f, r, 0.12f), "화살 반경만큼 더");
            Assert.IsFalse(AruActionRules.Parries(r + AruActionRules.ParryRadiusBonus + 0.5f, 0f, r, 0.1f));
            Assert.IsFalse(AruActionRules.Parries(0f, 3f, r, 0.1f), "머리 위 멀리 지나가는 것은 못 쳐냄");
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
    }
}
