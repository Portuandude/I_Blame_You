using System.Collections.Generic;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 도시 업적 창 "기록" 쪽 (PlayRecordRule).
    public class PlayRecordRuleTests
    {
        [Test]
        public void EveryStatAppearsOnceUnderAHeader()
        {
            var lines = PlayRecordRule.Lines(s => 1);
            Assert.AreEqual(PlayRecordRule.LineCount, lines.Count);
            Assert.IsTrue(lines[0].Header, "첫 줄은 머리줄");
            int headers = 0, values = 0;
            foreach (var l in lines)
            {
                if (l.Header) { headers++; Assert.IsNull(l.Value); }
                else { values++; Assert.IsFalse(string.IsNullOrEmpty(l.Value)); }
                Assert.IsFalse(string.IsNullOrEmpty(l.Label));
            }
            Assert.AreEqual(PlayRecordRule.GroupCount, headers);
            Assert.AreEqual(PlayRecordRule.StatCount, values);

            var seen = new HashSet<AchievementStat>();
            for (int i = 0; i < PlayRecordRule.StatCount; i++) Assert.IsTrue(seen.Add(PlayRecordRule.StatAt(i)), "같은 값이 두 번");
        }

        [Test]
        public void ValuesAreFormattedForReading()
        {
            Assert.AreEqual("1,234", PlayRecordRule.Value(AchievementStat.Kills, 1234));
            Assert.AreEqual("0", PlayRecordRule.Value(AchievementStat.Kills, -5));
            Assert.AreEqual("아직 없음", PlayRecordRule.Value(AchievementStat.StageCleared, 0));
            Assert.AreEqual("스테이지 3", PlayRecordRule.Value(AchievementStat.StageCleared, 3));
            Assert.AreEqual("520 G", PlayRecordRule.Value(AchievementStat.RunGold, 520));
            Assert.AreEqual("Lv 12", PlayRecordRule.Value(AchievementStat.Level, 12));
            Assert.AreEqual("1,000개", PlayRecordRule.Value(AchievementStat.SoulStones, 1000));
        }

        [Test]
        public void ValuesComeFromTheGivenStats()
        {
            var lines = PlayRecordRule.Lines(s => s == AchievementStat.Kills ? 42 : 0);
            Assert.AreEqual("42", lines[1].Value);
            Assert.AreEqual("0", lines[2].Value);
        }
    }
}
