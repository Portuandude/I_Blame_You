using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 방 이벤트 소원 우물 (2026-12-09 자동 개발 가안, Chunks/WishingWellRule·RoomEventRule.IsWishingWellRoom).
    // 세로 전투 방 바닥에 우물. W로 골드를 던지면 그 방에 정해진 소원(회복·마나·대박·꽝)이 이뤄진다. 싸우는 중(문이 닫힘)엔 못 쓴다. 방마다 한 번.
    public partial class ChunkStreamer
    {
        private readonly HashSet<int> wellsUsed = new HashSet<int>();

        // 소원을 빌었다 (업적·한마디). 무슨 소원이었는지 함께
        public static event System.Action<WishOutcome> WishMade;

        private bool IsWishingWellRoom(int index) => rooms != null && RoomEventRule.IsWishingWellRoom(stage.Seed, rooms.Rooms[index]);

        // 미니맵: 들어가 본 방에 아직 쓰지 않은 우물이 있는지
        public bool HasWishingWellLeft(int index) => wellsPlaced.Contains(index) && !wellsUsed.Contains(index);
        private readonly HashSet<int> wellsPlaced = new HashSet<int>(); // 실제로 놓인 방 (미니맵 점)

        private void PlaceWishingWell(Transform root, int index)
        {
            if (!IsWishingWellRoom(index)) return;
            // 세로 방 바닥 구멍(가운데)을 피해 왼쪽. 바닥이 전투 구역이라 적 자리를 못 피하면 그냥 바닥 아무 데나
            int center = RoomCols(index) / 2 - 6;
            var spot = FindStandSpot(index, center, avoidEnemies: true, headroom: 3) ?? FindStandSpot(index, center, avoidEnemies: false, headroom: 3);
            if (!spot.HasValue) return;
            int room = index;
            wellsPlaced.Add(index);
            int cost = WishingWellRule.Cost(IBlameYou.Core.GameSession.Stage);
            WishingWell.Create(root, spot.Value, cost, wellsUsed.Contains(index),
                () => WellBlockedReason(room, cost) == null, () => WellBlockedReason(room, cost), () => MakeWish(room, cost, spot.Value));
        }

        // 쓸 수 없는 까닭 (쓸 수 있으면 null)
        private string WellBlockedReason(int index, int cost)
        {
            if (index != currentRoom || wellsUsed.Contains(index) || IBlameYou.Core.RunStats.Ended) return "지금은 소원을 빌 수 없다";
            if (ArenaZone.Current != null) return "싸우는 중에는 소원을 빌 수 없다";
            if (IBlameYou.Core.RunStats.Gold - IBlameYou.Core.RunGold.InFlight < cost) return $"골드가 모자라다 (골드 {cost})";
            return null;
        }

        private bool MakeWish(int index, int cost, Vector2 spot)
        {
            if (WellBlockedReason(index, cost) != null) return false;
            if (!IBlameYou.Core.RunStats.TrySpendGold(cost, IBlameYou.Core.RunGold.InFlight)) return false;
            wellsUsed.Add(index);
            int stageNumber = IBlameYou.Core.GameSession.Stage;
            var outcome = WishingWellRule.Outcome(stage.Seed, index);
            var water = new Vector3(spot.x, spot.y + 0.8f, 0f);
            EffectLibrary.PlayHit(Element.Water, water, 1.1f);
            GameAudio.PlaySfx("CoinPile", 0.4f);
            switch (outcome)
            {
                case WishOutcome.Heal:
                    HealPlayer(WishingWellRule.HealRatio, null);
                    break;
                case WishOutcome.Mana:
                    var mana = player != null ? player.GetComponent<ManaSystem>() : null;
                    if (mana != null) mana.Restore(mana.Max);
                    GameAudio.PlaySfx("Pickup", 0.7f);
                    break;
                case WishOutcome.Jackpot:
                    IBlameYou.Core.RunGold.OnCoinPile(player, water + Vector3.up * 0.5f, WishingWellRule.JackpotGold(stageNumber));
                    VfxPlayer.ClearBurst(water + Vector3.up);
                    break;
            }
            StageEvents.PostNotice(WishingWellRule.Notice(outcome, stageNumber));
            WishMade?.Invoke(outcome);
            return true;
        }
    }
}
