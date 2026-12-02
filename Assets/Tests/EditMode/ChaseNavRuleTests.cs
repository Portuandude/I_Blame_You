using IBlameYou.Systems;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 적 추적 발판 오르내리기 (Chunks/ChaseNavRule): 위 발판으로 뛰기, 한쪽 발판 뚫고 내려가기, 턱 넘기, 낭떠러지 앞 멈춤.
    public class ChaseNavRuleTests
    {
        private const float Inf = float.PositiveInfinity;

        private static ChaseNavRule.Senses Ground(float dx, float dy) => new ChaseNavRule.Senses
        {
            Dx = dx, Dy = dy, Grounded = true, DropDepth = Inf, PlatformAbove = Inf
        };

        [Test]
        public void SameLevelWalksTowardTargetAndStopsInRange()
        {
            var d = ChaseNavRule.Decide(Ground(5f, 0f), 1f);
            Assert.AreEqual(ChaseNavRule.Action.Walk, d.Action);
            Assert.AreEqual(1f, d.Direction);
            Assert.AreEqual(ChaseNavRule.Action.Stop, ChaseNavRule.Decide(Ground(-0.8f, 0f), 1f).Action);
        }

        [Test]
        public void JumpsOntoPlatformWhenTargetIsAbove()
        {
            var s = Ground(1.5f, 2f);
            s.PlatformAbove = 2f;
            var d = ChaseNavRule.Decide(s, 1f);
            Assert.AreEqual(ChaseNavRule.Action.Jump, d.Action);
            Assert.AreEqual(1f, d.Direction);
            Assert.Greater(d.JumpRise, 2f, "발판 윗면보다 높이 뛴다");
            Assert.LessOrEqual(d.JumpRise, ChaseNavRule.MaxJumpRise);
        }

        [Test]
        public void DoesNotJumpToPlatformOutOfReach()
        {
            var s = Ground(1f, 5f);
            s.PlatformAbove = 5f; // 너무 높음
            Assert.AreNotEqual(ChaseNavRule.Action.Jump, ChaseNavRule.Decide(s, 1f).Action);

            var far = Ground(8f, 2f); // 발판은 닿지만 대상이 멀다 → 먼저 다가간다
            far.PlatformAbove = 2f;
            Assert.AreEqual(ChaseNavRule.Action.Walk, ChaseNavRule.Decide(far, 1f).Action);
        }

        [Test]
        public void DropsThroughOneWayPlatformWhenTargetIsBelow()
        {
            var s = Ground(1f, -3f);
            s.OnOneWay = true;
            Assert.AreEqual(ChaseNavRule.Action.DropThrough, ChaseNavRule.Decide(s, 1f).Action);

            s.OnOneWay = false; // 단단한 땅은 뚫지 않는다
            Assert.AreNotEqual(ChaseNavRule.Action.DropThrough, ChaseNavRule.Decide(s, 1f).Action);
        }

        [Test]
        public void WalksOffShallowLedgeTowardTargetBelowButNotIntoPit()
        {
            var s = Ground(4f, -4f);
            s.LedgeAhead = true;
            s.DropDepth = 4f;
            Assert.AreEqual(ChaseNavRule.Action.Walk, ChaseNavRule.Decide(s, 1f).Action);

            s.DropDepth = Inf; // 낭떠러지
            Assert.AreEqual(ChaseNavRule.Action.Stop, ChaseNavRule.Decide(s, 1f).Action);

            var level = Ground(4f, 0f); // 대상이 같은 층이면 턱에서 내려가지 않는다
            level.LedgeAhead = true;
            level.DropDepth = 4f;
            Assert.AreEqual(ChaseNavRule.Action.Stop, ChaseNavRule.Decide(level, 1f).Action);
        }

        [Test]
        public void HopsOverLowStepButStopsAtTallWall()
        {
            var s = Ground(5f, 0f);
            s.WallAheadHeight = 2f;
            var d = ChaseNavRule.Decide(s, 1f);
            Assert.AreEqual(ChaseNavRule.Action.Jump, d.Action);
            Assert.Greater(d.JumpRise, 2f);

            s.WallAheadHeight = 6f;
            Assert.AreEqual(ChaseNavRule.Action.Stop, ChaseNavRule.Decide(s, 1f).Action);
        }

        [Test]
        public void AirborneOnlySteersTowardTarget()
        {
            var s = Ground(-3f, 2f);
            s.Grounded = false;
            s.PlatformAbove = 1f;
            var d = ChaseNavRule.Decide(s, 1f);
            Assert.AreEqual(ChaseNavRule.Action.Walk, d.Action);
            Assert.AreEqual(-1f, d.Direction);
        }

        [Test]
        public void JumpVelocityReachesRise()
        {
            float g = 20f;
            float v = ChaseNavRule.JumpVelocity(3f, g);
            Assert.AreEqual(3f, v * v / (2f * g), 1e-4f);
            Assert.AreEqual(0f, ChaseNavRule.JumpVelocity(-1f, g));
        }
    }
}
