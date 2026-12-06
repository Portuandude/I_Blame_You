using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 방 이벤트 업적 (2026-12-06): 퍼즐 방 풀기·저주 상자 풀기·매복 돌파 수를 스테이지의 방 이벤트 기록(ChunkStreamer.EventTally)에서 읽어 업적 통계에 더한다.
    // 풀이 지점(ChunkStreamer.cs 등)을 고치지 않고, 방을 옮길 때와 스테이지를 마칠 때 기록을 다시 세어 늘어난 만큼만 알린다.
    // 스테이지를 찾은 순간의 기록이 기준이라 이어하기로 되살린 매복 돌파는 다시 세지 않는다. 퍼즐·저주 상자는 이어하기가 풀이를 저장하지 않아
    // 방이 다시 풀리지 않은 채로 돌아오므로, 이어한 뒤 다시 풀면 한 번 더 센다 (다시 푼 것이라 그대로 둔다, 리뷰 MEDIUM).
    // 풀고 그 방을 떠나기 전에 쓰러지면 세지 않는다 (가안).
    // 기능 테스트는 Achievements가 거른다. 온라인 친구 화면은 판을 돌리지 않는다.
    public class RoomEventAchievements : MonoBehaviour
    {
        private const float SearchInterval = 1f;

        private ChunkStreamer streamer;
        private int puzzles, cursed, ambushes; // 마지막으로 알린 기록
        private float nextSearch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<RoomEventAchievements>() != null) return;
            var go = new GameObject("RoomEventAchievements");
            DontDestroyOnLoad(go);
            go.AddComponent<RoomEventAchievements>();
        }

        private void OnEnable() => StageEvents.Cleared += OnCleared;

        private void OnDisable()
        {
            StageEvents.Cleared -= OnCleared;
            if (streamer != null) streamer.RoomEntered -= OnRoomEntered;
        }

        private void Update()
        {
            if (streamer != null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + SearchInterval;
            var found = FindFirstObjectByType<ChunkStreamer>();
            if (found == null || !found.IsRoomMode) return;
            streamer = found;
            streamer.RoomEntered += OnRoomEntered;
            var tally = streamer.EventTally(); // 기준 (이어하기로 되살린 기록)
            puzzles = tally.PuzzleSolved;
            cursed = tally.CursedSolved;
            ambushes = tally.AmbushCleared;
        }

        private void OnRoomEntered(int index) => Sync();

        private void OnCleared() => Sync();

        private void Sync()
        {
            if (streamer == null) return;
            var tally = streamer.EventTally();
            Achievements.Report(AchievementStat.PuzzlesSolved, AchievementRule.Gain(puzzles, tally.PuzzleSolved));
            Achievements.Report(AchievementStat.CursedChests, AchievementRule.Gain(cursed, tally.CursedSolved));
            Achievements.Report(AchievementStat.Ambushes, AchievementRule.Gain(ambushes, tally.AmbushCleared));
            puzzles = Mathf.Max(puzzles, tally.PuzzleSolved);
            cursed = Mathf.Max(cursed, tally.CursedSolved);
            ambushes = Mathf.Max(ambushes, tally.AmbushCleared);
        }
    }
}
