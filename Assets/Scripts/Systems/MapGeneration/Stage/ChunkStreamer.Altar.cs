using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 방 이벤트 피의 제단 (2026-12-08 자동 개발 가안, Chunks/BloodAltarRule·RoomEventRule.IsBloodAltarRoom).
    // 좌우 전투 방 가운데에 제단을 세운다. 체력을 바치면 제단이 사라지고 그 자리에 유물 상자(기록 키 BloodAltarRule.RelicKey)가 떨어진다.
    // 바친 뒤 유물을 안 고르고 떠났다 돌아오면 상자가 남아 있다 (SpawnRelicChest가 takenRelics를 본다).
    public partial class ChunkStreamer
    {
        private readonly HashSet<int> altarsUsed = new HashSet<int>();
        private readonly Dictionary<int, Vector2> altarSpots = new Dictionary<int, Vector2>();

        // 피를 바쳤다 (업적·한마디)
        public static event System.Action BloodOffered;

        private bool IsBloodAltarRoom(int index) => rooms != null && RoomEventRule.IsBloodAltarRoom(stage.Seed, rooms.Rooms[index]);

        // 미니맵: 들어가 본 방에 아직 쓰지 않은 제단, 또는 바친 뒤 안 연 유물 상자가 있는지 (저주 상자·퍼즐 점과 같게)
        public bool HasBloodAltarLeft(int index) =>
            altarSpots.ContainsKey(index) && !takenRelics.Contains(BloodAltarRule.RelicKey(index));

        private void PlaceBloodAltar(Transform root, int index)
        {
            if (!IsBloodAltarRoom(index)) return;
            if (!altarSpots.TryGetValue(index, out var spot))
            {
                var found = FindStandSpot(index, RoomCols(index) / 2, avoidEnemies: true, headroom: 3);
                if (!found.HasValue) return;
                spot = found.Value;
                altarSpots[index] = spot;
            }
            int key = BloodAltarRule.RelicKey(index);
            if (altarsUsed.Contains(index) || takenRelics.Contains(key)) // 유물을 이미 골랐으면(기록만 되살아난 경우 포함) 제단을 다시 세우지 않는다
            {
                SpawnRelicChest(root, key, spot, false); // 이미 골랐으면 만들지 않는다
                return;
            }
            int room = index;
            BloodAltar.Create(root, spot, AltarCost, () => OfferBlood(root, room, spot));
        }

        private float AltarCost()
        {
            var health = player != null ? player.GetComponent<HealthSystem>() : null;
            return health != null ? BloodAltarRule.Cost(health.Max) : 0f;
        }

        private bool OfferBlood(Transform root, int index, Vector2 spot)
        {
            if (altarsUsed.Contains(index) || index != currentRoom || IBlameYou.Core.RunStats.Ended) return false;
            var health = player != null ? player.GetComponent<HealthSystem>() : null;
            if (health == null || health.IsDead || !BloodAltarRule.CanOffer(health.Current, health.Max)) return false;
            float cost = BloodAltarRule.Cost(health.Max);
            health.Drain(cost);
            altarsUsed.Add(index);
            DamageNumbers.ShowText(player.position + new Vector3(0f, 1.6f, 0f), $"-{cost:0}", new Color(0.95f, 0.25f, 0.3f), 0.8f);
            EffectLibrary.PlayHit(Element.Fire, new Vector3(spot.x, spot.y + 1f, 0f), 1.3f);
            GameAudio.PlaySfx("Hit", 0.7f);
            StageEvents.PostNotice("피를 바쳤다. 제단이 유물을 내놓는다...");
            if (root != null) SpawnRelicChest(root, BloodAltarRule.RelicKey(index), spot, true);
            BloodOffered?.Invoke();
            return true;
        }
    }
}
