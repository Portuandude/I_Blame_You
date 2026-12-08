using System;
using IBlameYou.Enemies;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 업적 세기·달성 (규칙과 목록은 Chunks/AchievementRule, 2026-11-24 사람 결정 I4: 업적 + 클라우드 저장, 스팀 등록 뒤 스팀에 붙인다).
    // 지금은 게임 안에서만: PlayerPrefs에 통계·달성을 남기고, 달성하면 화면 오른쪽 위 알림(AchievementToast), 도시 메뉴 "업적"에서 목록을 본다.
    // 저장은 캐릭터·슬롯과 상관없이 컴퓨터 하나에 하나 (스팀 업적처럼 계정 전체). 개발자 모드는 따로 세고(일반 모드 기록을 건드리지 않게),
    // 기능 테스트 모드는 세지 않는다. 마법·수정 탑은 캐릭터별 저장이라 업적은 가장 많이 한 캐릭터 기준. 온라인 친구 화면은 게임을 돌리지 않으므로 적 처치·클리어가 오지 않는다 (호스트 컴퓨터에만 쌓임).
    public static class Achievements
    {
        private const string KeyStat = "Ach.Stat.";
        private const string KeyDone = "Ach.Done.";

        // 새로 달성한 업적 (알림·나중에 스팀 SetAchievement가 듣는다)
        public static event Action<AchievementId> Unlocked;

        private static bool Counting => !GameSession.FeatureTest;

        private static string ModeKey(string key, bool dev) => key + (dev ? ".Dev" : ".Normal");

        public static int Stat(AchievementStat stat, bool dev) => PlayerPrefs.GetInt(ModeKey(KeyStat + stat, dev), 0);

        public static bool Has(AchievementId id, bool dev) => PlayerPrefs.GetInt(ModeKey(KeyDone + id, dev), 0) != 0;

        public static int UnlockedCount(bool dev)
        {
            int count = 0;
            foreach (var def in AchievementRule.All) if (Has(def.Id, dev)) count++;
            return count;
        }

        // 통계에 값을 알린다: 누적이면 더하고, 최고 값이면 큰 쪽을 남긴 뒤 새로 닿은 업적을 달성한다.
        public static void Report(AchievementStat stat, int value) => Report(stat, value, GameSession.DevMode);

        // dev: 값이 생긴 모드 (이어한 개발자 모드 런의 영혼석처럼 지금 설정과 다를 수 있다)
        public static void Report(AchievementStat stat, int value, bool dev)
        {
            if (!Counting || value <= 0) return;
            int old = Stat(stat, dev);
            int next = AchievementRule.Next(stat, old, value);
            if (next == old) return;
            PlayerPrefs.SetInt(ModeKey(KeyStat + stat, dev), next);
            bool any = false;
            foreach (var id in AchievementRule.Reached(stat, next))
            {
                if (Has(id, dev)) continue;
                PlayerPrefs.SetInt(ModeKey(KeyDone + id, dev), 1);
                any = true;
                Unlocked?.Invoke(id);
                AchievementToast.Show(AchievementRule.Get(id));
            }
            // 처치 수처럼 자주 오르는 값은 달성할 때만 디스크에 쓴다 (나머지는 다음 저장·종료 때 같이)
            if (any) PlayerPrefs.Save();
        }

        // 도감·도시처럼 SaveData가 이미 들고 있는 값은 거기서 다시 세어 알린다 (예전 저장에서 이미 넘은 것도 다음 기회에 달성되게).
        public static void SyncSaved()
        {
            if (!Counting) return;
            bool dev = GameSession.DevMode;
            Report(AchievementStat.Endings, EndingRule.SeenCount(SaveData.EndingsMask(dev)), dev);
            Report(AchievementStat.RelicsFound, RelicsFound(dev), dev);
            Report(AchievementStat.RunGold, SaveData.BestGold(dev), dev);
            Report(AchievementStat.Level, SaveData.BestLevel(dev), dev);
            Report(AchievementStat.SpellsLearned, SpellsLearned(dev), dev);
            Report(AchievementStat.TowerLevels, TowerLevels(dev), dev);
            Report(AchievementStat.GearFound, GearCodex.Count(SaveData.GearCodexMask(dev)), dev);
            Report(AchievementStat.MonstersFound, MonsterCodexLog.FoundCount(dev), dev);
        }

        public static int RelicsFound(bool dev)
        {
            long mask = SaveData.RelicCodexMask(dev);
            int count = 0;
            foreach (var id in RelicBook.All) if (RelicCodex.Has(mask, (int)id)) count++; // 빠진 유물(예전 저장)은 세지 않는다
            return count;
        }

        public static int SpellsLearned(bool dev)
        {
            int count = 0;
            foreach (var spell in SpellBook.Academy) if (SaveData.SpellLearned(spell.Id, dev)) count++;
            return count;
        }

        public static int TowerLevels(bool dev)
        {
            int total = 0;
            for (int i = 0; i < CrystalTowerRule.StatCount; i++) total += SaveData.TowerLevel((TowerStat)i, dev);
            return total;
        }

        // 적 처치·스테이지 돌파는 이벤트로 듣는다. 도메인 다시 불러오기를 끈 에디터에서 두 번 붙지 않게 먼저 뗀다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            EnemyController.Killed -= OnKilled;
            EnemyController.Killed += OnKilled;
            StageEvents.Cleared -= OnStageCleared;
            StageEvents.Cleared += OnStageCleared;
            NetSnare.Escaped -= OnNetEscaped;
            NetSnare.Escaped += OnNetEscaped;
            BombGoblinController.Defused -= OnBombDefused;
            BombGoblinController.Defused += OnBombDefused;
            BombGoblinController.BlastKilled -= OnBombBlastKilled;
            BombGoblinController.BlastKilled += OnBombBlastKilled;
            KoboldShamanController.HealInterrupted -= OnShamanDrumStopped;
            KoboldShamanController.HealInterrupted += OnShamanDrumStopped;
            BurrowKoboldController.Flushed -= OnBurrowFlushed;
            BurrowKoboldController.Flushed += OnBurrowFlushed;
            ForestBatController.ShotDownAloft -= OnBatShotDown;
            ForestBatController.ShotDownAloft += OnBatShotDown;
            AruMelee.ComboStruck -= OnComboStruck;
            AruMelee.ComboStruck += OnComboStruck;
            ArenaZone.FlawlessCleared -= OnFlawlessCleared;
            ArenaZone.FlawlessCleared += OnFlawlessCleared;
            Stalactite.EnemyCrushed -= OnEnemyCrushed;
            Stalactite.EnemyCrushed += OnEnemyCrushed;
            AruMelee.Parried -= OnParried;
            AruMelee.Parried += OnParried;
            ChunkStreamer.TwinCrystalsSolved -= OnTwinCrystals;
            ChunkStreamer.TwinCrystalsSolved += OnTwinCrystals;
            ChunkStreamer.BloodOffered -= OnBloodOffered;
            ChunkStreamer.BloodOffered += OnBloodOffered;
            ArenaZone.ChallengeCleared -= OnChallengeWon;
            ArenaZone.ChallengeCleared += OnChallengeWon;
            BountyMark.Claimed -= OnBountyClaimed;
            BountyMark.Claimed += OnBountyClaimed;
            ChunkStreamer.WishMade -= OnWishMade;
            ChunkStreamer.WishMade += OnWishMade;
            ElementReactions.Reacted -= OnElementReaction;
            ElementReactions.Reacted += OnElementReaction;
            FlameJetTrap.Doused -= OnTrapTamed;
            FlameJetTrap.Doused += OnTrapTamed;
            ArrowTrap.Plugged -= OnTrapTamed;
            ArrowTrap.Plugged += OnTrapTamed;
            IBlameYou.Puzzles.CounterSeal.Solved -= OnCounterSolved;
            IBlameYou.Puzzles.CounterSeal.Solved += OnCounterSolved;
            IBlameYou.Puzzles.LanternPuzzle.SolvedBeforeFade -= OnLanternSolvedBeforeFade;
            IBlameYou.Puzzles.LanternPuzzle.SolvedBeforeFade += OnLanternSolvedBeforeFade;
        }

        private static void OnKilled(EnemyController enemy, float experience)
        {
            if (enemy == null) return;
            Report(AchievementStat.Kills, 1);
            if (enemy is TreasureGoblinController) Report(AchievementStat.TreasureGoblins, 1);
            switch (RunGold.RankOf(enemy))
            {
                case EnemyRank.Elite:
                    Report(AchievementStat.EliteKills, 1);
                    if (enemy.GetComponent<EliteAffixMark>() != null) Report(AchievementStat.AffixElitesKilled, 1); // 스테이지 3~5 변이 정예
                    break;
                case EnemyRank.MidBoss: Report(AchievementStat.MidBossKills, 1); break;
            }
        }

        // 코볼트 그물에서 빠져나왔다 (쓰러져 풀린 것은 오지 않는다)
        private static void OnNetEscaped(float seconds)
        {
            Report(AchievementStat.NetEscapes, 1);
            if (AchievementRule.IsQuickNetEscape(seconds) && !NetSnare.LastEscapeBurned) Report(AchievementStat.QuickNetEscapes, 1);
        }

        private static void OnBombDefused() => Report(AchievementStat.BombsDefused, 1);
        private static void OnShamanDrumStopped() => Report(AchievementStat.ShamanDrumsStopped, 1);
        private static void OnBurrowFlushed() => Report(AchievementStat.BurrowsFlushed, 1);
        private static void OnBatShotDown() => Report(AchievementStat.BatsShotDownAloft, 1);
        private static void OnComboStruck(int count) => Report(AchievementStat.ComboStrikes, count);
        private static void OnFlawlessCleared() => Report(AchievementStat.FlawlessClears, 1);
        private static void OnEnemyCrushed() => Report(AchievementStat.TrapCrushes, 1);
        private static void OnParried(int count) => Report(AchievementStat.ArrowsParried, count);
        private static void OnChallengeWon() => Report(AchievementStat.ChallengesWon, 1);
        private static void OnBountyClaimed()
        {
            RunStats.AddBounty(); // 결과 창 줄 (판 몫)
            Report(AchievementStat.BountiesClaimed, 1);
        }
        private static void OnWishMade(WishOutcome outcome) => Report(AchievementStat.WishesMade, 1);
        private static void OnElementReaction(ElementReaction reaction)
        {
            RunStats.AddReaction(); // 결과 창 줄 (판 몫)
            Report(AchievementStat.ElementReactions, 1);
        }
        private static void OnBloodOffered() => Report(AchievementStat.BloodOfferings, 1);
        private static void OnTwinCrystals() => Report(AchievementStat.TwinCrystals, 1);
        private static void OnTrapTamed() => Report(AchievementStat.TrapsTamed, 1);

        private static void OnBombBlastKilled(int count) => Report(AchievementStat.BombBlastKills, count);

        private static void OnCounterSolved(bool hinted)
        {
            if (!hinted) Report(AchievementStat.CounterNoHint, 1);
        }

        private static void OnLanternSolvedBeforeFade() => Report(AchievementStat.FadingLanternsSolved, 1);

        // 출구를 밟아 스테이지를 끝냈다 (StageExit). 기능 테스트 F11은 Counting이 거른다.
        private static void OnStageCleared() => Report(AchievementStat.StageCleared, GameSession.Stage);
    }
}
