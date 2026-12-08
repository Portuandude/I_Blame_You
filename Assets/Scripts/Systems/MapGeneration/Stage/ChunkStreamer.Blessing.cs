using IBlameYou.Player;
using UnityEngine;

namespace IBlameYou.Systems
{
    // ChunkStreamer 나눈 파일: 출발의 축복 (2026-12-09 자동 개발 가안, Player/Equipment/Data/StageBlessingRule, DraftFeature.StageBlessing).
    // 시작 방 가운데 왼쪽(워프석은 오른쪽)에 석상. W → A·B 선택지(몰래 고르기, 다르면 룰렛)로 시드가 정한 축복 셋 중 하나를 이번 스테이지 동안 받는다.
    // 받았는지는 플레이어에 붙은 StageBlessing으로 본다 (스테이지마다 플레이어를 새로 만들어 저절로 초기화).
    public partial class ChunkStreamer
    {
        private const int BlessingSideOffset = 6; // 시작 자리(가운데)에서 왼쪽으로
        private static readonly Color BlessingGlow = new Color(1f, 0.85f, 0.45f, 0.85f);
        private bool blessingWindowOpen;

        public static event System.Action<BlessingId> Blessed;

        private bool HasStageBlessing => player != null && StageBlessing.Has(player.gameObject);

        private void PlaceBlessingStatue(Transform root, int index)
        {
            if (rooms == null || rooms.Rooms[index].Kind != RoomKind.Start || !DraftFeatures.On(DraftFeature.StageBlessing)) return;
            var spot = FindStandSpot(index, RoomCols(index) / 2 - BlessingSideOffset, headroom: 3);
            if (!spot.HasValue) return;
            int room = index;
            PromptStone.Create(root, spot.Value, BlessingGlow, () => "[W] 출발의 축복", HasStageBlessing,
                () => BlessingBlockedReason(room) == null, () => BlessingBlockedReason(room), () => OpenBlessing(room));
        }

        private string BlessingBlockedReason(int index)
        {
            if (HasStageBlessing) return "이번 스테이지 축복은 이미 받았다";
            if (index != currentRoom || IBlameYou.Core.RunStats.Ended || blessingWindowOpen) return "지금은 쓸 수 없다";
            return null;
        }

        // 선택지 창을 열었으면 true (그 순간 석상이 꺼진다. 창은 늘 결과를 돌려준다 — 클리어·쓰러짐으로 닫히면 -1. 안 열리면 false라 다시 쓸 수 있다)
        private bool OpenBlessing(int index)
        {
            if (BlessingBlockedReason(index) != null) return false;
            var options = StageBlessingRule.OptionsFor(stage.Seed);
            blessingWindowOpen = StageEvents.RaiseChoice(StageBlessingRule.Title, StageBlessingRule.OptionTexts(options), null, result =>
            {
                blessingWindowOpen = false;
                if (result < 0 || result >= options.Length || player == null || IBlameYou.Core.RunStats.Ended) return;
                if (StageBlessing.Grant(player.gameObject, options[result]) == null) return;
                StageEvents.PostNotice($"축복을 받았다: {options[result].OptionText}");
                EffectLibrary.PlayHit(Element.Neutral, player.position + Vector3.up, 1.5f);
                GameAudio.PlaySfx("Pickup", 0.8f);
                Blessed?.Invoke(options[result].Id);
            });
            if (!blessingWindowOpen) StageEvents.PostNotice("축복 창을 열 수 없다 (다른 창이 열려 있음)");
            return blessingWindowOpen;
        }
    }
}
