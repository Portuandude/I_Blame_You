using System.Collections.Generic;
using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 스테이지 1→5 연속·쉼터·저장 슬롯·캐릭터 슬롯 규칙 (Chunks/RunFlowRule·RestRule·SaveSlotRule·CharacterSlotRule).
    public class RunFlowRuleTests
    {
        [Test]
        public void StageFiveIsLastAndRestOnlyBetweenStages()
        {
            for (int s = 1; s < 5; s++)
            {
                Assert.IsFalse(RunFlowRule.IsFinalStage(s));
                Assert.IsTrue(RunFlowRule.HasRest(s, false));
                Assert.IsFalse(RunFlowRule.HasRest(s, true), "기능 테스트는 쉼터 없음");
                Assert.AreEqual(s + 1, RunFlowRule.NextStage(s));
            }
            Assert.IsTrue(RunFlowRule.IsFinalStage(5));
            Assert.IsFalse(RunFlowRule.HasRest(5, false));
            Assert.AreEqual(5, RunFlowRule.NextStage(5));
        }

        [Test]
        public void StageSeedKeepsStageOneAndDiffersLater()
        {
            for (int seed = 1; seed < 200; seed++)
            {
                Assert.AreEqual(seed, RunFlowRule.StageSeed(seed, 1), "스테이지 1은 판 시드 그대로 (예전과 같은 맵)");
                var seen = new HashSet<int> { seed };
                for (int s = 2; s <= 5; s++)
                {
                    int stageSeed = RunFlowRule.StageSeed(seed, s);
                    Assert.AreEqual(stageSeed, RunFlowRule.StageSeed(seed, s), "같은 판이면 같은 시드");
                    Assert.That(stageSeed, Is.InRange(1, 999999));
                    seen.Add(stageSeed);
                }
                Assert.GreaterOrEqual(seen.Count, 4, $"시드 {seed}: 스테이지마다 맵이 거의 다 달라야 한다");
            }
        }

        [Test]
        public void EveryStageOfARunBuildsValidRooms()
        {
            // 한 판의 스테이지 1~5 맵 (스테이지 시드)이 모두 갈 수 있는 방으로 만들어지고, 보스가 하나씩 있다
            for (int runSeed = 1; runSeed <= 40; runSeed++)
            for (int stage = 1; stage <= 5; stage++)
            {
                int seed = RunFlowRule.StageSeed(runSeed, stage);
                int bosses = 0;
                foreach (var room in RoomLayout.Generate(seed, 20f * 60f, stage).Rooms)
                {
                    var geometry = RoomShaper.Build(seed, room);
                    Assert.IsTrue(geometry.Valid, $"판 {runSeed} 스테이지 {stage} 방 {room.Index}");
                    Assert.AreEqual(stage, geometry.Chunk.Stage);
                    foreach (var f in geometry.Chunk.Features)
                        if (f.Kind == FeatureKind.Enemy && StageRoster.IsBoss(f.Enemy)) bosses++;
                }
                Assert.AreEqual(1, bosses, $"판 {runSeed} 스테이지 {stage} 보스 수");
            }
        }

        [Test]
        public void SaveSlotsWrapAndSlotOneKeepsOldKey()
        {
            Assert.AreEqual("Run.Save", SaveSlotRule.Key("Run.Save", 1));
            Assert.AreEqual("Slot07.Run.Save", SaveSlotRule.Key("Run.Save", 7));
            Assert.AreEqual("Slot99.Hidden.Revivals", SaveSlotRule.Key("Hidden.Revivals", 99));
            Assert.AreEqual(1, SaveSlotRule.Step(99, 1));
            Assert.AreEqual(99, SaveSlotRule.Step(1, -1));
            Assert.AreEqual(43, SaveSlotRule.Step(42, 1));
            Assert.AreEqual(1, SaveSlotRule.Clamp(0));
            Assert.AreEqual(99, SaveSlotRule.Clamp(500));
            Assert.AreEqual("슬롯 05", SaveSlotRule.Label(5));
        }

        [Test]
        public void CharacterSlotsKeepOldKeysForCharacterOne()
        {
            // 캐릭터 1은 예전 키 그대로 (지금까지의 저장이 캐릭터 1에 보인다), 캐릭터 2·3은 앞에 CharN.
            Assert.AreEqual("City.HeartDust.Normal", CharacterSlotRule.CharacterKey("City.HeartDust.Normal", 1));
            Assert.AreEqual("Char2.City.HeartDust.Normal", CharacterSlotRule.CharacterKey("City.HeartDust.Normal", 2));
            Assert.AreEqual("Run.Save", CharacterSlotRule.SaveKey("Run.Save", 1, 1));
            Assert.AreEqual("Slot07.Run.Save", CharacterSlotRule.SaveKey("Run.Save", 1, 7));
            Assert.AreEqual("Char3.Run.Save", CharacterSlotRule.SaveKey("Run.Save", 3, 1));
            Assert.AreEqual("Char2.Slot99.Hidden.Revivals", CharacterSlotRule.SaveKey("Hidden.Revivals", 2, 99));
            Assert.AreEqual("Char3.Run.Save", CharacterSlotRule.SaveKey("Run.Save", 9, 0), "범위 밖은 1~3·1~99로");
            Assert.AreEqual(1, CharacterSlotRule.Step(3, 1));
            Assert.AreEqual(3, CharacterSlotRule.Step(1, -1));
            Assert.AreEqual("캐릭터 2", CharacterSlotRule.Label(2));

            // 캐릭터 3개 × 세이브 슬롯 99개의 키가 모두 다르다
            var keys = new HashSet<string>();
            for (int c = CharacterSlotRule.Min; c <= CharacterSlotRule.Max; c++)
            for (int slot = SaveSlotRule.Min; slot <= SaveSlotRule.Max; slot++)
                Assert.IsTrue(keys.Add(CharacterSlotRule.SaveKey("Run.Save", c, slot)), $"캐릭터 {c} 슬롯 {slot}");
            Assert.AreEqual(297, keys.Count);
        }

        [Test]
        public void CharacterCodesAreReadableAndNormalize()
        {
            var rng = new System.Random(7);
            for (int i = 0; i < 200; i++)
            {
                string code = CharacterSlotRule.NewCode(rng.Next);
                Assert.AreEqual(CharacterSlotRule.CodeLength, code.Length);
                Assert.IsTrue(CharacterSlotRule.IsValid(code), code);
                StringAssert.DoesNotContain("O", code);
                StringAssert.DoesNotContain("0", code);
                StringAssert.DoesNotContain("I", code);
                StringAssert.DoesNotContain("1", code);
            }
            Assert.AreEqual("ABC-DEF", CharacterSlotRule.Format("abcdef"));
            Assert.AreEqual("ABCDEF", CharacterSlotRule.Normalize(" abc-def "));
            Assert.IsTrue(CharacterSlotRule.IsValid("abc-def"));
            Assert.IsFalse(CharacterSlotRule.IsValid("ABCDE"));
            Assert.IsFalse(CharacterSlotRule.IsValid("ABCDEO"), "쓰지 않는 글자가 섞이면 틀린 코드");
            Assert.IsFalse(CharacterSlotRule.IsValid(null));
            Assert.AreEqual("없음", CharacterSlotRule.Format(""));
        }

        [Test]
        public void OnlineNeedsSameCharacterCode()
        {
            Assert.AreEqual(CharacterSlotRule.MatchResult.Same, CharacterSlotRule.Match("ABCDEF", "abc-def"));
            Assert.AreEqual(CharacterSlotRule.MatchResult.Mismatch, CharacterSlotRule.Match("ABCDEF", "ABCDEG"));
            Assert.AreEqual(CharacterSlotRule.MatchResult.ClientAdopts, CharacterSlotRule.Match("ABCDEF", ""));
            Assert.AreEqual(CharacterSlotRule.MatchResult.HostAdopts, CharacterSlotRule.Match("", "ABCDEF"));
            Assert.AreEqual(CharacterSlotRule.MatchResult.BothNew, CharacterSlotRule.Match("", null));
            Assert.AreEqual(CharacterSlotRule.MatchResult.ClientAdopts, CharacterSlotRule.Match("ABCDEF", "XY"), "깨진 친구 코드는 없는 것으로");
            StringAssert.Contains("ABC-DEF", CharacterSlotRule.MismatchReason("ABCDEF", "ABCDEG"));
            StringAssert.Contains("ABC-DEG", CharacterSlotRule.MismatchReason("ABCDEF", "ABCDEG"));
        }

        [Test]
        public void RestSpringFillsAndLineIsStable()
        {
            Assert.AreEqual(12f, RestRule.SpringHeal(3f, 12f));
            Assert.AreEqual(3f, RestRule.SpringHeal(3f, 0f));
            Assert.AreEqual(RestRule.Line(77, 2), RestRule.Line(77, 2));
            Assert.IsNotEmpty(RestRule.Line(-5, 4));
            Assert.AreNotEqual(RestRule.ShopRoom(2), RestRule.ShopRoom(3));
        }
    }
}
