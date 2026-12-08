using System;

namespace IBlameYou.Systems
{
    // 굴러오는 통나무 (가안, 2026-12-07 자동 개발): 스테이지 3부터 숲 "떨어지는 통나무"가 땅에 떨어져도 부서지지 않고
    // 플레이어 쪽으로 Speed로 굴러온다 (최대 MaxTime초). 벽·낭떠러지에 닿거나 무언가를 치면 부서진다. 뛰어넘으면 피한다 (아루 몫).
    // 스테이지 1·2는 그대로 (떨어지면 부서짐). 사람 확인 전 가안이라 FirstStage를 크게 하면 꺼진다.
    public static class RollingLogRule
    {
        public const int FirstStage = 3;
        public const float Speed = 5f;
        public const float MaxTime = 2.4f;
        public const float SpinPerUnit = 140f; // 굴러간 거리 1유닛마다 도는 각도 (그림)

        public static bool Rolls(int stage) => stage >= FirstStage && DraftFeatures.On(DraftFeature.RollingLogs);

        // 굴러갈 방향: 플레이어가 있는 쪽 (바로 아래면 오른쪽)
        public static int Direction(float playerDx) => playerDx < 0f ? -1 : 1;

        public static bool Done(float rolledFor, bool blocked) => blocked || rolledFor >= MaxTime;
    }
}
