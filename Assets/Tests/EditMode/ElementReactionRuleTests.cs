using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 속성 반응 (2026-12-09 가안, Formula/ElementReactionRule): 젖음 + 불 = 증기, 젖음 + 땅 = 진흙, 화상 + 바람 = 불씨, 그 밖은 없음, 꺼지면 없음.
    public class ElementReactionRuleTests
    {
        [TearDown]
        public void AllOnAgain() => DraftFeatures.Reset();

        [Test]
        public void ReactionTable()
        {
            Assert.AreEqual(ElementReaction.Steam, ElementReactionRule.For(Element.Fire, true, false));
            Assert.AreEqual(ElementReaction.Mud, ElementReactionRule.For(Element.Earth, true, false));
            Assert.AreEqual(ElementReaction.Wildfire, ElementReactionRule.For(Element.Wind, false, true));
            Assert.AreEqual(ElementReaction.None, ElementReactionRule.For(Element.Water, true, false));
            Assert.AreEqual(ElementReaction.None, ElementReactionRule.For(Element.Fire, false, true));
            Assert.AreEqual(ElementReaction.None, ElementReactionRule.For(Element.Neutral, true, true));
            Assert.AreEqual(ElementReaction.None, ElementReactionRule.For(Element.Wind, true, false));
            Assert.AreEqual(ElementReaction.None, ElementReactionRule.For(Element.Fire, true, false, enabled: false));
        }

        [Test]
        public void SteamDamageHasFloorAndScales()
        {
            Assert.AreEqual(ElementReactionRule.MinSteamDamage, ElementReactionRule.SteamDamage(0f), 1e-4f);
            Assert.AreEqual(ElementReactionRule.MinSteamDamage, ElementReactionRule.SteamDamage(float.NaN), 1e-4f);
            Assert.AreEqual(20f * ElementReactionRule.SteamRatio, ElementReactionRule.SteamDamage(20f), 1e-4f);
        }

        [Test]
        public void LabelsAndDraftToggleExist()
        {
            Assert.IsNotEmpty(ElementReactionRule.Label(ElementReaction.Steam));
            Assert.IsEmpty(ElementReactionRule.Label(ElementReaction.None));
            Assert.IsTrue(DraftFeatures.On(DraftFeature.ElementReactions));
            DraftFeatures.Set(DraftFeature.ElementReactions, false);
            Assert.IsFalse(DraftFeatures.On(DraftFeature.ElementReactions));
        }
    }
}
