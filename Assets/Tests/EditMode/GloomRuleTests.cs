using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 인과율로 어두워지는 연출 (GloomRule, K3)
    public class GloomRuleTests
    {
        [Test]
        public void NoGloom_ChangesNothing()
        {
            Assert.AreEqual(1f, GloomRule.Brightness(0f));
            Assert.AreEqual(0f, GloomRule.Desaturate(0f));
            Assert.AreEqual(1f, GloomRule.MusicPitch(0f));
        }

        [Test]
        public void FullGloom_IsCappedAndMild()
        {
            Assert.AreEqual(1f - GloomRule.MaxDarken, GloomRule.Brightness(1f), 1e-5f);
            Assert.AreEqual(GloomRule.MaxDesaturate, GloomRule.Desaturate(1f), 1e-5f);
            Assert.AreEqual(1f - GloomRule.MaxPitchDrop, GloomRule.MusicPitch(1f), 1e-5f);
            Assert.AreEqual(GloomRule.Brightness(1f), GloomRule.Brightness(5f), "1 넘으면 1로");
            Assert.AreEqual(1f, GloomRule.Brightness(-1f), "음수는 0으로");
            Assert.AreEqual(1f, GloomRule.Brightness(float.NaN), "NaN은 0으로");
            Assert.Greater(GloomRule.MusicPitch(1f), 0.9f, "곡이 너무 느려지지 않게");
        }

        [Test]
        public void Gloom_GrowsWithCausality()
        {
            float previous = 2f;
            for (int revivals = 0; revivals <= 20; revivals++)
            {
                float b = GloomRule.Brightness(HiddenStatsRule.Gloom(HiddenStatsRule.Causality(revivals)));
                Assert.LessOrEqual(b, previous);
                previous = b;
            }
        }

        [Test]
        public void GloomyLines_ByBand()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                Assert.IsFalse(GloomRule.UseGloomyLine(0, seed), "낮음은 안 씀");
                Assert.IsFalse(GloomRule.UseGloomyLine(HiddenStatsRule.NormalFrom - 1, seed));
                Assert.AreEqual(seed % 2 == 0, GloomRule.UseGloomyLine(HiddenStatsRule.NormalFrom, seed), "보통은 가끔");
                Assert.IsTrue(GloomRule.UseGloomyLine(HiddenStatsRule.HighFrom, seed), "높음은 늘");
                Assert.IsTrue(GloomRule.UseGloomyLine(HiddenStatsRule.MaxCausality, seed));
            }
            Assert.IsTrue(GloomRule.UseGloomyLine(HiddenStatsRule.NormalFrom, -2), "음수 seed도");
        }

        [Test]
        public void CityTalk_UsesGloomyLinesOnlyWhenHigh_AndFirstVisitStays()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                Assert.AreEqual(CityTalkRule.Line(CityArrival.AfterRun, seed), CityTalkRule.Line(CityArrival.AfterRun, seed, 0));
                CollectionAssert.Contains(GloomRule.KeeperLines, CityTalkRule.Line(CityArrival.AfterRun, seed, 100));
                CollectionAssert.Contains(GloomRule.TeacherLines, CityTalkRule.Line(CityArrival.FromStart, seed, 100));
                Assert.AreEqual(CityTalkRule.Line(CityArrival.FirstVisit, seed % 3), CityTalkRule.Line(CityArrival.FirstVisit, seed % 3, 100));
            }
        }

        [Test]
        public void RestLine_GloomyWhenHigh_SameAsBeforeWhenLow()
        {
            for (int stage = 2; stage <= 5; stage++)
            {
                Assert.AreEqual(RestRule.Line(1234, stage), RestRule.Line(1234, stage, 0));
                CollectionAssert.Contains(GloomRule.MerchantLines, RestRule.Line(1234, stage, 90));
                CollectionAssert.Contains(GloomRule.MerchantLines, RestRule.Line(-987654, stage, 100));
            }
        }

        [Test]
        public void Pick_NegativeSeed_InRange()
        {
            Assert.IsNotEmpty(GloomRule.Pick(GloomRule.KeeperLines, -7));
        }
    }
}
