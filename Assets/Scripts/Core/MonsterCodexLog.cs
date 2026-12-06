using IBlameYou.Enemies;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 몬스터 도감 기록 (2026-12-06 자동 개발, 목록·글은 Chunks/MonsterCodexRule).
    // 적이 쓰러질 때(EnemyController.Killed) 종류별 쓰러뜨린 수를 PlayerPrefs에 더한다. 업적처럼 컴퓨터 하나에 하나, 개발자 모드는 따로,
    // 기능 테스트 모드는 세지 않는다. 보스가 되풀이해 부르는 소환 무리도 센다 (도감은 "만나 본 적"이라 골드와 다르다).
    // 처음 도감에 오르면 업적 통계 MonstersFound를 알린다. 온라인 친구 화면은 게임을 돌리지 않아 호스트 컴퓨터에만 쌓인다.
    public static class MonsterCodexLog
    {
        private const string KeyKills = "Codex.Monster.";

        private static bool Counting => !GameSession.FeatureTest;

        // 새 종류가 처음 도감에 올랐다 (아루·벨 한마디가 듣는다)
        public static event System.Action<StageEnemy> NewEntry;

        private static string Key(StageEnemy kind, bool dev) => KeyKills + kind + (dev ? ".Dev" : ".Normal");

        public static int Kills(StageEnemy kind, bool dev) => PlayerPrefs.GetInt(Key(kind, dev), 0);

        public static int FoundCount(bool dev) => MonsterCodexRule.FoundCount(kind => Kills(kind, dev));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            EnemyController.Killed -= OnKilled;
            EnemyController.Killed += OnKilled;
        }

        private static void OnKilled(EnemyController enemy, float experience)
        {
            if (enemy == null || !Counting) return;
            if (!MonsterCodexRule.TryKindFromObjectName(enemy.name, out var kind)) return;
            Record(kind, GameSession.DevMode);
        }

        public static void Record(StageEnemy kind, bool dev)
        {
            if (!Counting) return;
            int old = Kills(kind, dev);
            if (old >= int.MaxValue - 1) return;
            PlayerPrefs.SetInt(Key(kind, dev), old + 1);
            if (old > 0) return;
            // 새 종류가 도감에 올랐다: 오른쪽 위 알림, 업적 통계(최고 값)를 알리고 디스크에 바로 쓴다 (그 뒤 처치 수는 다음 저장 때 같이)
            if (MonsterCodexRule.TryGet(kind, out var entry)) AchievementToast.ShowNote(MonsterCodexRule.NewEntryTitle(entry), MonsterCodexRule.NewEntryBody);
            Achievements.Report(AchievementStat.MonstersFound, FoundCount(dev), dev);
            PlayerPrefs.Save();
            NewEntry?.Invoke(kind);
        }
    }
}
