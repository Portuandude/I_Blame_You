using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 되밀리는 바람 상자 (2026-12-07 가안, Chunks/WindBoxDriftRule).
    public class WindBoxDriftRuleTests
    {
        [Test]
        public void OnlyFromStageThreeAndShorterLater()
        {
            Assert.AreEqual(0f, WindBoxDriftRule.DriftSeconds(1));
            Assert.AreEqual(0f, WindBoxDriftRule.DriftSeconds(2));
            Assert.Greater(WindBoxDriftRule.DriftSeconds(3), WindBoxDriftRule.DriftSeconds(4));
            Assert.Greater(WindBoxDriftRule.DriftSeconds(4), WindBoxDriftRule.DriftSeconds(5));
            Assert.AreEqual(WindBoxDriftRule.DriftSeconds(5), WindBoxDriftRule.DriftSeconds(9));
            Assert.Greater(WindBoxDriftRule.DriftSeconds(5), WindBoxDriftRule.WarnSeconds + 2f, "경고 뒤에도 한 번 밀 틈");
        }

        [Test]
        public void DriftsTowardHomeUnlessOnStepOrHome()
        {
            float s = WindBoxDriftRule.DriftSeconds(3);
            Assert.IsTrue(WindBoxDriftRule.ShouldDrift(s, 10, 6, false, s));
            Assert.IsFalse(WindBoxDriftRule.ShouldDrift(s, 10, 6, false, s - 0.1f));
            Assert.IsFalse(WindBoxDriftRule.ShouldDrift(s, 10, 6, true, s + 5f), "디딤 자리");
            Assert.IsFalse(WindBoxDriftRule.ShouldDrift(s, 6, 6, false, s + 5f), "처음 자리");
            Assert.IsFalse(WindBoxDriftRule.ShouldDrift(0f, 10, 6, false, 100f), "스테이지 1·2");
            Assert.AreEqual(-1, WindBoxDriftRule.DirectionHome(10, 6));
            Assert.AreEqual(1, WindBoxDriftRule.DirectionHome(3, 6));
            Assert.IsTrue(WindBoxDriftRule.Warning(s, 10, 6, false, s - 1f));
            Assert.IsFalse(WindBoxDriftRule.Warning(s, 10, 6, false, s - WindBoxDriftRule.WarnSeconds - 0.5f));
        }
    }
}
