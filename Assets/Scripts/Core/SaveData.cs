using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // PlayerPrefs에 남기는 저장 데이터: 설정값(개발자 모드, 볼륨)과 최고 기록(가장 빠른 클리어 시간, 최고 레벨).
    // 최고 기록은 개발자 모드(치트 사용 가능)와 일반 모드를 따로 둔다.
    public static class SaveData
    {
        private const string KeyDevMode = "Settings.DevMode";
        private const string KeyMusicVolume = "Settings.MusicVolume";
        private const string KeySfxVolume = "Settings.SfxVolume";
        private const string KeyCharacter = "Settings.Character"; // 마지막에 고른 캐릭터 저장 슬롯 1~3 (공용, 2026-12-03)
        private const string KeySaveSlot = "Settings.SaveSlot";   // 그 캐릭터에서 마지막에 고른 세이브 슬롯 (캐릭터별 키, 캐릭터 1은 예전 키 그대로)
        private const string KeyCharacterCode = "Character.Code"; // 캐릭터 코드 (온라인 2인은 두 사람 코드가 같아야 한다, CharacterSlotRule). 캐릭터별
        private const string KeyBestClear = "Best.ClearTime";
        private const string KeyBestLevel = "Best.Level";
        private const string KeyBestGold = "Best.Gold"; // 한 판에 모은 골드(RunStats.GoldEarned) 최고
        private const string KeyRecentClears = "Recent.Clears";
        private const string KeyRecentDefeats = "Recent.DefeatRooms"; // 2026-11-12 진행도(%) "Recent.Defeats" → 방 거리. 예전 키는 읽지 않는다
        private const string KeyRelicCodex = "Codex.Relics";      // 0~30번 (예전 int 저장 그대로)
        private const string KeyRelicCodexHigh = "Codex.Relics2"; // 31~61번 (2026-11-12 유물 31종 한도 풀기)
        // 도시 진행은 캐릭터마다 따로다 (CharKey, 캐릭터 1은 예전 키 그대로)
        private const string KeyHeartDust = "City.HeartDust";     // 영혼석 누적 (도시 화폐, Docs/CityDesign.md)
        private const string KeyCityVisited = "City.Visited";       // 도시에 한 번이라도 왔는지 (처음만 선생님 긴 설명, 모드 상관없음)
        private const string KeySpell = "City.Spell.";           // 아카데미에서 배운 마법 (뒤에 SpellDefinition.Id, 모드별)
        private const string KeyTower = "City.Tower.";           // 수정 탑 항목별 단계 (뒤에 TowerStat 이름, 모드별)
        private const string KeyRevivals = "Hidden.Revivals";     // 숨은 능력치: 부활 횟수 (인과율 = HiddenStatsRule.Causality). 일반 모드만
        private const string KeyAlignment = "Hidden.Align.";      // 숨은 능력치: 선악도 (뒤에 A/B). 일반 모드만
        private const string KeyKeyNpcAlive = "Hidden.KeyNpcAlive"; // 핵심 NPC 생사 (E6, 1명). 1 = 생존(처음). 일반 모드만
        private const string KeyGearCodex = "Codex.Gear";         // 장비 도감 0~30번 (GearCodex, 2026-12-06). 모드별
        private const string KeyGearCodexHigh = "Codex.Gear2";    // 31~61번
        private const string KeyEndings = "Codex.Endings";        // 본 엔딩 (EndingRule.WithSeen 비트 마스크). 모드별, 슬롯·새 게임과 상관없이 남는다 (E7)

        private static bool settingsLoaded;

        // 도메인 리로드 없이 다시 플레이하면 저장된 설정을 다시 읽지 않던 것 (DisplaySettings와 같음)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSettingsLoaded() => settingsLoaded = false;

        // 처음 한 번만 저장된 설정을 GameSession/GameAudio에 적용한다 (없으면 지금 기본값 유지).
        public static void LoadSettings()
        {
            if (settingsLoaded) return;
            settingsLoaded = true;
            GameSession.DevMode = PlayerPrefs.GetInt(KeyDevMode, GameSession.DevMode ? 1 : 0) != 0;
            GameAudio.MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVolume, GameAudio.MusicVolume));
            GameAudio.SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVolume, GameAudio.SfxVolume));
            GameSession.Character = CharacterSlotRule.Clamp(PlayerPrefs.GetInt(KeyCharacter, 1));
            GameSession.SaveSlot = SaveSlotRule.Clamp(PlayerPrefs.GetInt(CharKey(KeySaveSlot), 1));
            DisplaySettings.Load(); // 해상도·창 모드 적용, 16:9 레터박스
        }

        public static void SaveSettings()
        {
            PlayerPrefs.SetInt(KeyDevMode, GameSession.DevMode ? 1 : 0);
            PlayerPrefs.SetFloat(KeyMusicVolume, GameAudio.MusicVolume);
            PlayerPrefs.SetFloat(KeySfxVolume, GameAudio.SfxVolume);
            PlayerPrefs.Save();
        }

        // 볼륨만 저장한다 (게임 중 일시정지 메뉴용: 이어하기로 바뀐 런 모드가 설정에 덮이지 않게).
        public static void SaveVolume()
        {
            PlayerPrefs.SetFloat(KeyMusicVolume, GameAudio.MusicVolume);
            PlayerPrefs.SetFloat(KeySfxVolume, GameAudio.SfxVolume);
            PlayerPrefs.Save();
        }

        // 저장 슬롯을 고른다 (시작 화면). 바로 남긴다. 캐릭터마다 마지막 슬롯을 따로 기억한다.
        public static void SelectSaveSlot(int slot)
        {
            int next = SaveSlotRule.Clamp(slot);
            if (next != GameSession.SaveSlot) RunStats.DiscardHeartDust(); // 앞 슬롯에서 버린 몫이 이 슬롯에 쌓이지 않게
            GameSession.SaveSlot = next;
            PlayerPrefs.SetInt(CharKey(KeySaveSlot), GameSession.SaveSlot);
            PlayerPrefs.Save();
            GloomState.Invalidate(); // 슬롯마다 인과율이 다르다
        }

        // 캐릭터 저장 슬롯을 고른다 (시작 화면). 그 캐릭터에서 마지막에 고른 세이브 슬롯으로 간다.
        public static void SelectCharacter(int character)
        {
            int next = CharacterSlotRule.Clamp(character);
            if (next != GameSession.Character) RunStats.DiscardHeartDust(); // 앞 캐릭터에서 버린 몫이 이 캐릭터에 쌓이지 않게
            GameSession.Character = next;
            PlayerPrefs.SetInt(KeyCharacter, GameSession.Character);
            GameSession.SaveSlot = SaveSlotRule.Clamp(PlayerPrefs.GetInt(CharKey(KeySaveSlot), 1));
            PlayerPrefs.Save();
            GloomState.Invalidate();
        }

        // 지금 캐릭터 + 세이브 슬롯의 키 (캐릭터 1 슬롯 1 = 예전 키 그대로). 숨은 능력치·런 저장이 쓴다.
        public static string SlotKey(string key) => CharacterSlotRule.SaveKey(key, GameSession.Character, GameSession.SaveSlot);

        // 지금 캐릭터의 키 (캐릭터 1 = 예전 키 그대로). 도시 진행·캐릭터 코드가 쓴다.
        private static string CharKey(string key) => CharacterSlotRule.CharacterKey(key, GameSession.Character);

        // 지금 캐릭터의 코드 (정규화된 6글자, 아직 없으면 빈 문자열). 처음 같이 접속할 때 정해진다 (Net/NetSession, CharacterSlotRule.Match).
        public static string CharacterCode()
        {
            string code = CharacterSlotRule.Normalize(PlayerPrefs.GetString(CharKey(KeyCharacterCode), ""));
            return CharacterSlotRule.IsValid(code) ? code : "";
        }

        // 지금 캐릭터의 코드를 정한다 (상대 코드로 맞추기). 형식이 틀리면 아무것도 안 한다.
        public static void SetCharacterCode(string code)
        {
            code = CharacterSlotRule.Normalize(code);
            if (!CharacterSlotRule.IsValid(code)) return;
            PlayerPrefs.SetString(CharKey(KeyCharacterCode), code);
            PlayerPrefs.Save();
        }

        // 코드가 없으면 새로 만들어 남기고 돌려준다 (둘 다 처음인 온라인 접속에서 호스트가 부른다).
        public static string EnsureCharacterCode()
        {
            string code = CharacterCode();
            if (code.Length > 0) return code;
            code = CharacterSlotRule.NewCode(n => Random.Range(0, n));
            SetCharacterCode(code);
            return code;
        }

        private static string ModeKey(string key, bool devMode) => key + (devMode ? ".Dev" : ".Normal");

        // 가장 빠른 클리어 시간(초). 기록이 없으면 0.
        public static float BestClearTime(bool devMode) => PlayerPrefs.GetFloat(ModeKey(KeyBestClear, devMode), 0f);

        // 지금까지 도달한 가장 높은 레벨. 기록이 없으면 0.
        public static int BestLevel(bool devMode) => PlayerPrefs.GetInt(ModeKey(KeyBestLevel, devMode), 0);

        // 영혼석 (도시 화폐): 모드별 누적. 기능 테스트 모드는 쌓지 않는다.
        public static int HeartDust(bool devMode) => PlayerPrefs.GetInt(CharKey(ModeKey(KeyHeartDust, devMode)), 0);

        public static bool CityVisited() => PlayerPrefs.GetInt(CharKey(KeyCityVisited), 0) != 0;

        public static void MarkCityVisited()
        {
            if (CityVisited()) return;
            PlayerPrefs.SetInt(CharKey(KeyCityVisited), 1);
            PlayerPrefs.Save();
        }

        // 아카데미에서 배운 마법 (Docs/CityDesign.md 5절). 판 시작 때 SpellBook.Learn으로 다이얼·숫자줄에 나온다.
        public static bool SpellLearned(string id, bool devMode) => PlayerPrefs.GetInt(CharKey(ModeKey(KeySpell + id, devMode)), 0) != 0;

        // 영혼석을 내고 배운다. 이미 배웠거나 영혼석이 모자라면 false.
        public static bool LearnSpell(string id, int cost, bool devMode)
        {
            int dust = HeartDust(devMode);
            if (SpellLearned(id, devMode) || cost <= 0 || dust < cost) return false;
            PlayerPrefs.SetInt(CharKey(ModeKey(KeyHeartDust, devMode)), dust - cost);
            PlayerPrefs.SetInt(CharKey(ModeKey(KeySpell + id, devMode)), 1);
            PlayerPrefs.Save();
            Achievements.Report(AchievementStat.SpellsLearned, Achievements.SpellsLearned(devMode), devMode); // 업적 "아카데미 우등생"
            return true;
        }

        // 수정 탑 단계 (0~5, CrystalTowerRule). 도시 메뉴에서 사고, 판 시작 때 플레이어에 더한다.
        public static int TowerLevel(TowerStat stat, bool devMode) =>
            Mathf.Clamp(PlayerPrefs.GetInt(CharKey(ModeKey(KeyTower + stat, devMode)), 0), 0, CrystalTowerRule.MaxLevel);

        // 영혼석을 내고 한 단계 올린다. 영혼석이 모자라거나 최대면 false (아무것도 안 바뀜).
        public static bool BuyTowerLevel(TowerStat stat, bool devMode)
        {
            int level = TowerLevel(stat, devMode);
            int dust = HeartDust(devMode);
            if (!CrystalTowerRule.CanBuy(stat, level, dust)) return false;
            PlayerPrefs.SetInt(CharKey(ModeKey(KeyHeartDust, devMode)), dust - CrystalTowerRule.Cost(stat, level));
            PlayerPrefs.SetInt(CharKey(ModeKey(KeyTower + stat, devMode)), level + 1);
            PlayerPrefs.Save();
            Achievements.Report(AchievementStat.TowerLevels, Achievements.TowerLevels(devMode), devMode); // 업적 "첫 바침"·"수정 탑 복원"
            return true;
        }

        public static void AddHeartDust(int amount) => AddHeartDust(amount, GameSession.DevMode);

        // devMode: 영혼석을 번 모드 (RunStats가 기억한다 — 이어한 개발자 모드 런이 끝나 설정 모드로 돌아간 뒤에 쌓아도 맞는 칸으로)
        public static void AddHeartDust(int amount, bool dev)
        {
            if (amount <= 0 || GameSession.FeatureTest) return;
            PlayerPrefs.SetInt(CharKey(ModeKey(KeyHeartDust, dev)), HeartDust(dev) + amount);
            PlayerPrefs.Save(); // 부르는 쪽(RunStats.CommitHeartDust)은 쉼터·판이 끝난 때만 부른다 (2026-12-03: 런 도중 저장은 쉼터에서만)
            Achievements.Report(AchievementStat.SoulStones, amount, dev); // 업적 "영혼석 천 개" (쌓인 양 누적)
        }

        // 한 판에 모은 골드(쓴 것 포함, RunStats.GoldEarned) 최고. 기록이 없으면 0.
        public static int BestGold(bool devMode) => PlayerPrefs.GetInt(ModeKey(KeyBestGold, devMode), 0);

        // 이번 판에 모은 골드를 기록한다. 이전 최고보다 많으면 true. 기능 테스트 모드는 기록하지 않는다.
        public static bool RecordGold(int earned)
        {
            if (GameSession.FeatureTest) return false;
            bool dev = GameSession.DevMode;
            Achievements.Report(AchievementStat.RunGold, earned, dev); // 업적 "부자 마법사"
            if (earned <= BestGold(dev)) return false;
            PlayerPrefs.SetInt(ModeKey(KeyBestGold, dev), earned);
            PlayerPrefs.Save();
            return true;
        }

        // 클리어 시간을 기록한다. 이전 기록보다 빠르면(또는 첫 기록이면) true.
        public static bool RecordClearTime(float seconds)
        {
            if (GameSession.FeatureTest) return false; // 기능 테스트 모드는 기록하지 않는다
            if (seconds <= 0f) return false;
            bool dev = GameSession.DevMode;
            float best = BestClearTime(dev);
            if (best > 0f && seconds >= best) return false;
            PlayerPrefs.SetFloat(ModeKey(KeyBestClear, dev), seconds);
            PlayerPrefs.Save();
            return true;
        }

        // 최근 클리어 기록 5개 (걸린 시간·목표 시간·방 수, ClearPace.AddRecent 형식). 모드별로 따로.
        public static void RecordRecentClear(float seconds, float targetSeconds, int rooms)
        {
            if (GameSession.FeatureTest) return;
            if (seconds <= 0f) return;
            string key = ModeKey(KeyRecentClears, GameSession.DevMode);
            PlayerPrefs.SetString(key, ClearPace.AddRecent(PlayerPrefs.GetString(key, ""), seconds, targetSeconds, rooms));
            PlayerPrefs.Save();
        }

        // 시작 화면용 "최근 N판 평균 ..." 한 줄. 기록이 없으면 빈 문자열.
        public static string RecentClearSummary(bool devMode) =>
            ClearPace.RecentSummary(PlayerPrefs.GetString(ModeKey(KeyRecentClears, devMode), ""));

        // 최근 쓰러진 곳 5개 (그 판에 간 가장 먼 방 거리, ClearPace.AddRecentDefeat 형식). 모드별로 따로. 어려운 구간 찾기용.
        // 방 격자가 아닌 스테이지(거리 -1)와 기능 테스트는 기록하지 않는다.
        public static void RecordRecentDefeat(int farthest)
        {
            if (GameSession.FeatureTest || farthest < 0) return;
            string key = ModeKey(KeyRecentDefeats, GameSession.DevMode);
            PlayerPrefs.SetString(key, ClearPace.AddRecentDefeat(PlayerPrefs.GetString(key, ""), farthest));
            PlayerPrefs.Save();
        }

        // 숨은 능력치 (2026-11-24, HiddenStatsRule). 화면에 보이지 않는다. 캐릭터·세이브 슬롯별 키 (SlotKey).
        // 부활: 쓰러져 도시에서 다시 깨어날 때 한 번. 개발자 모드·기능 테스트 모드는 세지 않는다.
        public static void RecordRevival()
        {
            if (GameSession.DevMode || GameSession.FeatureTest) return;
            PlayerPrefs.SetInt(SlotKey(KeyRevivals), Revivals() + 1);
            PlayerPrefs.Save();
            GloomState.Invalidate(); // 배경·음악이 바로 한 단계 어두워지게
        }

        public static int Revivals() => PlayerPrefs.GetInt(SlotKey(KeyRevivals), 0);

        public static int Causality() => HiddenStatsRule.Causality(Revivals());

        // 선악도: player = "A"(아루) 또는 "B"(벨). 처음은 HiddenStatsRule.StartAlignment
        public static int Alignment(string player) => PlayerPrefs.GetInt(SlotKey(KeyAlignment + player), HiddenStatsRule.StartAlignment);

        public static void AddAlignment(string player, int delta)
        {
            if (GameSession.DevMode || GameSession.FeatureTest || delta == 0) return;
            PlayerPrefs.SetInt(SlotKey(KeyAlignment + player), Alignment(player) + delta);
            PlayerPrefs.Save();
        }

        // 핵심 NPC (E6, 1명). NPC 서사가 정해지기 전에는 늘 살아 있고, 라1(핵심 NPC의 희생으로 재도전)에서만 죽는다.
        public static bool KeyNpcAlive() => PlayerPrefs.GetInt(SlotKey(KeyKeyNpcAlive), 1) != 0;

        public static void SetKeyNpcAlive(bool alive)
        {
            if (GameSession.DevMode || GameSession.FeatureTest) return;
            PlayerPrefs.SetInt(SlotKey(KeyKeyNpcAlive), alive ? 1 : 0);
            PlayerPrefs.Save();
        }

        // 본 엔딩 목록 (모드별). 처음 본 엔딩이면 true. 라1(재도전)과 기능 테스트는 남기지 않는다.
        public static int EndingsMask(bool devMode) => PlayerPrefs.GetInt(ModeKey(KeyEndings, devMode), 0);

        public static bool RecordEnding(EndingId id)
        {
            if (GameSession.FeatureTest || EndingRule.IsRetry(id)) return false;
            bool dev = GameSession.DevMode;
            int mask = EndingsMask(dev);
            if (EndingRule.HasSeen(mask, id)) return false;
            PlayerPrefs.SetInt(ModeKey(KeyEndings, dev), EndingRule.WithSeen(mask, id));
            PlayerPrefs.Save();
            Achievements.Report(AchievementStat.Endings, EndingRule.SeenCount(EndingsMask(dev)), dev); // 업적 "첫 결말"·"모든 갈림길"
            return true;
        }

        // 엔딩을 본 뒤 새 게임 (E7): 이 슬롯의 세계 상태(부활 수·선악도·핵심 NPC)를 처음으로. 엔딩 목록·도시(영혼석·탑·마법)는 그대로.
        // 개발자·기능 테스트 모드는 숨은 능력치를 바꾸지 않으므로 지우지도 않는다.
        public static void ResetWorldAfterEnding()
        {
            if (GameSession.DevMode || GameSession.FeatureTest) return;
            PlayerPrefs.DeleteKey(SlotKey(KeyRevivals));
            PlayerPrefs.DeleteKey(SlotKey(KeyAlignment + "A"));
            PlayerPrefs.DeleteKey(SlotKey(KeyAlignment + "B"));
            PlayerPrefs.DeleteKey(SlotKey(KeyKeyNpcAlive));
            PlayerPrefs.Save();
        }

        // 시작 화면용 "최근 쓰러진 곳 N판 평균 시작 방에서 M칸까지" 한 줄. 기록이 없으면 빈 문자열.
        public static string RecentDefeatSummary(bool devMode) =>
            ClearPace.RecentDefeatSummary(PlayerPrefs.GetString(ModeKey(KeyRecentDefeats, devMode), ""));

        // 최근 쓰러진 판들이 간 가장 먼 방 거리 평균. 기록이 없으면 -1. 게임오버 창 "평소보다 더/덜 갔다" 비교용 (기록하기 전에 읽는다).
        public static int RecentDefeatAverage(bool devMode) =>
            ClearPace.RecentDefeatAverage(PlayerPrefs.GetString(ModeKey(KeyRecentDefeats, devMode), ""));

        // 유물 도감: 한 번이라도 고른 유물 (RelicCodex 비트 마스크). 모드별로 따로.
        public static long RelicCodexMask(bool devMode) =>
            RelicCodex.Join(PlayerPrefs.GetInt(ModeKey(KeyRelicCodex, devMode), 0), PlayerPrefs.GetInt(ModeKey(KeyRelicCodexHigh, devMode), 0));

        // 유물을 고르면 도감에 남긴다. 처음 고른 유물이면 true.
        public static bool RecordRelic(int relicId)
        {
            if (relicId < 0 || relicId >= RelicCodex.MaxRelics) return false; // 범위 밖 id는 비트마스크를 오염시킨다
            if (GameSession.FeatureTest) return false; // 기능 테스트 모드는 기록하지 않는다
            bool dev = GameSession.DevMode;
            long mask = RelicCodexMask(dev);
            if (RelicCodex.Has(mask, relicId)) return false;
            long next = RelicCodex.With(mask, relicId);
            PlayerPrefs.SetInt(ModeKey(KeyRelicCodex, dev), RelicCodex.Low(next));
            PlayerPrefs.SetInt(ModeKey(KeyRelicCodexHigh, dev), RelicCodex.High(next));
            PlayerPrefs.Save();
            Achievements.Report(AchievementStat.RelicsFound, Achievements.RelicsFound(dev), dev); // 업적 "유물 수집가"·"유물 도감 완성"
            return true;
        }

        // 장비 도감 (2026-12-06, GearCodex): 한 번이라도 낀 장비. 유물 도감처럼 모드별, 저장 키 둘(31비트씩)로 나눈다.
        public static long GearCodexMask(bool devMode) =>
            RelicCodex.Join(PlayerPrefs.GetInt(ModeKey(KeyGearCodex, devMode), 0), PlayerPrefs.GetInt(ModeKey(KeyGearCodexHigh, devMode), 0));

        // 상점 진열에 NEW를 붙일지: 장비 도감에 없는 장비. 기능 테스트 모드는 기록하지 않으므로 붙이지 않는다.
        public static bool IsNewGear(int gearId) =>
            !GameSession.FeatureTest && gearId >= 0 && gearId < IBlameYou.Player.GearCodex.MaxGear
            && !IBlameYou.Player.GearCodex.Has(GearCodexMask(GameSession.DevMode), gearId);

        // 장비를 끼면 도감에 남긴다. 처음 낀 장비면 true. 기능 테스트 모드는 기록하지 않는다.
        public static bool RecordGear(int gearId)
        {
            if (gearId < 0 || gearId >= IBlameYou.Player.GearCodex.MaxGear) return false;
            if (GameSession.FeatureTest) return false;
            bool dev = GameSession.DevMode;
            long mask = GearCodexMask(dev);
            if (IBlameYou.Player.GearCodex.Has(mask, gearId)) return false;
            long next = IBlameYou.Player.GearCodex.With(mask, gearId);
            PlayerPrefs.SetInt(ModeKey(KeyGearCodex, dev), RelicCodex.Low(next));
            PlayerPrefs.SetInt(ModeKey(KeyGearCodexHigh, dev), RelicCodex.High(next));
            PlayerPrefs.Save();
            Achievements.Report(AchievementStat.GearFound, IBlameYou.Player.GearCodex.Count(next), dev); // 업적 "옷장 정리"·"장비 도감 완성"
            return true;
        }

        public static string RelicCodexSummary(bool devMode, int total) => RelicCodex.Summary(RelicCodexMask(devMode), total);

        public static bool RelicCodexComplete(bool devMode, int total) => RelicCodex.Complete(RelicCodexMask(devMode), total);

        // 도달한 레벨을 기록한다. 이전 최고보다 높으면 true.
        public static bool RecordLevel(int level)
        {
            if (GameSession.FeatureTest) return false; // 기능 테스트 모드는 기록하지 않는다
            bool dev = GameSession.DevMode;
            Achievements.Report(AchievementStat.Level, level, dev); // 업적 "한창 크는 중"
            if (level <= BestLevel(dev)) return false;
            PlayerPrefs.SetInt(ModeKey(KeyBestLevel, dev), level);
            PlayerPrefs.Save();
            return true;
        }

        // "12분 34초" 형식. 기록이 없으면 "-".
        public static string FormatTime(float seconds)
        {
            if (seconds <= 0f) return "-";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            int rest = Mathf.FloorToInt(seconds % 60f);
            return $"{minutes}분 {rest:00}초";
        }
    }
}
