namespace IBlameYou.Player
{
    // 벨(P2) 명상 (2026-12-02 사람 결정: "이단 점프는 안 넣을거야. 벨은 이동할 때 명상을 할 수 있게 하자.
    // 명상은 고정된 wasd 패턴을 입력해서 패턴 완료 시 마나가 1씩 차오르는 걸로 하자.")
    // 마법 패턴·마법진이 열려 있지 않을 때 벨이 W → D → S → A(시계 방향 한 바퀴)를 치면 한 바퀴마다 공용 마나 +1.
    // 틀린 키는 처음부터. 이동 구간에 벨이 할 일 (Docs/TwoPlayerControls.md). 순수 C#, EditMode 테스트 대상.
    public static class MeditationRules
    {
        public static readonly PatternKey[] Sequence = { PatternKey.Up, PatternKey.Right, PatternKey.Down, PatternKey.Left };
        public const float ManaPerCycle = 1f;
        public const float ResetAfterSeconds = 1.5f; // 이만큼 쉬면 진행이 처음으로 (멈췄다 다시 치는 것은 새 바퀴)
    }

    public sealed class MeditationState
    {
        public int Index { get; private set; }
        public int Cycles { get; private set; }     // 이번 판 완료 바퀴 (결과·시험용)
        public float LastInputAt { get; private set; } = -100f;
        public float LastCycleAt { get; private set; } = -100f;
        public float LastMistakeAt { get; private set; } = -100f;

        // 키 하나. 한 바퀴를 마쳤으면 true (그때 마나 +1)
        public bool Press(PatternKey key, float now)
        {
            if (now - LastInputAt > MeditationRules.ResetAfterSeconds) Index = 0;
            LastInputAt = now;
            var seq = MeditationRules.Sequence;
            if (seq[Index] != key)
            {
                LastMistakeAt = now;
                Index = seq[0] == key ? 1 : 0; // 틀린 키가 첫 키(W)면 거기서 새로 시작
                return false;
            }
            Index++;
            if (Index < seq.Length) return false;
            Index = 0;
            Cycles++;
            LastCycleAt = now;
            return true;
        }

        public void Reset()
        {
            Index = 0;
            Cycles = 0;
            LastInputAt = LastCycleAt = LastMistakeAt = -100f;
        }
    }
}
