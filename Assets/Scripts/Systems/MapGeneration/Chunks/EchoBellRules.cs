using System;
using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 퍼즐 방 "메아리 종" (2026-12-08 자동 개발 가안, DraftFeature.EchoBellPuzzle): 방 안 종 넷이 가락(Length개 음)을 한 번 들려준다.
    // 같은 순서로 종을 치면 풀린다. 낮은 종 둘(따뜻한 빛)은 아루의 베기로만, 높은 종 둘(차가운 빛)은 벨의 마법 탄으로만 울린다
    // — 둘이 번갈아 쳐야 하는 협동 기억 퍼즐. 틀리면 처음부터 (가락을 다시 들려줌). 가운데 악보 돌을 치면 언제든 다시 듣는다.
    // 종 자리: 바닥 종(4열) · 가운데 발판 위 종(11열, 바닥 + 2) · 높은 발판 오른쪽 허공 종(23열, 바닥 + 4) · 오른쪽 바닥 허공 종(27열).
    // UnityEngine 없이 EditMode 테스트로 고정한다. 씬은 Puzzles/EchoBellPuzzle, 지형은 ChunkGenerator.Puzzles.
    public static class EchoBellRules
    {
        public const int BellCount = 4;
        public const int Length = 4;
        public static readonly int[] BellX = { 4, 11, 23, 27 };
        public static readonly int[] BellRise = { 0, 2, 4, 0 };       // 서는 칸 기준 (발판은 등불 순서 방과 같은 자리)
        public static readonly float[] Pitch = { 0.75f, 0.9f, 1.12f, 1.35f };
        public const int MuralX = 29;
        public const int ChestX = 16;

        // 낮은 종(0·1)은 베기, 높은 종(2·3)은 마법
        public static CrystalHit Requires(int bell) => bell < 2 ? CrystalHit.Melee : CrystalHit.Magic;

        // 가락: 같은 종이 잇달아 나오지 않고, 베기 종과 마법 종이 모두 들어간다.
        public static int[] Melody(Random rng)
        {
            var notes = new int[Length];
            for (int attempt = 0; attempt < 32; attempt++)
            {
                int last = -1;
                bool melee = false, magic = false;
                for (int i = 0; i < Length; i++)
                {
                    int bell;
                    do bell = rng.Next(BellCount); while (bell == last);
                    notes[i] = bell;
                    last = bell;
                    if (Requires(bell) == CrystalHit.Melee) melee = true; else magic = true;
                }
                if (melee && magic) return notes;
            }
            return new[] { 0, 2, 1, 3 };
        }
    }

    public enum EchoRing
    {
        Ignored,  // 그 종을 울리지 못하는 쪽이 쳤다 (베기 종을 마법으로 등) — 가락은 그대로
        Advanced, // 맞는 다음 음
        Wrong,    // 틀린 종 → 처음부터
        Solved    // 마지막 음까지 맞음
    }

    // 지금까지 맞게 친 음 수를 기억하고 판정한다. 풀린 뒤에는 Ignored.
    public class EchoSequence
    {
        private readonly int[] melody;

        public EchoSequence(IList<int> melody)
        {
            this.melody = new int[melody.Count];
            for (int i = 0; i < melody.Count; i++) this.melody[i] = melody[i];
        }

        public int Progress { get; private set; }
        public bool Solved { get; private set; }
        public int Length => melody.Length;
        public int NoteAt(int i) => melody[i];

        public EchoRing Ring(int bell, CrystalHit kind)
        {
            if (Solved || bell < 0 || bell >= EchoBellRules.BellCount) return EchoRing.Ignored;
            if (EchoBellRules.Requires(bell) != kind) return EchoRing.Ignored;
            if (melody.Length == 0) return EchoRing.Ignored;
            if (melody[Progress] != bell)
            {
                Progress = 0;
                return EchoRing.Wrong;
            }
            Progress++;
            if (Progress < melody.Length) return EchoRing.Advanced;
            Solved = true;
            return EchoRing.Solved;
        }

        public void Reset() => Progress = 0;

        // 이미 푼 방을 다시 불러올 때 (가락을 다시 들려주지 않고, 종도 더 반응하지 않는다)
        public void MarkSolved()
        {
            Solved = true;
            Progress = melody.Length;
        }
    }
}
