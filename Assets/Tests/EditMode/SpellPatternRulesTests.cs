using IBlameYou.Player;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 빠른 마법 (QuickCastRules, 2026-12-02 조작 분담 재설계)
    public class QuickCastRulesTests
    {
        [Test]
        public void OnlyGrandSpellsUseCircle()
        {
            Assert.IsFalse(QuickCastRules.UsesCircle(0));
            Assert.IsFalse(QuickCastRules.UsesCircle(1));
            Assert.IsTrue(QuickCastRules.UsesCircle(2));
        }

        [Test]
        public void Cooldown_ScalesWithCost_Clamped()
        {
            Assert.AreEqual(1.5f, QuickCastRules.Cooldown(15f), 1e-4);
            Assert.AreEqual(3f, QuickCastRules.Cooldown(30f), 1e-4);
            Assert.AreEqual(QuickCastRules.MinCooldown, QuickCastRules.Cooldown(5f), 1e-4);
            Assert.AreEqual(QuickCastRules.MaxCooldown, QuickCastRules.Cooldown(100f), 1e-4);
        }

        [Test]
        public void Remaining_NeverNegative()
        {
            Assert.AreEqual(0f, QuickCastRules.Remaining(1f, 2f), 1e-6);
            Assert.AreEqual(0.5f, QuickCastRules.Remaining(2f, 1.5f), 1e-6);
        }

        [Test]
        public void QuickPower_IsWeakerThanNormalCircle() // 마법진 75% = ×1보다 약해야 대마법을 그릴 이유가 남는다
        {
            Assert.Less(QuickCastRules.Power, 1f);
            Assert.Greater(QuickCastRules.Power, 0.5f);
        }

        [Test]
        public void BaseSpells_AreQuick_GrandSpells_UseCircle() // 속성별 코스트 순위: 기본(가장 쌈) 빠름, 가장 비싼 것 마법진
        {
            var fire = new[] { 20f, 25f, 35f }; // 화염구 · 불꽃 장막 · 불꽃 비
            Assert.IsFalse(QuickCastRules.UsesCircle(MagicCircleRules.TierFor(20f, fire)));
            Assert.IsFalse(QuickCastRules.UsesCircle(MagicCircleRules.TierFor(25f, fire)));
            Assert.IsTrue(QuickCastRules.UsesCircle(MagicCircleRules.TierFor(35f, fire)));
            Assert.IsTrue(QuickCastRules.UsesCircle(MagicCircleRules.TierFor(35f, fire))); // 순풍은 판정에 쓰지 않는다 (원래 단계)
        }
    }
}
