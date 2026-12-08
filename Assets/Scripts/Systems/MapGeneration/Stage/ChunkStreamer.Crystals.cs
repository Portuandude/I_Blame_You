using System;
using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 방 이벤트 쌍둥이 수정 (2026-12-08 자동 개발 가안, Chunks/TwinCrystalRule·RoomEventRule.IsTwinCrystalRoom).
    // 좌우 전투 방 가운데 양옆(TwinCrystalRule.CrystalOffset칸)에 수정 둘을 띄운다. 공명시키면 골드(스테이지마다 늘어남)와 마나를 주고, 그 스테이지에서는 다시 나오지 않는다.
    public partial class ChunkStreamer
    {
        private readonly HashSet<int> crystalsSolved = new HashSet<int>();

        // 공명시킨 쌍둥이 수정 (업적·한마디)
        public static event Action TwinCrystalsSolved;

        private bool IsTwinCrystalRoom(int index) => rooms != null && RoomEventRule.IsTwinCrystalRoom(stage.Seed, rooms.Rooms[index]);

        // 미니맵: 들어가 본 방에 아직 공명시키지 않은 쌍둥이 수정이 남았는지
        // 실제로 놓인 방만 (자리를 못 찾아 안 놓였으면 점도 없음, 버그 점검 2026-12-09)
        public bool HasTwinCrystalsLeft(int index) => crystalsPlaced.Contains(index) && !crystalsSolved.Contains(index);
        private readonly HashSet<int> crystalsPlaced = new HashSet<int>();

        private void PlaceTwinCrystals(Transform root, int index)
        {
            if (crystalsSolved.Contains(index) || !IsTwinCrystalRoom(index)) return;
            int middle = RoomCols(index) / 2;
            var left = FindStandSpot(index, middle - TwinCrystalRule.CrystalOffset, true);
            var right = FindStandSpot(index, middle + TwinCrystalRule.CrystalOffset, true);
            if (!left.HasValue || !right.HasValue || Mathf.Abs(left.Value.x - right.Value.x) < 2f) return; // 둘이 겹치면 놓지 않음
            int room = index;
            crystalsPlaced.Add(index);
            TwinCrystal.Create(root, left.Value, right.Value, center => OnTwinCrystalsSolved(room, center));
        }

        private void OnTwinCrystalsSolved(int index, Vector3 center)
        {
            if (IBlameYou.Core.RunStats.Ended || PlayerDead()) return; // 결과 창·쓰러진 뒤 날아간 마법으로 보상을 받던 것 (버그 점검 2026-12-09)
            if (!crystalsSolved.Add(index)) return;
            int gold = IBlameYou.Core.RunGold.OnCoinPile(player, center, TwinCrystalRule.GoldFor(IBlameYou.Core.GameSession.Stage));
            var mana = player != null ? player.GetComponent<ManaSystem>() : null;
            if (mana != null) mana.Restore(TwinCrystalRule.ManaReward);
            StageEvents.PostNotice(gold > 0 ? $"수정이 공명했다! 골드 +{gold} · 마나 +{TwinCrystalRule.ManaReward:0}" : "수정이 공명했다!");
            IBlameYou.Core.RunStats.AddTwinCrystal();
            TwinCrystalsSolved?.Invoke();
        }

        private bool PlayerDead()
        {
            var health = player != null ? player.GetComponent<HealthSystem>() : null;
            return health == null || health.IsDead;
        }
    }
}
