using System;

namespace IBlameYou.Systems
{
    // 근접 적이 플레이어를 쫓을 때 발판을 오르내리는 판단 (2026-12-02 사람 지시: "발판 위로 올라가거나 내려오면 못 따라오더라").
    // 예전에는 좌우로만 걸었고 낭떠러지·벽 앞에서 멈췄다. 이제 감지기 값(땅에 섰는지, 앞에 벽·턱이 있는지, 위에 밟을 발판이 있는지,
    // 앞이 얼마나 꺼졌는지)을 받아 걷기 / 멈춤 / 뛰기 / 한쪽 발판 뚫고 내려가기 중 하나를 고른다.
    // 물리 조회는 EnemyController(감지기)가 하고 여기는 숫자만 본다. UnityEngine 없이 EditMode 테스트로 고정한다 (ChaseNavRuleTests).
    public static class ChaseNavRule
    {
        public enum Action
        {
            Walk,        // Direction 쪽으로 걷는다
            Stop,        // 제자리 (도착했거나 더 갈 수 없음)
            Jump,        // Direction 쪽으로 걸으며 뛰어오른다 (높이 JumpRise)
            DropThrough  // 밟고 선 한쪽 발판을 뚫고 내려간다
        }

        public struct Decision
        {
            public Action Action;
            public float Direction; // -1, 0, +1
            public float JumpRise;  // Jump일 때 오를 높이 (칸)

            public Decision(Action action, float direction, float rise = 0f)
            {
                Action = action;
                Direction = direction;
                JumpRise = rise;
            }
        }

        // 감지기가 채우는 값. 높이는 모두 적의 발 기준 (위 +), 칸 단위.
        public struct Senses
        {
            public float Dx;               // 대상 x - 적 x
            public float Dy;               // 대상 발 y - 적 발 y
            public bool Grounded;          // 발밑에 땅·발판
            public bool OnOneWay;          // 밟은 것이 한쪽 발판(아래로 뚫을 수 있음)
            public float WallAheadHeight;  // 진행 방향 바로 앞 막힌 턱의 높이 (막힘 없으면 0, 너무 높으면 큰 값)
            public bool LedgeAhead;        // 진행 방향 앞에 발 디딜 땅이 LedgeAhead 기준(3칸) 안에 없음
            public float DropDepth;        // 진행 방향 앞 아래로 땅까지 깊이 (못 찾으면 무한대)
            public float PlatformAbove;    // 머리 위(지금 자리나 대상 쪽 한 칸 앞)에 밟을 수 있는 한쪽 발판 윗면 높이 (없으면 무한대)
        }

        public const float ArrivalTolerance = 0.2f;
        public const float LevelTolerance = 1.0f;     // 높이 차이가 이보다 작으면 같은 층으로 본다
        public const float MaxJumpRise = 3.2f;        // 적이 한 번에 오르는 최대 높이 (플레이어 점프 약 2.4칸보다 조금 높게)
        public const float JumpWindow = 3.5f;         // 대상이 위에 있을 때 이 가로 거리 안이면 위 발판으로 뛴다
        public const float StepClearance = 0.6f;      // 턱·발판 위로 넉넉히 넘는 여유
        public const float DropWindow = 2.5f;         // 대상이 아래에 있을 때 이 가로 거리 안이면 발판을 뚫고 내려간다
        public const float MaxSafeDrop = 8f;          // 이보다 얕으면 턱에서 걸어 내려간다 (더 깊거나 바닥이 없으면 낭떠러지라 멈춤)

        // stopDistance: 같은 층에서 이 가로 거리 안이면 멈춘다 (근접 공격 사거리 등).
        public static Decision Decide(Senses s, float stopDistance)
        {
            float dir = Math.Abs(s.Dx) > ArrivalTolerance ? Math.Sign(s.Dx) : 0f;
            bool above = s.Dy > LevelTolerance;
            bool below = s.Dy < -LevelTolerance;

            // 공중에서는 판단을 바꾸지 않고 대상 쪽으로만 (뛰는 중 공중 조작)
            if (!s.Grounded) return new Decision(dir == 0f ? Action.Stop : Action.Walk, dir);

            if (above)
            {
                // 바로 위나 한 칸 앞에 오를 수 있는 발판이 있고 대상이 가까우면 그 발판으로 뛴다
                if (Math.Abs(s.Dx) <= JumpWindow && s.PlatformAbove <= MaxJumpRise - StepClearance && s.PlatformAbove > 0f)
                    return new Decision(Action.Jump, dir, s.PlatformAbove + StepClearance);
            }
            else if (below)
            {
                if (s.OnOneWay && Math.Abs(s.Dx) <= DropWindow) return new Decision(Action.DropThrough, dir);
            }
            else if (Math.Abs(s.Dx) <= stopDistance)
            {
                return new Decision(Action.Stop, 0f);
            }

            if (dir == 0f) return new Decision(Action.Stop, 0f);

            // 앞의 턱: 넘을 수 있으면 뛰고, 너무 높으면 멈춘다
            if (s.WallAheadHeight > 0f)
            {
                if (s.WallAheadHeight <= MaxJumpRise - StepClearance)
                    return new Decision(Action.Jump, dir, s.WallAheadHeight + StepClearance);
                return new Decision(Action.Stop, 0f);
            }

            // 앞이 3칸 넘게 꺼졌으면: 대상이 아래에 있고 바닥이 MaxSafeDrop 안에 보이면 걸어 내려가고,
            // 대상이 위·같은 층이거나 바닥이 없으면(낭떠러지) 멈춘다. 3칸 이하 턱은 예전처럼 그냥 걸어 내려간다.
            if (s.LedgeAhead)
                return below && s.DropDepth <= MaxSafeDrop ? new Decision(Action.Walk, dir) : new Decision(Action.Stop, 0f);

            return new Decision(Action.Walk, dir);
        }

        // 높이 rise만큼 오르는 처음 수직 속도 (v² = 2gh). gravity는 양수.
        public static float JumpVelocity(float rise, float gravity) =>
            (float)Math.Sqrt(2.0 * Math.Max(0f, gravity) * Math.Max(0f, rise));
    }
}
