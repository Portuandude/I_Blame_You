using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 업적 (2026-11-24 사람 결정 I4 "업적 + 클라우드 저장, 리더보드 없음, 스팀 등록 뒤 붙인다").
    // 스팀에 붙이기 전에 게임 안에서 먼저 세고 보여 준다 (도시 메뉴 "업적", 달성하면 화면 오른쪽 위 알림 — Core/Achievements).
    // 목록·목표 수는 가안 (사람 확인 전). 숨은 능력치(선악도·인과율)는 드러나지 않게 업적으로 만들지 않는다 (B0 7번 "숫자·힌트 없음").
    // SteamName은 나중에 Steamworks 업적 API 이름으로 쓴다 (바꾸면 스팀 쪽 등록도 같이 바꿔야 한다).
    public enum AchievementStat
    {
        Kills,          // 쓰러뜨린 적 (누적)
        EliteKills,     // 정예 (누적)
        MidBossKills,   // 중간보스 (누적, 쌍둥이 기사는 한 마리씩 센다)
        TreasureGoblins,// 잡은 보물 고블린 (누적)
        StageCleared,   // 돌파한 가장 높은 스테이지 번호
        Endings,        // 본 서로 다른 엔딩 수
        RelicsFound,    // 유물 도감에 오른 유물 수 (지금 후보 26종 기준)
        RunGold,        // 한 판에 모은 골드 최고
        Level,          // 한 판에 오른 레벨 최고
        SpellsLearned,  // 아카데미에서 배운 마법 수
        TowerLevels,    // 수정 탑에 바친 단계 합
        SoulStones,     // 쌓은 영혼석 (누적, 쓴 것과 상관없이)
        Choices,        // 끝까지 고른 A·B 선택지 (누적)
        SplitChoices,   // 그중 둘이 다르게 골라 룰렛이 정한 것 (누적)
        GearFound,      // 장비 도감에 오른 장비 수 (2026-12-06, 지금 30종 기준)
        PuzzlesSolved,  // 푼 퍼즐 방 (누적, 등불 순서·거울 룬·바람 상자 — 2026-12-06)
        CursedChests,   // 이긴 저주 상자 (누적)
        Ambushes,       // 돌파한 매복 방 (누적)
        MonstersFound,  // 몬스터 도감에 오른 종류 수 (2026-12-06, MonsterCodexRule.Total 기준)
        NetEscapes,     // 코볼트 그물에서 빠져나온 횟수 (누적, 2026-12-06)
        QuickNetEscapes,// 그중 QuickNetSeconds 안에 빠져나온 횟수 (누적)
        BombsDefused,   // 물 마법으로 끈 폭탄 고블린 도화선 (누적, 2026-12-06)
        BombBlastKills, // 폭탄 고블린 폭발로 쓰러진 다른 적 (누적, 2026-12-06)
        CounterNoHint,  // 힌트(벽화 깜빡임) 없이 푼 상성 금고 (누적, 2026-12-06)
        FadingLanternsSolved, // 꺼지는 등불(스테이지 3부터, LanternFadeRule)을 시간 안에 다 켠 퍼즐 (누적, 2026-12-06)
        ShamanDrumsStopped,   // 불 마법으로 코볼트 주술사의 치유 북을 끊은 횟수 (누적, 2026-12-07)
        BurrowsFlushed,       // 물 마법으로 땅굴 코볼트를 끌어낸 횟수 (누적, 2026-12-07)
        AffixElitesKilled,    // 스테이지 3~5 변이 정예(날쌘·단단한·성난)를 쓰러뜨린 수 (누적, 2026-12-07)
        BatsShotDownAloft,    // 맴도는 덤불 박쥐를 쓰러뜨린 수 (누적, 2026-12-07)
        ComboStrikes,         // 아루 연계 베기(벨 마법이 막 맞은 적을 벰) 횟수 (누적, 2026-12-07)
        FlawlessClears,       // 피해 없이 돌파한 전투 구역 (누적, 2026-12-08 FlawlessClearRule)
        TrapCrushes,          // 떨어진 종유석·통나무로 쓰러뜨린 적 (누적, 2026-12-08 StalactiteShotRule)
        ArrowsParried,        // 아루 베기로 쳐낸 적 화살·그물 (누적, 2026-12-08)
        TrapsTamed,           // 물로 끈 분출구 + 흙으로 막은 화살 발사대 (누적, 2026-12-08)
        TwinCrystals,         // 공명시킨 쌍둥이 수정 (누적, 2026-12-08 TwinCrystalRule)
        BloodOfferings,       // 피의 제단에 피를 바친 횟수 (누적, 2026-12-08 BloodAltarRule)
        ChallengesWon,        // 도전 석판으로 건 싸움을 돌파한 횟수 (누적, 2026-12-08 ChallengeTabletRule)
        BountiesClaimed,      // 제한 시간 안에 쓰러뜨린 현상금 표적 (누적, 2026-12-09 BountyRule)
        WishesMade,           // 소원 우물에 골드를 던진 횟수 (누적, 2026-12-09 WishingWellRule)
        ElementReactions,     // 터뜨린 속성 반응 (누적, 2026-12-09 ElementReactionRule)
    }

    public enum AchievementId
    {
        FirstHunt, Hunter, Exterminator,
        EliteHunter, MidBossDown,
        GoblinCatcher, GoblinRegular,
        Stage1, Stage3, Stage5,
        Stage2, Stage4, // 2026-12-06 더함 (저장 키가 이름이라 뒤에 붙여도 된다)
        FirstPuzzle, Detective, CurseBreaker, AmbushSurvivor,
        FirstEnding, AllEndings,
        RelicCollector, RelicCodex,
        RichRun, Level10,
        Scholar, FirstOffering, TowerRestored,
        SoulHoarder,
        FirstChoice, FirstSplit, RouletteRegular,
        GearCollector, GearCodexDone,
        MonsterWatcher, MonsterCodexDone, // 2026-12-06 몬스터 도감
        NetEscape, NetMaster, QuickNet,   // 2026-12-06 코볼트 그물
        Firefighter, BlastBuddy, AffinityScholar, // 2026-12-06 폭탄 고블린·상성 금고
        BeforeItFades, // 2026-12-06 꺼지는 등불
        DrumStopper, // 2026-12-07 코볼트 주술사 (저장 번호가 밀리지 않게 늘 맨 뒤에 더한다)
        Plumber,     // 2026-12-07 땅굴 코볼트
        AffixHunter, // 2026-12-07 정예 변이
        SkyWatcher,  // 2026-12-07 덤불 박쥐
        InSync,      // 2026-12-07 연계 베기
        Untouched,   // 2026-12-08 무피해 돌파
        HeadsUp,     // 2026-12-08 종유석·통나무로 쓰러뜨림
        Swordsman,   // 2026-12-08 화살 쳐내기
        Resonance,   // 2026-12-08 쌍둥이 수정
        BloodPrice,  // 2026-12-08 피의 제단
        Daredevils,  // 2026-12-08 도전 석판
        BountyHunters, // 2026-12-09 현상금 표적
        WellWishers,   // 2026-12-09 소원 우물
        Alchemists,    // 2026-12-09 속성 반응
    }

    public struct AchievementDefinition
    {
        public AchievementId Id;
        public string Name;
        public string Description;
        public AchievementStat Stat;
        public int Target;
        public string SteamName;

        public AchievementDefinition(AchievementId id, string name, string description, AchievementStat stat, int target, string steamName)
        {
            Id = id;
            Name = name;
            Description = description;
            Stat = stat;
            Target = target;
            SteamName = steamName;
        }
    }

    public static class AchievementRule
    {
        public const int RelicTotal = 26;   // RelicBook.All.Length (2026-11-24 유물 26종, 테스트가 같은지 본다)
        public const int AcademyTotal = 8;  // SpellBook.Academy.Length (아카데미 8개 마법)
        public const int GearTotal = 30;    // EquipmentBook.All.Count (부위마다 10종, 테스트가 같은지 본다)
        public static int MonsterTotal => MonsterCodexRule.Total; // 몬스터 도감 종류 수 (같은 어셈블리라 바로 읽는다)

        // 화면 순서 = 이 배열 순서. 번호(enum)는 저장 키가 이름이라 순서를 바꿔도 된다.
        public static readonly AchievementDefinition[] All =
        {
            new AchievementDefinition(AchievementId.FirstHunt, "첫 사냥", "적을 처음으로 쓰러뜨린다", AchievementStat.Kills, 1, "IBY_FIRST_HUNT"),
            new AchievementDefinition(AchievementId.Hunter, "괴물 사냥꾼", "적 100마리를 쓰러뜨린다", AchievementStat.Kills, 100, "IBY_HUNTER"),
            new AchievementDefinition(AchievementId.Exterminator, "천 마리의 원망", "적 1000마리를 쓰러뜨린다", AchievementStat.Kills, 1000, "IBY_EXTERMINATOR"),
            new AchievementDefinition(AchievementId.EliteHunter, "정예 격파", "정예를 처음으로 쓰러뜨린다", AchievementStat.EliteKills, 1, "IBY_ELITE"),
            new AchievementDefinition(AchievementId.MidBossDown, "중간 점검", "중간보스를 처음으로 쓰러뜨린다", AchievementStat.MidBossKills, 1, "IBY_MIDBOSS"),
            new AchievementDefinition(AchievementId.GoblinCatcher, "도둑 잡기", "보물 고블린을 잡는다", AchievementStat.TreasureGoblins, 1, "IBY_GOBLIN"),
            new AchievementDefinition(AchievementId.GoblinRegular, "고블린 단골손님", "보물 고블린을 10번 잡는다", AchievementStat.TreasureGoblins, 10, "IBY_GOBLIN_10"),
            new AchievementDefinition(AchievementId.FirstPuzzle, "수수께끼 풀이", "퍼즐 방을 처음으로 푼다", AchievementStat.PuzzlesSolved, 1, "IBY_PUZZLE_1"),
            new AchievementDefinition(AchievementId.Detective, "명탐정 둘", "퍼즐 방을 20번 푼다", AchievementStat.PuzzlesSolved, 20, "IBY_PUZZLE_20"),
            new AchievementDefinition(AchievementId.CurseBreaker, "저주 따위", "저주받은 상자를 깨운 적을 물리친다", AchievementStat.CursedChests, 1, "IBY_CURSE_1"),
            new AchievementDefinition(AchievementId.AmbushSurvivor, "매복은 안 통해", "매복 방을 돌파한다", AchievementStat.Ambushes, 1, "IBY_AMBUSH_1"),
            new AchievementDefinition(AchievementId.Stage1, "첫 스테이지 돌파", "스테이지 1을 돌파한다", AchievementStat.StageCleared, 1, "IBY_STAGE_1"),
            new AchievementDefinition(AchievementId.Stage2, "숲을 빠져나오다", "스테이지 2(숲)를 돌파한다", AchievementStat.StageCleared, 2, "IBY_STAGE_2"),
            new AchievementDefinition(AchievementId.Stage3, "반환점", "스테이지 3을 돌파한다", AchievementStat.StageCleared, 3, "IBY_STAGE_3"),
            new AchievementDefinition(AchievementId.Stage4, "거의 다 왔다", "스테이지 4를 돌파한다", AchievementStat.StageCleared, 4, "IBY_STAGE_4"),
            new AchievementDefinition(AchievementId.Stage5, "끝까지 같이", "스테이지 5를 돌파한다", AchievementStat.StageCleared, 5, "IBY_STAGE_5"),
            new AchievementDefinition(AchievementId.FirstEnding, "첫 결말", "엔딩을 처음으로 본다", AchievementStat.Endings, 1, "IBY_ENDING_1"),
            new AchievementDefinition(AchievementId.AllEndings, "모든 갈림길", "서로 다른 엔딩을 모두 본다", AchievementStat.Endings, EndingRule.DistinctEndingCount, "IBY_ENDING_ALL"),
            new AchievementDefinition(AchievementId.RelicCollector, "유물 수집가", "유물 13종을 도감에 올린다", AchievementStat.RelicsFound, 13, "IBY_RELIC_13"),
            new AchievementDefinition(AchievementId.RelicCodex, "유물 도감 완성", $"유물 {RelicTotal}종을 모두 도감에 올린다", AchievementStat.RelicsFound, RelicTotal, "IBY_RELIC_ALL"),
            new AchievementDefinition(AchievementId.GearCollector, "옷장 정리", "장비 12종을 껴 보아 장비 도감에 올린다", AchievementStat.GearFound, 12, "IBY_GEAR_12"),
            new AchievementDefinition(AchievementId.GearCodexDone, "장비 도감 완성", $"장비 {GearTotal}종을 모두 껴 본다", AchievementStat.GearFound, GearTotal, "IBY_GEAR_ALL"),
            new AchievementDefinition(AchievementId.MonsterWatcher, "몬스터 관찰 일기", "서로 다른 적 8종을 쓰러뜨려 몬스터 도감에 올린다", AchievementStat.MonstersFound, 8, "IBY_MONSTER_8"),
            new AchievementDefinition(AchievementId.MonsterCodexDone, "몬스터 도감 완성", $"몬스터 도감 {MonsterTotal}종을 모두 채운다", AchievementStat.MonstersFound, MonsterTotal, "IBY_MONSTER_ALL"),
            new AchievementDefinition(AchievementId.NetEscape, "그물 따위", "코볼트 그물에서 처음 빠져나온다", AchievementStat.NetEscapes, 1, "IBY_NET_1"),
            new AchievementDefinition(AchievementId.NetMaster, "탈출 전문가", "코볼트 그물에서 20번 빠져나온다", AchievementStat.NetEscapes, 20, "IBY_NET_20"),
            new AchievementDefinition(AchievementId.QuickNet, "번개 발버둥", "코볼트 그물에서 2초 안에 빠져나온다", AchievementStat.QuickNetEscapes, 1, "IBY_NET_QUICK"),
            new AchievementDefinition(AchievementId.Firefighter, "불 끄는 마법사", "폭탄 고블린의 도화선을 물 마법으로 5번 끈다", AchievementStat.BombsDefused, 5, "IBY_BOMB_DEFUSE_5"),
            new AchievementDefinition(AchievementId.BlastBuddy, "누가 터뜨렸어?", "폭탄 고블린의 폭발로 다른 적을 쓰러뜨린다", AchievementStat.BombBlastKills, 1, "IBY_BOMB_BLAST"),
            new AchievementDefinition(AchievementId.AffinityScholar, "상성 박사", "상성 금고를 벽화 힌트 없이 푼다", AchievementStat.CounterNoHint, 1, "IBY_COUNTER_NOHINT"),
            new AchievementDefinition(AchievementId.BeforeItFades, "꺼지기 전에", "스테이지 3부터 나오는 꺼지는 등불 퍼즐을 시간 안에 푼다", AchievementStat.FadingLanternsSolved, 1, "IBY_LANTERN_FADE"),
            new AchievementDefinition(AchievementId.DrumStopper, "북 치기 그만", "불 마법으로 코볼트 주술사의 치유 북을 3번 멎게 한다", AchievementStat.ShamanDrumsStopped, 3, "IBY_SHAMAN_DRUM"),
            new AchievementDefinition(AchievementId.Plumber, "굴 청소부", "땅속에 숨은 땅굴 코볼트를 물 마법으로 5번 끌어낸다", AchievementStat.BurrowsFlushed, 5, "IBY_BURROW_FLUSH"),
            new AchievementDefinition(AchievementId.AffixHunter, "성질머리 고치기", "날쌘·단단한·성난 정예를 모두 합쳐 10마리 쓰러뜨린다", AchievementStat.AffixElitesKilled, 10, "IBY_AFFIX_ELITE"),
            new AchievementDefinition(AchievementId.SkyWatcher, "하늘을 봐", "머리 위에서 맴도는 덤불 박쥐를 내리꽂기 전에 5마리 쓰러뜨린다", AchievementStat.BatsShotDownAloft, 5, "IBY_BAT_ALOFT"),
            new AchievementDefinition(AchievementId.InSync, "찰떡 호흡", "벨의 마법이 막 맞은 적을 아루가 베는 연계를 50번 한다", AchievementStat.ComboStrikes, 50, "IBY_COMBO_50"),
            new AchievementDefinition(AchievementId.Untouched, "털끝 하나 안 다침", "전투 구역을 피해 없이 10번 돌파한다", AchievementStat.FlawlessClears, 10, "IBY_FLAWLESS_10"),
            new AchievementDefinition(AchievementId.HeadsUp, "머리 조심", "떨어지는 종유석이나 통나무로 적을 10마리 쓰러뜨린다", AchievementStat.TrapCrushes, 10, "IBY_CRUSH_10"),
            new AchievementDefinition(AchievementId.Swordsman, "화살도 베는 검", "아루의 베기로 날아오는 화살·그물을 30번 쳐낸다", AchievementStat.ArrowsParried, 30, "IBY_PARRY_30"),
            new AchievementDefinition(AchievementId.Resonance, "한 박자, 두 사람", "쌍둥이 수정을 베기와 마법으로 함께 맞혀 10번 공명시킨다", AchievementStat.TwinCrystals, 10, "IBY_CRYSTAL_10"),
            new AchievementDefinition(AchievementId.BloodPrice, "피로 산 보물", "피의 제단에 피를 5번 바친다", AchievementStat.BloodOfferings, 5, "IBY_ALTAR_5"),
            new AchievementDefinition(AchievementId.Daredevils, "겁 없는 둘", "도전 석판으로 건 싸움을 5번 이긴다", AchievementStat.ChallengesWon, 5, "IBY_CHALLENGE_5"),
            new AchievementDefinition(AchievementId.BountyHunters, "현상금 사냥꾼", "왕관 쓴 현상금 표적을 제한 시간 안에 10번 쓰러뜨린다", AchievementStat.BountiesClaimed, 10, "IBY_BOUNTY_10"),
            new AchievementDefinition(AchievementId.WellWishers, "퐁당 퐁당", "소원 우물에 골드를 5번 던진다", AchievementStat.WishesMade, 5, "IBY_WELL_5"),
            new AchievementDefinition(AchievementId.Alchemists, "속성 연금술", "증기 폭발·진흙 늪·불씨 확산을 합쳐 30번 터뜨린다", AchievementStat.ElementReactions, 30, "IBY_REACTION_30"),
            new AchievementDefinition(AchievementId.RichRun, "부자 마법사", "한 판에 골드 500을 모은다", AchievementStat.RunGold, 500, "IBY_GOLD_500"),
            new AchievementDefinition(AchievementId.Level10, "한창 크는 중", "한 판에 레벨 10에 오른다", AchievementStat.Level, 10, "IBY_LEVEL_10"),
            new AchievementDefinition(AchievementId.Scholar, "아카데미 우등생", $"아카데미 마법 {AcademyTotal}개를 모두 배운다", AchievementStat.SpellsLearned, AcademyTotal, "IBY_ACADEMY_ALL"),
            new AchievementDefinition(AchievementId.FirstOffering, "첫 바침", "수정 탑에 영혼석을 처음 바친다", AchievementStat.TowerLevels, 1, "IBY_TOWER_1"),
            new AchievementDefinition(AchievementId.TowerRestored, "수정 탑 복원", "수정 탑의 모든 금을 메운다", AchievementStat.TowerLevels, CrystalTowerRule.TotalLevels, "IBY_TOWER_ALL"),
            new AchievementDefinition(AchievementId.SoulHoarder, "영혼석 천 개", "영혼석을 모두 1000개 쌓는다", AchievementStat.SoulStones, 1000, "IBY_SOUL_1000"),
            new AchievementDefinition(AchievementId.FirstChoice, "둘이서 정하기", "A·B 선택지를 처음으로 끝까지 고른다", AchievementStat.Choices, 1, "IBY_CHOICE_1"),
            new AchievementDefinition(AchievementId.FirstSplit, "누구 탓이야?", "둘이 다르게 골라 룰렛이 처음으로 정한다", AchievementStat.SplitChoices, 1, "IBY_SPLIT_1"),
            new AchievementDefinition(AchievementId.RouletteRegular, "룰렛 단골", "둘이 다르게 골라 룰렛이 10번 정한다", AchievementStat.SplitChoices, 10, "IBY_SPLIT_10"),
        };

        public static int Count => All.Length;

        public static AchievementDefinition Get(AchievementId id)
        {
            foreach (var def in All) if (def.Id == id) return def;
            return All[0];
        }

        // 누적 값(Kills 등)은 더하고, 최고 값(StageCleared 등)은 큰 쪽을 남긴다.
        public static bool IsCumulative(AchievementStat stat) =>
            stat == AchievementStat.Kills || stat == AchievementStat.EliteKills || stat == AchievementStat.MidBossKills
            || stat == AchievementStat.TreasureGoblins || stat == AchievementStat.SoulStones
            || stat == AchievementStat.Choices || stat == AchievementStat.SplitChoices
            || stat == AchievementStat.PuzzlesSolved || stat == AchievementStat.CursedChests || stat == AchievementStat.Ambushes
            || stat == AchievementStat.NetEscapes || stat == AchievementStat.QuickNetEscapes
            || stat == AchievementStat.BombsDefused || stat == AchievementStat.BombBlastKills || stat == AchievementStat.CounterNoHint
            || stat == AchievementStat.FadingLanternsSolved || stat == AchievementStat.ShamanDrumsStopped
            || stat == AchievementStat.BurrowsFlushed || stat == AchievementStat.AffixElitesKilled
            || stat == AchievementStat.BatsShotDownAloft || stat == AchievementStat.ComboStrikes
            || stat == AchievementStat.FlawlessClears || stat == AchievementStat.TrapCrushes
            || stat == AchievementStat.ArrowsParried || stat == AchievementStat.TrapsTamed
            || stat == AchievementStat.TwinCrystals || stat == AchievementStat.BloodOfferings || stat == AchievementStat.ChallengesWon
            || stat == AchievementStat.BountiesClaimed || stat == AchievementStat.WishesMade
            || stat == AchievementStat.ElementReactions;

        public const float QuickNetSeconds = 2f; // "번개 발버둥": 그물 5초 중 A가 연타해 이 안에 빠져나옴

        public static bool IsQuickNetEscape(float seconds) => seconds >= 0f && seconds <= QuickNetSeconds;

        // 새 값을 받았을 때 남길 값. 누적이면 old + amount (넘침 막음), 최고면 둘 중 큰 쪽. 음수는 무시.
        public static int Next(AchievementStat stat, int old, int value)
        {
            if (value <= 0) return old;
            if (!IsCumulative(stat)) return value > old ? value : old;
            long sum = (long)old + value;
            return sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        // 값이 value일 때 그 통계로 달성되는 업적 (이미 달성한 것도 들어 있다 — 부르는 쪽이 거른다)
        public static List<AchievementId> Reached(AchievementStat stat, int value)
        {
            var result = new List<AchievementId>();
            foreach (var def in All)
                if (def.Stat == stat && def.Target > 0 && value >= def.Target) result.Add(def.Id);
            return result;
        }

        // 도시 메뉴 줄 오른쪽: 달성 "달성", 아니면 "37/100" (목표 1이면 빈칸 — 한 번이면 되는 것은 숫자가 어색하다)
        public static string Progress(AchievementDefinition def, int value, bool unlocked)
        {
            if (unlocked) return "달성";
            if (def.Target <= 1) return "";
            int shown = value < 0 ? 0 : value > def.Target ? def.Target : value;
            return $"{shown}/{def.Target}";
        }

        // 업적 창 위 누적 기록 한 줄 (2026-12-06): 누적 통계만 (숨은 능력치 없음). 0인 항목은 빼고, 다 0이면 안내 문구.
        public static string RecordLine(int kills, int elites, int midBosses, int goblins, int splitChoices, int soulStones)
        {
            var parts = new List<string>();
            if (kills > 0) parts.Add($"쓰러뜨린 적 {kills}");
            if (elites > 0) parts.Add($"정예 {elites}");
            if (midBosses > 0) parts.Add($"중간보스 {midBosses}");
            if (goblins > 0) parts.Add($"보물 고블린 {goblins}");
            if (splitChoices > 0) parts.Add($"룰렛이 정한 선택 {splitChoices}");
            if (soulStones > 0) parts.Add($"쌓은 영혼석 {soulStones}");
            return parts.Count == 0 ? "아직 기록이 없다. 성문 밖으로 나가 보자." : string.Join(" · ", parts);
        }

        // 방 이벤트 기록이 늘어난 만큼 (스테이지 시작·이어하기 때 이미 있던 기록은 기준으로 두고 뺀다). 줄면(새 스테이지) 0.
        public static int Gain(int baseline, int now) => now > baseline ? now - baseline : 0;

        // 도시 메뉴 버튼 "업적 (3/20)"
        public static string Summary(int unlocked) => $"{unlocked}/{Count}";
    }
}
