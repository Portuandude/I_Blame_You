using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 방 이벤트 도전 석판 (2026-12-08 자동 개발 가안, Chunks/ChallengeTabletRule·RoomEventRule.IsChallengeTabletRoom).
    // 좌우 일반 전투 방 가운데(전투 구역 밖)에 석판. W → A·B 선택지(몰래 고르기, 다르면 룰렛). 도전하면 그 방의 아직 싸우지 않은 전투 구역에
    // 적 체력 배율과 돌파 골드를 건다. 방을 다시 불러와도(구역을 새로 만듦) challengeAccepted로 다시 건다. 석판은 방마다 한 번.
    public partial class ChunkStreamer
    {
        private readonly HashSet<int> tabletsUsed = new HashSet<int>();
        private readonly HashSet<int> challengeAccepted = new HashSet<int>();
        private readonly List<ArenaZone> zoneScratch = new List<ArenaZone>();
        private readonly HashSet<int> tabletsPlaced = new HashSet<int>(); // 실제로 놓인 방 (미니맵 점)

        private bool IsChallengeTabletRoom(int index) => rooms != null && RoomEventRule.IsChallengeTabletRoom(stage.Seed, rooms.Rooms[index]);

        // 미니맵: 들어가 본 방에 아직 쓰지 않은 도전 석판이 있는지 (싸움을 끝낸 방은 셈하지 않음)
        public bool HasChallengeTabletLeft(int index) =>
            tabletsPlaced.Contains(index) && !tabletsUsed.Contains(index) && !clearedArenas.Contains(index);

        private void PlaceChallengeTablet(Transform root, int index)
        {
            if (!IsChallengeTabletRoom(index)) return;
            if (challengeAccepted.Contains(index)) ApplyChallenge(index); // 다시 불러온 방: 새 구역에 다시 건다
            var spot = FindStandSpot(index, RoomCols(index) / 2, avoidEnemies: true, headroom: 3);
            if (!spot.HasValue) return;
            int room = index;
            tabletsPlaced.Add(index);
            ChallengeTablet.Create(root, spot.Value, tabletsUsed.Contains(index) || clearedArenas.Contains(index),
                () => CanChallenge(room), () => OpenChallenge(room));
        }

        // 그 방 전투 구역이 모두 아직 문이 닫히지 않았고 돌파되지 않았는지
        private bool CanChallenge(int index)
        {
            if (index != currentRoom || tabletsUsed.Contains(index) || clearedArenas.Contains(index)) return false;
            if (!ArenaZonesIn(index)) return false;
            foreach (var zone in zoneScratch)
                if (zone.IsLocked || zone.IsCleared) return false;
            return true;
        }

        private bool ArenaZonesIn(int index)
        {
            zoneScratch.Clear();
            if (!loaded.TryGetValue(index, out var root) || root == null) return false;
            root.GetComponentsInChildren(zoneScratch);
            return zoneScratch.Count > 0;
        }

        private bool OpenChallenge(int index)
        {
            if (!CanChallenge(index)) return false;
            int stageNumber = IBlameYou.Core.GameSession.Stage;
            bool opened = StageEvents.RaiseChoice("도전 석판", ChallengeTabletRule.Options(stageNumber), null, result =>
            {
                if (result == ChallengeTabletRule.AcceptChoice && CanChallenge(index))
                {
                    challengeAccepted.Add(index);
                    ApplyChallenge(index);
                    StageEvents.PostNotice("도전을 받아들였다! 이 방 적이 단단해진다");
                    GameAudio.PlaySfx("ArenaLock", 0.5f);
                }
                else StageEvents.PostNotice(result == ChallengeTabletRule.AcceptChoice ? "도전 석판: 이미 싸움이 시작됐다" : "석판을 지나쳤다");
            });
            if (opened) tabletsUsed.Add(index);
            else StageEvents.PostNotice("도전 석판: 다른 창을 닫고 다시 눌러 주세요");
            return opened;
        }

        private void ApplyChallenge(int index)
        {
            if (!ArenaZonesIn(index)) return;
            int gold = ChallengeTabletRule.GoldFor(IBlameYou.Core.GameSession.Stage);
            bool first = true;
            foreach (var zone in zoneScratch)
            {
                if (zone.IsLocked || zone.IsCleared) continue;
                zone.HealthMultiplier = ChallengeTabletRule.HealthMultiplier;
                zone.ChallengeGold = first && !clearedArenas.Contains(index) ? gold : 0; // 구역이 여럿이어도 골드는 한 번 (앞 구역을 돌파했으면 없음)
                first = false;
            }
        }
    }
}
