using System;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 아루·벨 한마디 (Chunks/BanterRule, 2026-12-06 가안)
    public class BanterRuleTests
    {
        [Test]
        public void EveryMomentHasTwoLineExchangesWithBothSpeakers()
        {
            foreach (BanterMoment moment in Enum.GetValues(typeof(BanterMoment)))
            {
                foreach (bool gloomy in new[] { false, true })
                {
                    var table = BanterRule.Table(moment, gloomy);
                    if (table == null)
                    {
                        Assert.IsTrue(gloomy, $"{moment} 보통 대화가 없다");
                        continue;
                    }
                    Assert.Greater(table.Length, 0, moment.ToString());
                    foreach (var exchange in table)
                    {
                        Assert.AreEqual(2, exchange.Length, $"{moment}: 둘이 한 줄씩");
                        var a = BanterRule.Parse(exchange[0]);
                        var b = BanterRule.Parse(exchange[1]);
                        Assert.AreNotEqual(a.Bel, b.Bel, $"{moment}: 주고받는다 ({exchange[0]})");
                        Assert.IsTrue(exchange[0].StartsWith("A:") || exchange[0].StartsWith("B:"));
                        Assert.IsTrue(exchange[1].StartsWith("A:") || exchange[1].StartsWith("B:"));
                        Assert.LessOrEqual(a.Text.Length, 24, $"말풍선 한 줄에 들어가게: {a.Text}");
                        Assert.LessOrEqual(b.Text.Length, 24, $"말풍선 한 줄에 들어가게: {b.Text}");
                    }
                }
            }
        }

        [Test]
        public void LowCausalityNeverPicksGloomyLines()
        {
            var gloomy = BanterRule.Table(BanterMoment.StageStart, true);
            for (int seed = -50; seed < 50; seed++)
            {
                var picked = BanterRule.Pick(BanterMoment.StageStart, seed, 0);
                foreach (var exchange in gloomy)
                    Assert.AreNotEqual(BanterRule.Parse(exchange[0]).Text, picked[0].Text, "인과율 낮음이면 어두운 대화 없음");
            }
        }

        [Test]
        public void HighCausalityPicksGloomyLinesAndFallsBackWhenNone()
        {
            var gloomy = BanterRule.Table(BanterMoment.BossDoor, true);
            var picked = BanterRule.Pick(BanterMoment.BossDoor, 3, 100);
            bool found = false;
            foreach (var exchange in gloomy) if (BanterRule.Parse(exchange[0]).Text == picked[0].Text) found = true;
            Assert.IsTrue(found, "임계치면 늘 어두운 대화");
            Assert.AreEqual(2, BanterRule.Pick(BanterMoment.Village, 3, 100).Length, "어두운 대화가 없는 순간은 보통 대화");
        }

        [Test]
        public void SpeakingRulesKeepItRare()
        {
            Assert.IsTrue(BanterRule.ShouldSpeak(BanterMoment.StageStart, 1000f, false, 1000f, false));
            Assert.IsFalse(BanterRule.ShouldSpeak(BanterMoment.StageStart, 1000f, true, 1000f, false), "스테이지마다 한 번");
            Assert.IsFalse(BanterRule.ShouldSpeak(BanterMoment.PuzzleRoom, 5f, false, 1000f, false), "대화 사이 간격");
            Assert.IsFalse(BanterRule.ShouldSpeak(BanterMoment.PuzzleRoom, 1000f, false, 1000f, true), "말하는 중이면 끼어들지 않음");
            Assert.IsTrue(BanterRule.ShouldSpeak(BanterMoment.BossDoor, 1f, false, 1000f, true), "보스 방은 간격 무시·끊고 말함");
            Assert.IsFalse(BanterRule.ShouldSpeak(BanterMoment.BossDoor, 1f, true, 1000f, false));
            Assert.IsTrue(BanterRule.ShouldSpeak(BanterMoment.RestArrive, 3f, false, 1000f, false), "쉼터 도착은 클리어 한마디 바로 뒤에도");
            Assert.IsTrue(BanterRule.ShouldSpeak(BanterMoment.LowHealth, 1000f, true, 1000f, false), "체력 낮음은 스테이지 기록 대신 쿨다운");
            Assert.IsFalse(BanterRule.ShouldSpeak(BanterMoment.LowHealth, 1000f, false, 30f, false));
        }

        [Test]
        public void LineSecondsAndRoomMoments()
        {
            Assert.AreEqual(1.8f, BanterRule.LineSeconds(""), 1e-4);
            Assert.AreEqual(4f, BanterRule.LineSeconds(new string('가', 60)), 1e-4);
            Assert.AreEqual(BanterMoment.BossDoor, BanterRule.ForRoom(RoomKind.Boss));
            Assert.AreEqual(BanterMoment.MidBossDoor, BanterRule.ForRoom(RoomKind.MidBoss));
            Assert.IsNull(BanterRule.ForRoom(RoomKind.Combat));
            Assert.AreEqual(BanterMoment.ManaSpring, BanterRule.ForRoom(RoomKind.ManaSpring));
            Assert.AreEqual(BanterMoment.AlignmentRoom, BanterRule.ForRoom(RoomKind.Alignment));
            Assert.AreEqual(BanterMoment.TreasureRoom, BanterRule.ForRoom(RoomKind.Treasure));
            Assert.IsNull(BanterRule.ForRoulette(false, 0, 0), "둘이 같은 걸 고르면 룰렛 한마디 없음");
            Assert.AreEqual(BanterMoment.RouletteAru, BanterRule.ForRoulette(true, 1, 1));
            Assert.AreEqual(BanterMoment.RouletteBel, BanterRule.ForRoulette(true, 1, 0));
            Assert.AreEqual("아루", BanterRule.Parse("A:좋아").Speaker);
            Assert.AreEqual("벨", BanterRule.Parse("B:응").Speaker);
        }

        [Test]
        public void ForestStartOnlyOnStageTwo()
        {
            Assert.AreEqual(BanterMoment.StageStart, BanterRule.StartMoment(1));
            Assert.AreEqual(BanterMoment.ForestStart, BanterRule.StartMoment(2));
            Assert.AreEqual(BanterMoment.HalfwayStart, BanterRule.StartMoment(3), "3~5 테마는 미정이라 숲 이야기는 2에서만, 3·4는 진행 이야기");
            Assert.AreEqual(BanterMoment.HalfwayStart, BanterRule.StartMoment(4));
            Assert.AreEqual(BanterMoment.FinalStageStart, BanterRule.StartMoment(5));
            Assert.IsFalse(BanterRule.Important(BanterMoment.NewMonster), "새 적 한마디는 간격을 지킨다");
            Assert.Greater(BanterRule.Pick(BanterMoment.NewMonster, 3, 0).Length, 0);
            Assert.AreEqual(BanterMoment.ForestBossDoor, BanterRule.ForRoom(RoomKind.Boss, 2));
            Assert.AreEqual(BanterMoment.BossDoor, BanterRule.ForRoom(RoomKind.Boss, 1));
            Assert.AreEqual(BanterMoment.MidBossDoor, BanterRule.ForRoom(RoomKind.MidBoss, 2));
            Assert.IsNull(BanterRule.ForRoom(RoomKind.Combat, 2));
            Assert.IsTrue(BanterRule.Important(BanterMoment.ForestBossDoor), "보스 방 앞은 숲도 중요한 순간");
            Assert.Greater(BanterRule.Pick(BanterMoment.ForestBossDoor, 5, 100).Length, 0, "어두운 쪽은 보통 보스 방 대화를 같이 쓴다");
        }
    }
}
