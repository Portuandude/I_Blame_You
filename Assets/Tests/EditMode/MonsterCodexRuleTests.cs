using System.Collections.Generic;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 몬스터 도감 (Chunks/MonsterCodexRule, 2026-12-06 가안)
    public class MonsterCodexRuleTests
    {
        [Test]
        public void EveryStageEnemyHasOneEntry()
        {
            var seen = new HashSet<StageEnemy>();
            foreach (var entry in MonsterCodexRule.All)
            {
                Assert.IsTrue(seen.Add(entry.Kind), $"{entry.Kind}가 두 번 있다");
                Assert.IsFalse(string.IsNullOrEmpty(entry.Name));
                Assert.IsFalse(string.IsNullOrEmpty(entry.Description));
            }
            foreach (StageEnemy kind in System.Enum.GetValues(typeof(StageEnemy)))
                Assert.IsTrue(seen.Contains(kind), $"새 적 {kind}는 도감에도 넣는다");
            Assert.AreEqual(seen.Count, MonsterCodexRule.Total);
        }

        [Test]
        public void ObjectNamesMapToKinds()
        {
            // 스포너가 붙이는 이름 = StageEnemy 이름 (EnemySpawner.Spawn의 name)
            foreach (StageEnemy kind in System.Enum.GetValues(typeof(StageEnemy)))
            {
                Assert.IsTrue(MonsterCodexRule.TryKindFromObjectName(kind.ToString(), out var got), kind.ToString());
                Assert.AreEqual(kind, got);
            }
            Assert.IsTrue(MonsterCodexRule.TryKindFromObjectName("Slime_Fire", out var slime));
            Assert.AreEqual(StageEnemy.Slime, slime);
            Assert.IsTrue(MonsterCodexRule.TryKindFromObjectName("MotherSlime(Clone)", out var mother));
            Assert.AreEqual(StageEnemy.MotherSlime, mother);
            Assert.IsTrue(MonsterCodexRule.TryKindFromObjectName("Goblin (1)", out var goblin));
            Assert.AreEqual(StageEnemy.Goblin, goblin);
            Assert.IsFalse(MonsterCodexRule.TryKindFromObjectName("Visual", out _));
            Assert.IsFalse(MonsterCodexRule.TryKindFromObjectName("", out _));
            Assert.IsFalse(MonsterCodexRule.TryKindFromObjectName(null, out _));
        }

        [Test]
        public void UnseenEntriesHideEverything()
        {
            Assert.IsTrue(MonsterCodexRule.TryGet(StageEnemy.Warg, out var warg));
            Assert.AreEqual(MonsterCodexRule.UnseenLine, MonsterCodexRule.NameLine(warg, 0));
            Assert.AreEqual("", MonsterCodexRule.DescriptionLine(warg, 0), "못 본 적은 설명도 숨김 (힌트 없음)");
            Assert.AreEqual("와르그 · 정예 · 쓰러뜨림 3", MonsterCodexRule.NameLine(warg, 3));
            Assert.AreEqual(warg.Description, MonsterCodexRule.DescriptionLine(warg, 3));
            Assert.AreEqual("9999+", MonsterCodexRule.FormatCount(12000));
            Assert.AreEqual("◆ 몬스터 도감 — 와르그", MonsterCodexRule.NewEntryTitle(warg));
        }

        [Test]
        public void CountsAndHeadersPerStage()
        {
            var kills = new Dictionary<StageEnemy, int> { { StageEnemy.Slime, 5 }, { StageEnemy.Kobold, 1 }, { StageEnemy.Goblin, 0 } };
            System.Func<StageEnemy, int> lookup = k => kills.TryGetValue(k, out var n) ? n : 0;
            Assert.AreEqual(2, MonsterCodexRule.FoundCount(lookup));
            Assert.AreEqual(0, MonsterCodexRule.FoundCount(null));

            var stages = new List<int>(MonsterCodexRule.Stages());
            CollectionAssert.AreEqual(new[] { 1, 2 }, stages, "도감은 스테이지 순서로 묶인다");
            Assert.AreEqual("초원 1/11", MonsterCodexRule.StageHeader(1, lookup));
            Assert.AreEqual("숲 1/8", MonsterCodexRule.StageHeader(2, lookup)); // 폭탄 고블린 (2026-12-06)·코볼트 주술사·땅굴 코볼트·덤불 박쥐 (2026-12-07)
            Assert.AreEqual($"몬스터 도감 2/{MonsterCodexRule.Total}", MonsterCodexRule.Summary(2));
            Assert.AreEqual("가장 많이 쓰러뜨린 적: 슬라임 (5)", MonsterCodexRule.TopLine(lookup));
            StringAssert.DoesNotContain("가장", MonsterCodexRule.TopLine(k => 0), "아무것도 없으면 안내 문구");
        }

        [Test]
        public void AchievementsMatchCodexSize()
        {
            Assert.AreEqual(MonsterCodexRule.Total, AchievementRule.Get(AchievementId.MonsterCodexDone).Target);
            Assert.IsFalse(AchievementRule.IsCumulative(AchievementStat.MonstersFound), "도감 종류 수는 최고 값");
            Assert.LessOrEqual(AchievementRule.Get(AchievementId.MonsterWatcher).Target, MonsterCodexRule.Total);
        }
    }
}
