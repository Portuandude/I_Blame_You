using System.Collections.Generic;
using IBlameYou.Player;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 업적 목록·세기 규칙 (Chunks/AchievementRule, 2026-12-06 가안).
    public class AchievementRuleTests
    {
        [Test]
        public void EveryAchievementIsListedOnceWithUniqueSteamName()
        {
            var ids = new HashSet<AchievementId>();
            var steam = new HashSet<string>();
            foreach (var def in AchievementRule.All)
            {
                Assert.IsTrue(ids.Add(def.Id), $"{def.Id} 두 번");
                Assert.IsTrue(steam.Add(def.SteamName), $"{def.SteamName} 두 번");
                Assert.Greater(def.Target, 0, def.Id.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(def.Name));
                Assert.IsFalse(string.IsNullOrEmpty(def.Description));
            }
            Assert.AreEqual(System.Enum.GetValues(typeof(AchievementId)).Length, AchievementRule.Count, "enum과 목록 수가 같아야 한다");
        }

        [Test]
        public void TotalsMatchGameData()
        {
            Assert.AreEqual(RelicBook.All.Length, AchievementRule.RelicTotal, "유물 수가 바뀌면 업적 목표도 바꾼다");
            Assert.AreEqual(RelicBook.All.Length, AchievementRule.Get(AchievementId.RelicCodex).Target);
            Assert.AreEqual(EndingRule.DistinctEndingCount, AchievementRule.Get(AchievementId.AllEndings).Target);
            Assert.AreEqual(CrystalTowerRule.TotalLevels, AchievementRule.Get(AchievementId.TowerRestored).Target);
            Assert.AreEqual(EquipmentBook.All.Count, AchievementRule.GearTotal, "장비 수가 바뀌면 장비 도감 업적 목표도 바꾼다");
            Assert.AreEqual(EquipmentBook.All.Count, AchievementRule.Get(AchievementId.GearCodexDone).Target);
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.PuzzlesSolved), "방 이벤트는 누적");
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.CursedChests));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.Ambushes));
            Assert.AreEqual(2, AchievementRule.Gain(1, 3), "늘어난 만큼만");
            Assert.AreEqual(0, AchievementRule.Gain(3, 3));
            Assert.AreEqual(0, AchievementRule.Gain(3, 0), "새 스테이지(기록 0)는 빼지 않는다");
            Assert.IsFalse(AchievementRule.IsCumulative(AchievementStat.GearFound), "장비 도감 수는 최고 값 (끼울 때마다 다시 센 수를 알린다)");
        }

        [Test]
        public void CumulativeStatsAddAndBestStatsKeepMax()
        {
            Assert.AreEqual(5, AchievementRule.Next(AchievementStat.Kills, 4, 1));
            Assert.AreEqual(int.MaxValue, AchievementRule.Next(AchievementStat.SoulStones, int.MaxValue - 1, 10), "넘치지 않는다");
            Assert.AreEqual(3, AchievementRule.Next(AchievementStat.StageCleared, 3, 2), "최고 값은 낮은 값으로 내려가지 않는다");
            Assert.AreEqual(4, AchievementRule.Next(AchievementStat.StageCleared, 3, 4));
            Assert.AreEqual(7, AchievementRule.Next(AchievementStat.Kills, 7, 0), "0·음수는 무시");
            Assert.AreEqual(7, AchievementRule.Next(AchievementStat.Level, 7, -3));
            Assert.AreEqual(3, AchievementRule.Next(AchievementStat.SplitChoices, 2, 1), "선택지 수는 누적");
        }

        [Test]
        public void ReachedListsEveryTargetAtOrBelowValue()
        {
            CollectionAssert.IsEmpty(AchievementRule.Reached(AchievementStat.Kills, 0));
            CollectionAssert.AreEquivalent(new[] { AchievementId.FirstHunt }, AchievementRule.Reached(AchievementStat.Kills, 99));
            CollectionAssert.AreEquivalent(new[] { AchievementId.FirstHunt, AchievementId.Hunter }, AchievementRule.Reached(AchievementStat.Kills, 100));
            CollectionAssert.AreEquivalent(new[] { AchievementId.Stage1, AchievementId.Stage2, AchievementId.Stage3, AchievementId.Stage4 }, AchievementRule.Reached(AchievementStat.StageCleared, 4));
            CollectionAssert.AreEquivalent(new[] { AchievementId.Stage1, AchievementId.Stage2, AchievementId.Stage3, AchievementId.Stage4, AchievementId.Stage5 }, AchievementRule.Reached(AchievementStat.StageCleared, 5));
        }

        [Test]
        public void ProgressText()
        {
            var hunter = AchievementRule.Get(AchievementId.Hunter);
            Assert.AreEqual("37/100", AchievementRule.Progress(hunter, 37, false));
            Assert.AreEqual("100/100", AchievementRule.Progress(hunter, 250, false), "목표를 넘은 숫자는 목표로");
            Assert.AreEqual("달성", AchievementRule.Progress(hunter, 0, true));
            Assert.AreEqual("", AchievementRule.Progress(AchievementRule.Get(AchievementId.FirstHunt), 0, false), "목표 1은 숫자 없이");
            Assert.AreEqual($"3/{AchievementRule.Count}", AchievementRule.Summary(3));
        }

        [Test]
        public void RecordLineSkipsZeroes()
        {
            Assert.AreEqual("쓰러뜨린 적 12 · 보물 고블린 1", AchievementRule.RecordLine(12, 0, 0, 1, 0, 0));
            StringAssert.Contains("기록이 없다", AchievementRule.RecordLine(0, 0, 0, 0, 0, 0));
        }

        [Test]
        public void HiddenStatsAreNeverAchievements()
        {
            // 숨은 능력치(선악도·인과율)는 숫자·힌트 없음 (B0 7번): 통계 목록에 없어야 한다
            foreach (var name in System.Enum.GetNames(typeof(AchievementStat)))
            {
                StringAssert.DoesNotContain("Alignment", name);
                StringAssert.DoesNotContain("Causality", name);
                StringAssert.DoesNotContain("Revival", name);
            }
        }

        [Test]
        public void BombAndCounterAchievementsAreCumulative()
        {
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.BombsDefused));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.BombBlastKills));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.CounterNoHint));
            Assert.AreEqual(AchievementStat.BombsDefused, AchievementRule.Get(AchievementId.Firefighter).Stat);
            Assert.AreEqual(1, AchievementRule.Get(AchievementId.BlastBuddy).Target);
            Assert.AreEqual(AchievementStat.CounterNoHint, AchievementRule.Get(AchievementId.AffinityScholar).Stat);
        }

        [Test]
        public void FadingLanternAchievementIsCumulative()
        {
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.FadingLanternsSolved));
            Assert.AreEqual(AchievementStat.FadingLanternsSolved, AchievementRule.Get(AchievementId.BeforeItFades).Stat);
            Assert.AreEqual(1, AchievementRule.Get(AchievementId.BeforeItFades).Target);
        }

        [Test]
        public void ShamanAndBurrowAchievementsAreCumulative()
        {
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.ShamanDrumsStopped));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.BurrowsFlushed));
            Assert.AreEqual(AchievementStat.BurrowsFlushed, AchievementRule.Get(AchievementId.Plumber).Stat);
            Assert.AreEqual(5, AchievementRule.Get(AchievementId.Plumber).Target);
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.BatsShotDownAloft));
            Assert.AreEqual(AchievementStat.BatsShotDownAloft, AchievementRule.Get(AchievementId.SkyWatcher).Stat);
        }

        [Test]
        public void NetEscapesAreCumulativeAndQuickNeedsMashing()
        {
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.NetEscapes));
            Assert.IsTrue(AchievementRule.IsCumulative(AchievementStat.QuickNetEscapes));
            Assert.IsTrue(AchievementRule.IsQuickNetEscape(1.9f));
            Assert.IsFalse(AchievementRule.IsQuickNetEscape(2.5f));
            Assert.IsFalse(AchievementRule.IsQuickNetEscape(NetSnareRules.Duration), "가만히 기다리면 번개 발버둥이 아니다");
            // 2초 안에 풀리려면 연타가 필요하다 (가만히는 5초)
            Assert.IsFalse(NetSnareRules.Free(AchievementRule.QuickNetSeconds, 0));
            Assert.IsTrue(NetSnareRules.Free(AchievementRule.QuickNetSeconds, 6));
        }
    }
}
