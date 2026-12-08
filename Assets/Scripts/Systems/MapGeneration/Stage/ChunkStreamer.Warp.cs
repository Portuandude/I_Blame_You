using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 워프석 (2026-12-08 자동 개발 가안, Chunks/WarpStoneRule).
    // 시작 방·마을·회복 샘 방에 워프석을 세우고, 가 본 워프석끼리 W로 오간다. 방 격자 모드만 (외길 모드는 없음).
    public partial class ChunkStreamer
    {
        private List<int> warpRooms;
        private readonly Dictionary<int, Vector2?> warpSpots = new Dictionary<int, Vector2?>();

        private List<int> WarpRooms
        {
            get
            {
                if (warpRooms != null) return warpRooms;
                warpRooms = new List<int>();
                if (rooms != null)
                    foreach (var room in rooms.Rooms)
                        if (WarpStoneRule.IsWarpRoom(room.Kind)) warpRooms.Add(room.Index);
                return warpRooms;
            }
        }

        // 워프석 자리 (바닥 위, 월드). 시작 방·샘 방은 가운데에서 오른쪽으로 비켜, 마을은 식당과 분수 사이. 설 곳이 없으면 null.
        private Vector2? WarpSpot(int index)
        {
            if (warpSpots.TryGetValue(index, out var cached)) return cached;
            var room = rooms.Rooms[index];
            int cols = RoomCols(index);
            int column = room.Kind == RoomKind.Village ? Mathf.RoundToInt(cols * WarpVillageAt) : cols / 2 + WarpSideOffset;
            var spot = FindStandSpot(index, column, headroom: 3);
            warpSpots[index] = spot;
            return spot;
        }

        private const float WarpVillageAt = 0.4f; // 마을: 식당(0.3)과 분수(0.5) 사이
        private const int WarpSideOffset = 6;     // 시작 방·샘 방: 가운데(플레이어 시작 자리·샘 보상)에서 오른쪽으로

        private void PlaceWarpStone(Transform root, int index)
        {
            if (rooms == null || !WarpStoneRule.IsWarpRoom(rooms.Rooms[index].Kind)) return;
            var spot = WarpSpot(index);
            if (!spot.HasValue) return;
            int from = index;
            WarpStone.Create(root, spot.Value, () => WarpDestinationName(from), () => WarpFrom(from));
        }

        // 미니맵 표시 (2026-12-08): 워프석이 실제로 선 방인지 (들어가 본 방만 돌을 세우므로 가 본 워프 방과 같다, 설 곳이 없던 방은 false).
        // 미니맵이 OnGUI마다 부르므로 자리 계산은 하지 않고 PlaceWarpStone이 만든 캐시만 본다.
        public bool HasWarpStone(int index) =>
            rooms != null && warpSpots.TryGetValue(index, out var spot) && spot.HasValue && WarpStoneRule.IsWarpRoom(rooms.Rooms[index].Kind);

        // 가 본 방 중 설 자리가 있는 곳만 (자리가 없으면 이름만 뜨고 W가 아무 일도 안 하던 것, 버그 점검 2026-12-09 MEDIUM)
        private System.Func<int, bool> warpReachable;
        private int WarpTarget(int from) =>
            WarpStoneRule.Next(WarpRooms, from, warpReachable ?? (warpReachable = i => HasVisited(i) && WarpSpot(i).HasValue));

        private string WarpDestinationName(int from)
        {
            if (rooms == null) return null;
            int to = WarpTarget(from);
            return to < 0 ? null : WarpStoneRule.Name(rooms.Rooms[to].Kind);
        }

        // from 방 워프석에서 다음 워프석 앞으로 옮긴다. 싸우는 중(문이 닫힌 구역)이거나 다른 방 돌이면 하지 않는다.
        private void WarpFrom(int from)
        {
            if (rooms == null || player == null || from != currentRoom || ArenaZone.Current != null) return;
            if (Time.time < doorReadyTime || IBlameYou.Core.RunStats.Ended) return; // 방을 막 넘어온 직후·결과 창에서는 안 감
            int to = WarpTarget(from);
            if (to < 0) return;
            var spot = WarpSpot(to);
            if (!spot.HasValue) return;

            currentRoom = to;
            DespawnOtherRoomEnemies();
            Refresh();
            var point = spot.Value + new Vector2(0f, SpawnLift); // 돌 자리 그대로 (설 수 있는 칸, 돌 앞 W 범위 안)
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.position = point;
            }
            player.position = new Vector3(point.x, point.y, player.position.z);
            var movement = player.GetComponent<IBlameYou.Player.PlayerMovement>();
            if (movement != null) movement.ResetAirborne();
            var recovery = player.GetComponent<FallRecovery>();
            if (recovery != null) recovery.SetSafePoint(new Vector3(point.x, point.y + 0.1f, 0f));
            EnterRoom(to);
            ScreenFlash.RoomFade();
            ManaRingFx.Create(player, Vector3.zero, WarpRingColor);
            GameAudio.PlaySfx("Blink", 0.8f);
            StageEvents.PostNotice($"워프 → {WarpStoneRule.Name(rooms.Rooms[to].Kind)}");
        }

        private static readonly Color WarpRingColor = new Color(0.78f, 0.62f, 1f, 0.85f);
    }
}
