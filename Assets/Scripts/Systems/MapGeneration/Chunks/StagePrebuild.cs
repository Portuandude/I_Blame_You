using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 씬 나누기 (I5, 2026-11-24 사람 결정 "게임 중 로딩 시간과 메모리를 가장 적게"): 스테이지 방 배치·방 지형을 미리 계산해 둔 것.
    // 쉼터 창이 열려 있는 동안 다음 스테이지 몫을 백그라운드 스레드에서 만들어 두고, "출발" 때 BuildWorld가 그대로 쓴다.
    // RoomLayout·RoomShaper는 정적 상태가 없는 순수 C#이라 다른 스레드에서 돌려도 된다 (UnityEngine 호출 없음).
    // 같은 (시드·목표 시간·스테이지)면 BuildWorld가 직접 만든 것과 똑같다 — StagePrebuildTests가 확인한다.
    public sealed class StagePrebuild
    {
        public readonly int Seed;           // 스테이지 맵 시드 (RunFlowRule.StageSeed 뒤)
        public readonly float TargetSeconds;
        public readonly int Stage;
        public readonly RoomLayoutData Layout;
        public readonly List<RoomGeometry> Geometries;
        public readonly int Invalid;        // 검증 실패한 방 수 (로그용)

        private StagePrebuild(int seed, float targetSeconds, int stage, RoomLayoutData layout, List<RoomGeometry> geometries, int invalid)
        {
            Seed = seed;
            TargetSeconds = targetSeconds;
            Stage = stage;
            Layout = layout;
            Geometries = geometries;
            Invalid = invalid;
        }

        public static StagePrebuild Build(int seed, float targetSeconds, int stage)
        {
            var layout = RoomLayout.Generate(seed, targetSeconds, stage);
            var geometries = new List<RoomGeometry>(layout.Rooms.Count);
            int invalid = 0;
            foreach (var room in layout.Rooms)
            {
                var geometry = RoomShaper.Build(seed, room);
                if (!geometry.Valid) invalid++;
                geometries.Add(geometry);
            }

            return new StagePrebuild(seed, targetSeconds, stage, layout, geometries, invalid);
        }

        // 미리 만든 것이 지금 만들 스테이지와 같은지. 목표 시간은 저장된 float 그대로 넘어오므로 같은 값이어야 한다.
        public bool Matches(int seed, float targetSeconds, int stage) => Seed == seed && Stage == stage && TargetSeconds == targetSeconds;
    }
}
