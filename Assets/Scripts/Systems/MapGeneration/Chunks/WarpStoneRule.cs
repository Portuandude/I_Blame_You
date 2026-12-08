using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 워프석 (2026-12-08 자동 개발 가안, 던그리드식 빠른 이동): 방 격자 스테이지의 시작 방·마을·회복 샘 방에 워프석이 하나씩 선다.
    // 한 번 들어가 본 방의 워프석끼리 오갈 수 있다 — 워프석 앞에서 W를 누르면 "다음" 워프석(방 번호 순으로 돌아감)으로 옮긴다.
    // 주 경로가 없는 5×4 격자라 마을·샘에 다시 가려면 먼 길을 되짚어야 하던 것을 덜어 준다. 전투 방에는 두지 않는다.
    public static class WarpStoneRule
    {
        public static bool IsWarpRoom(RoomKind kind) =>
            DraftFeatures.On(DraftFeature.WarpStones) && (kind == RoomKind.Start || kind == RoomKind.Village || kind == RoomKind.Spring);

        // 지금 방(current)에서 W를 누르면 갈 곳: 가 본 워프 방(warpRooms 중 visited) 가운데 current 다음 번호, 끝이면 처음으로.
        // 갈 곳이 없으면(가 본 다른 워프 방 없음) -1. warpRooms는 오름차순이 아니어도 된다.
        public static int Next(IList<int> warpRooms, int current, System.Func<int, bool> visited)
        {
            if (warpRooms == null) return -1;
            int best = -1, lowest = -1;
            foreach (int room in warpRooms)
            {
                if (room == current || (visited != null && !visited(room))) continue;
                if (lowest < 0 || room < lowest) lowest = room;
                if (room > current && (best < 0 || room < best)) best = room;
            }
            return best >= 0 ? best : lowest;
        }

        public static string Name(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Start: return "시작 방";
                case RoomKind.Village: return "마을";
                case RoomKind.Spring: return "회복 샘";
                default: return "워프석";
            }
        }
    }
}
