using System.Collections;
using IBlameYou.Enemies;
using IBlameYou.Player;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;

namespace IBlameYou.Core
{
    // 빈 씬에 이 컴포넌트 하나만 두고 Play를 누르면: 시작 화면(개발자 모드 선택)을 띄우고, 시작하면
    // 시드로 스테이지 1(청크를 가로로 이어 붙인 약 15분 분량의 맵)을 만들고, 시작 지점에 플레이어와 카메라를 준비한다.
    // 청크는 ChunkStreamer가 플레이어 주변만 만들고 멀어지면 치운다. 쓰러지면 R로 새 맵 다시 시작, M으로 시작 화면.
    // 한 판 = 스테이지 1→5 (RunFlowRule). 스테이지 1~4를 깨면 결과 창 "쉼터로" → 쉼터(RestMenu, 들어갈 때 자동 저장) → 다음 스테이지.
    // 레벨·특성·유물·장비·골드·체력·걸린 시간이 이어진다. 저장(RunSave)은 쉼터에서만 하고, 이어하기는 쉼터 다음 스테이지 첫 방에서 시작.
    public class PlaytestBootstrap : MonoBehaviour
    {
        [Header("Stage")]
        [SerializeField] private float targetMinutes = 20f; // 스테이지 목표 15~30분의 기본값 (2026-11-12 사람 결정 15~30분, 넓은 방으로 예상 약 15~19분)
        [SerializeField] private bool randomSeedEachRun = true; // 끄면 아래 seed로 항상 같은 맵
        [SerializeField] private int seed = 0;
        [Tooltip("방 격자형 스테이지 (Docs/LevelDesign.md). 끄면 예전 외길 청크 스테이지")]
        [SerializeField] private bool roomGrid = true;

        private ChunkStreamer streamer;
        private float currentTargetSeconds; // 이번 런의 목표 시간 (저장해서 이어하기 때 같은 맵을 만든다)
        private int currentRunSeed;         // 판 시드 (스테이지 맵 시드는 RunFlowRule.StageSeed로 여기서 만든다)
        private bool? settingsDevMode;      // 이어하기로 모드를 바꿨다면 원래 설정값
        private GameObject player;
        private SkillHUD hud;
        private DevCheats cheats;
        private MinimapUI minimap;
        private FeatureTestTools featureTools;

        private void Start()
        {
            Net.NetSession.ClientStarted += OnOnlineClientStarted;
            Net.NetSession.ClientEnded += OnOnlineClientEnded;
            ShowMenu();
        }

        private void OnDestroy()
        {
            Net.NetSession.ClientStarted -= OnOnlineClientStarted;
            Net.NetSession.ClientEnded -= OnOnlineClientEnded;
        }

        // 온라인 2인에 친구(P2)로 들어감: 이 컴퓨터는 게임을 돌리지 않고 호스트 화면을 그린다 (Net/NetClientView). 메뉴를 치운다.
        private void OnOnlineClientStarted()
        {
            foreach (var menu in GetComponents<StartMenu>()) Destroy(menu);
            foreach (var city in GetComponents<CityMenu>()) Destroy(city);
            foreach (var intro in GetComponents<StoryIntro>()) Destroy(intro);
            foreach (var rest in GetComponents<RestMenu>()) Destroy(rest);
            GameAudio.StopMusic(); // 곡은 호스트가 보내 준다
            ResetMusicEffects();
        }

        // 호스트가 보낸 먹먹함·줄임·음 높이는 끊기면 되돌리는 패킷이 안 올 수 있다 (GameAudio는 씬을 넘어 남음, 버그 점검 2026-11-24)
        private static void ResetMusicEffects()
        {
            GameAudio.SetMusicMuffled(false);
            GameAudio.SetMusicDuck(1f);
            GameAudio.SetMusicPitch(1f);
        }

        // 연결이 끝나면 시작 화면으로 (이유는 온라인 창에 보인다)
        private void OnOnlineClientEnded(string reason)
        {
            ResetMusicEffects();
            if (GetComponent<StartMenu>() == null) ShowMenu();
        }

        private void ShowMenu()
        {
            finalRetryActive = false;
            GameAudio.PlayMusic("Menu");
            gameObject.AddComponent<StartMenu>().Initialize(() => BuildWorld(null), ContinueWorld, ShowCity);
        }

        // 런 사이 도시 메뉴 (CityMenu): 출발 → 새 판, Esc → 시작 화면. 일반 판(개발자 모드 포함)만 거친다. 기능 테스트는 바로 시험 맵.
        private void ShowCity() => ShowCity(CityArrival.FromStart);

        private void ShowCity(CityArrival arrival)
        {
            finalRetryActive = false;
            gameObject.AddComponent<CityMenu>().Initialize(() => BuildWorld(null), () => Restart(true), arrival);
        }

        private void ContinueWorld()
        {
            var data = RunSave.Load();
            if (data == null || data.roomGrid != roomGrid)
            {
                BuildWorld(null); // 저장이 깨졌거나 사라졌으면 새 런
                return;
            }

            // 저장된 런의 모드로 바꾸되, 시작 화면으로 돌아오면 원래 설정으로 되돌린다 (설정이 런 모드로 덮이지 않게).
            if (data.devMode != GameSession.DevMode && !settingsDevMode.HasValue) settingsDevMode = GameSession.DevMode; // 이미 바꿔 둔 적이 있으면 처음 설정값을 지킨다
            GameSession.DevMode = data.devMode;
            // 쉼터 저장이면 쉼터부터 다시 연다: 결과 창·쉼터에서 "저장하고 시작 화면"으로 나간 뒤 이어하면 샘·상인을 못 쓰고 지나가던 것 (버그 점검 2026-11-24)
            if (data.atStageStart && data.stage > 1) { OpenRest(data); return; }
            BuildWorld(data);
        }

        // resume: 이어 할 저장 (null이면 새 런, 이전 저장은 지운다).
        private void BuildWorld(RunSave.Data resume)
        {
            // 이어하기면 저장된 방 깊이에 맞는 곡 (깊이 0.5+ → 후반 Dungeon2, ArenaZone.StageMusicFor). 새 런은 Dungeon.
            GameAudio.PlayMusic(resume != null && !resume.atStageStart ? ArenaZone.StageMusicFor(resume.progress) : "Dungeon");
            // Tools/I Blame You/Generate Sprites And Animations로 미리 생성해둔 아트 설정.
            // 아직 생성 전이면 null이며, 이 경우 각 스포너가 단색 사각형으로 대체한다.
            var artConfig = Resources.Load<LevelArtConfig>("LevelArtConfig");
            var groundTile = artConfig != null ? artConfig.groundTile : null;

            bool featureTest = GameSession.FeatureTest && resume == null;
            if (resume == null && !featureTest) RunSave.Clear(); // 기능 테스트는 이어하던 런을 지우지 않는다
            int runSeed = resume != null ? resume.seed : randomSeedEachRun ? Random.Range(1, 1000000) : seed;
            float targetSeconds = resume != null && resume.targetSeconds > 0f ? resume.targetSeconds : targetMinutes * 60f;
            currentTargetSeconds = targetSeconds;
            // 스테이지 번호: 이어하기면 저장값, 새 판이면 1 (개발자 모드는 시작 화면에서 고른 스테이지). 기능 테스트는 1
            int stageNumber = StageRoster.Clamp(resume != null ? resume.stage : featureTest || !GameSession.DevMode ? 1 : GameSession.DevStartStage);
            GameSession.Stage = stageNumber;
            currentRunSeed = runSeed;
            runSeed = RunFlowRule.StageSeed(runSeed, stageNumber); // 이 스테이지 맵 시드 (스테이지 1은 판 시드 그대로)
            bool resumeInStage = resume != null && !resume.atStageStart; // 예전 방식(방·위치) 이어하기. 쉼터 저장은 스테이지 첫 방에서
            StageEvents.TargetSeconds = targetSeconds;
            StageEvents.RoomCount = 0;
            StageEvents.RoomDistance = -1; // 방 격자면 첫 방에 들어갈 때 채운다 (ChunkStreamer)
            StageEvents.FarthestDistance = -1;
            StageEvents.Depth = 0f; // 지난 판 값이 첫 방에 들어가기 전 배경 색조·후반 곡에 남지 않게 (버그 점검 2026-11-25)
            StageEvents.VillageVisit = 0;
            StageEvents.VillageRoom = -1;
            StageScene.Begin(); // 여기부터 EndBuild까지 만든 것(방·적·함정·플레이어)은 스테이지 씬에 담겨 판을 치울 때 통째로 내려간다 (I5)
            streamer = new GameObject("Stage").AddComponent<ChunkStreamer>();
            int affixSeed = runSeed; // 정예 변이 고정 값 (이 스테이지 맵 시드)
            System.Func<StageEnemy, Vector3, Transform, HealthSystem> spawner = (kind, position, parent) => SpawnEnemy(kind, position, parent, artConfig, affixSeed);
            StageData featureStage = null;
            if (featureTest)
            {
                // 기능 테스트 모드: 적 없는 시험용 외길 (FeatureTestStage). 몬스터·유물은 FeatureTestTools 키로 부른다
                runSeed = FeatureTestStage.Seed;
                featureStage = FeatureTestStage.Build();
                streamer.Initialize(featureStage, groundTile, spawner);
            }
            else if (roomGrid)
            {
                // 쉼터에서 미리 만들어 둔 다음 스테이지가 있으면 그대로 쓴다 (I5 로딩 줄이기). 없거나 다른 스테이지면 지금 만든다
                var built = TakePrebuilt(runSeed, targetSeconds, stageNumber) ?? StagePrebuild.Build(runSeed, targetSeconds, stageNumber);
                var layout = built.Layout;
                var geometries = built.Geometries;
                int invalid = built.Invalid;
                StageEvents.RoomCount = layout.Rooms.Count;

                Debug.Log($"[Stage] 스테이지 {stageNumber}, 시드 {runSeed}, 방 {layout.Rooms.Count}개 (격자 {layout.MaxX - layout.MinX + 1}×{layout.MaxY - layout.MinY + 1}), 검증 실패 {invalid}");
                streamer.InitializeRooms(layout, geometries, groundTile, spawner);
                if (resumeInStage) streamer.SetCurrentRoom(resume.checkpointChunk);
            }
            else
            {
                var stage = StageGenerator.Generate(runSeed, targetSeconds);
                Debug.Log($"[Stage] 시드 {runSeed}, 청크 {stage.Chunks.Count}개, 예상 {stage.EstimatedSeconds / 60f:0.0}분");
                streamer.Initialize(stage, groundTile, spawner);
            }

            if (resumeInStage) streamer.ImportRecords(resume.records); // 청크를 만들기 전에: 쓰러뜨린 적, 돌파한 구역 등

            var start = resumeInStage ? new Vector3(resume.spawnX, resume.spawnY, 0f) : streamer.PlayerStart;
            var movement = PlayerSpawner.Spawn(start, artConfig);
            player = movement.gameObject;
            if (player.GetComponent<FallRecovery>() == null) player.AddComponent<FallRecovery>(); // 프리팹을 다시 굽기 전 대비
            if (player.GetComponent<PlayerProgression>() == null) player.AddComponent<PlayerProgression>();
            if (player.GetComponent<InputActivityTracker>() == null) player.AddComponent<InputActivityTracker>(); // 조작 비율 (결과 창)
            if (player.GetComponent<AruMelee>() == null) player.AddComponent<AruMelee>(); // 아루 근접 베기 (2026-12-02, 프리팹을 다시 굽기 전 대비)
            if (resume == null) InputActivityTracker.ResetAll(); // 새 판만 처음부터, 쉼터 뒤 다음 스테이지는 이어서 센다
            ApplyLearnedSpells(featureTest);
            if (!featureTest) ApplyTowerBonuses(); // 수정 탑 영구 능력치 (기능 테스트 제외). 이어하기 체력 복원보다 먼저
            if (resume != null) RestorePlayer(resume, start); // HUD를 붙이기 전에 (특성 다시 찍기가 HUD 알림으로 쏟아지지 않게)
            streamer.SetPlayer(player.transform);

            StageScene.EndBuild(); // 카메라·배경·HUD는 Boot 씬에 (다음 판에도 다시 쓴다)
            SetupCamera(streamer, movement);

            cheats = gameObject.AddComponent<DevCheats>();
            cheats.Initialize(player);
            hud = gameObject.AddComponent<SkillHUD>();
            hud.Initialize(player, cheats, Restart);
            if (!featureTest && streamer.IsRoomMode) hud.SetRestCallback(GoToRest); // 스테이지 1~4 클리어 → 쉼터
            if (!featureTest && streamer.IsRoomMode) hud.SetRetryCallback(RetryFinalStage, finalRetryActive); // 스테이지 5 패배 라1 → 다시 도전 (재도전 판에서 또 지면 라2)
            if (streamer.IsRoomMode)
            {
                minimap = gameObject.AddComponent<MinimapUI>();
                minimap.Initialize(streamer, player);
            }
            StageEvents.StageName = featureTest ? "기능 테스트" : StageTitle(stageNumber);
            if (featureTest)
            {
                featureTools = gameObject.AddComponent<FeatureTestTools>();
                featureTools.Initialize(player, streamer, featureStage, spawner, Restart);
                StageEvents.PostNotice("기능 테스트 모드 — F6 도구 목록");
            }
            else if (resume != null)
            {
                hud.ResumeRun(resume.elapsed, resume.kills, resume.damageTaken, resume.arenasCleared, resume.gatesOpened);
                RunStats.Restore(resume.gold, resume.goldEarned, resume.goldSpent, resume.heartDust, resume.picks, resume.spellCasts);
                RunStats.RestoreCodex(resume.newRelics, resume.newRelicMask, resume.codexCompleted);
                RunStats.RestoreFood(resume.foodMaxHealth, resume.foodManaRegen);
                RunStats.FlawlessClears = System.Math.Max(0, resume.flawlessClears);
                RunStats.TwinCrystals = System.Math.Max(0, resume.twinCrystals);
                RunStats.Bounties = System.Math.Max(0, resume.bounties);
                RunStats.Reactions = System.Math.Max(0, resume.reactions);
                StageEvents.PostNotice(resume.atStageStart ? $"{StageTitle(stageNumber)} 시작 (시드 {currentRunSeed})" : $"이어하기: 저장한 곳에서 다시 시작 (시드 {currentRunSeed})");
            }
            else
            {
                StageEvents.PostNotice($"{StageTitle(stageNumber)} 시작 (시드 {currentRunSeed})");
            }
        }

        private static string StageTitle(int stage) => StageRoster.IsForest(stage) ? $"스테이지 {stage} (숲)" : $"스테이지 {stage}";

        // 아카데미에서 배운 마법을 B의 마법 목록에 (SpellBook.Learn → 다이얼 2단계·숫자줄). 기능 테스트는 마법 다이얼을 시험하도록 모두 배운 채로.
        private static void ApplyLearnedSpells(bool featureTest)
        {
            SpellBook.ResetLearned();
            foreach (var spell in SpellBook.Academy)
                if (featureTest || SaveData.SpellLearned(spell.Id, GameSession.DevMode)) SpellBook.Learn(spell);
        }

        // 수정 탑에서 산 영구 능력치를 새 플레이어에 더한다 (Docs/CityDesign.md 4절, CrystalTowerRule). 모드별 저장.
        private void ApplyTowerBonuses()
        {
            bool dev = GameSession.DevMode;
            var health = player.GetComponent<HealthSystem>();
            var mana = player.GetComponent<ManaSystem>();
            var caster = player.GetComponent<SpellCaster>();
            float hp = CrystalTowerRule.Bonus(TowerStat.MaxHealth, SaveData.TowerLevel(TowerStat.MaxHealth, dev));
            float mp = CrystalTowerRule.Bonus(TowerStat.MaxMana, SaveData.TowerLevel(TowerStat.MaxMana, dev));
            if (health != null && hp > 0f) health.AddMax(hp, true);
            if (mana != null && mp > 0f) mana.AddMax(mp, true);
            if (mana != null) mana.RegenMultiplier += CrystalTowerRule.Bonus(TowerStat.ManaRegen, SaveData.TowerLevel(TowerStat.ManaRegen, dev));
            if (caster != null) caster.CircleEase = CrystalTowerRule.Bonus(TowerStat.CircleEase, SaveData.TowerLevel(TowerStat.CircleEase, dev));
            // 순간이동 강화·점프력 강화 (2026-11-24, OpenDecisions G1). 유물 배율(종이비행기)과는 곱한다.
            var teleport = player.GetComponent<TeleportSkill>();
            if (teleport != null) teleport.CostMultiplier *= CrystalTowerRule.TeleportCostMultiplier(SaveData.TowerLevel(TowerStat.Teleport, dev));
            var movement = player.GetComponent<PlayerMovement>();
            if (movement != null) movement.JumpMultiplier = CrystalTowerRule.JumpMultiplier(SaveData.TowerLevel(TowerStat.Jump, dev));
        }

        // 저장된 레벨·특성·유물·체력을 새로 만든 플레이어에 되살린다.
        private void RestorePlayer(RunSave.Data data, Vector3 start)
        {
            var progression = player.GetComponent<PlayerProgression>();
            progression.RestoreProgress(data.level, data.experience, data.totalExperience, data.points, data.traitRanks);

            // 장비 → 유물 → 체력 순서: 최대 체력이 다 붙은 뒤에 체력을 넣어야 잘리지 않는다
            if (data.equipment != null)
            {
                var equipment = PlayerEquipment.For(player);
                foreach (int id in data.equipment)
                    if (System.Enum.IsDefined(typeof(EquipmentId), id)) equipment.Equip(new EquipmentItem((EquipmentId)id));
            }

            var relics = PlayerRelics.For(player);
            if (data.relics != null)
                foreach (int id in data.relics)
                    if (System.Enum.IsDefined(typeof(RelicId), id)) relics.Add((RelicId)id);
            relics.RestoreLevelBonuses(data.acornLevels, data.candyLevels); // 레벨업으로 늘어난 최대치는 레벨업이 다시 안 일어나므로 횟수로
            // 마을 음식으로 늘어난 최대 체력·마나 재생 (판 동안 남는다). 집계는 HUD 초기화 뒤 RunStats.RestoreFood가 되살린다
            var restoredHealth = player.GetComponent<HealthSystem>();
            if (restoredHealth != null && data.foodMaxHealth > 0f) restoredHealth.AddMax(data.foodMaxHealth);
            var restoredMana = player.GetComponent<ManaSystem>();
            if (restoredMana != null && data.foodManaRegen > 0f) restoredMana.RegenMultiplier += data.foodManaRegen;
            LunchboxGuard.Restore(player, data.lunchReduction, data.lunchClearedAt); // 아직 안 끝난 도시락도 다음 스테이지로

            // 마나·기력은 스테이지마다 가득: 장비·유물이 최대치만 올린(AddMax(v, false)) 몫까지 채운다 (버그 점검 2026-11-24)
            if (restoredMana != null) restoredMana.Restore(restoredMana.Max);
            var restoredStamina = player.GetComponent<StaminaSystem>();
            if (restoredStamina != null) restoredStamina.Fill();

            var health = player.GetComponent<HealthSystem>();
            if (health != null && data.health > 0f) health.SetValues(Mathf.Min(data.health, health.Max), health.Max);
            if (health != null && data.deathSaves >= 0) health.DeathSaves = data.deathSaves; // 특성 다시 찍기로 되살아난 버티기를 저장값으로
            var recovery = player.GetComponent<FallRecovery>();
            if (data.freeFalls >= 0) recovery.FreeFalls = data.freeFalls; // 유물 Apply가 다시 채운 모래시계 횟수를 저장값으로
            recovery.SetSafePoint(start);
        }

        // 쉼터 저장 데이터: 지금 판을 다음 스테이지 첫 방에서 이어 가도록 (RunSave.Data.atStageStart). 저장은 부르는 쪽이 한다.
        // 판을 치우기 전에 부른다. 아직 날아오는 보스 골드 동전도 RunStats.Gold에 이미 들어 있다 (InFlight는 화면 표시용).
        private RunSave.Data BuildRunData(int nextStage)
        {
            if (streamer == null || player == null || hud == null) return null;
            var health = player.GetComponent<HealthSystem>();
            if (health == null || health.IsDead) return null;

            var progression = player.GetComponent<PlayerProgression>();
            var relics = player.GetComponent<PlayerRelics>();
            var recovery = player.GetComponent<FallRecovery>();
            var relicIds = new System.Collections.Generic.List<int>();
            if (relics != null) foreach (var id in relics.Owned) relicIds.Add((int)id);
            var equipmentIds = new System.Collections.Generic.List<int>();
            var equipment = player.GetComponent<PlayerEquipment>();
            if (equipment != null) foreach (var item in equipment.All) equipmentIds.Add((int)item.Id);
            var lunch = player.GetComponent<LunchboxGuard>();

            return new RunSave.Data
            {
                seed = currentRunSeed,
                atStageStart = true,
                targetSeconds = currentTargetSeconds,
                devMode = GameSession.DevMode,
                checkpointChunk = -1,
                stage = StageRoster.Clamp(nextStage),
                roomGrid = streamer.IsRoomMode,
                elapsed = hud.RunElapsedForSave,
                progress = 0f,
                level = progression != null ? progression.Level : 1,
                experience = progression != null ? progression.Experience : 0f,
                totalExperience = progression != null ? progression.TotalExperience : 0f,
                points = progression != null ? progression.Points : 0,
                traitRanks = progression != null ? progression.RanksSnapshot() : new int[0],
                relics = relicIds.ToArray(),
                equipment = equipmentIds.ToArray(),
                health = health.Current,
                maxHealth = health.Max,
                deathSaves = health.DeathSaves,
                freeFalls = recovery != null ? recovery.FreeFalls : -1,
                kills = RunStats.Kills,
                damageTaken = RunStats.DamageTaken,
                arenasCleared = RunStats.ArenasCleared,
                gatesOpened = RunStats.GatesOpened,
                gold = RunStats.Gold,             // 아직 날아오는 동전 몫(RunGold.InFlight)은 굴릴 때 이미 Gold에 들어 있다
                goldEarned = RunStats.GoldEarned,
                goldSpent = RunStats.GoldSpent,
                heartDust = RunStats.HeartDust,
                picks = RunStats.Picks,
                spellCasts = (int[])RunStats.SpellCasts.Clone(),
                newRelics = RunStats.NewRelics,
                newRelicMask = RunStats.NewRelicMask,
                codexCompleted = RunStats.CodexCompleted,
                acornLevels = relics != null ? relics.AcornLevels : 0,
                candyLevels = relics != null ? relics.CandyLevels : 0,
                foodMaxHealth = RunStats.FoodMaxHealth,
                foodManaRegen = RunStats.FoodManaRegen,
                flawlessClears = RunStats.FlawlessClears,
                twinCrystals = RunStats.TwinCrystals,
                bounties = RunStats.Bounties,
                reactions = RunStats.Reactions,
                lunchReduction = lunch != null ? lunch.SavedReduction : 0f,
                lunchClearedAt = lunch != null ? lunch.SavedClearedAt : -1
            };
        }

        // 스테이지 1~4 클리어 결과 창 버튼 (SkillHUD.SetRestCallback): 판을 치우고 쉼터에 들어가며 저장한다.
        // toMenu: 저장하고 시작 화면으로 (이어하기로 쉼터 다음 스테이지부터).
        private void GoToRest(bool toMenu)
        {
            var data = BuildRunData(RunFlowRule.NextStage(GameSession.Stage));
            if (data == null) { Restart(toMenu); return; }
            StartCoroutine(GoToRestRoutine(data, toMenu));
        }

        private IEnumerator GoToRestRoutine(RunSave.Data data, bool toMenu)
        {
            finalRetryActive = false; // 스테이지 1~4를 깬 것이면 재도전 판이 아니다 (저장이 없어 새 판으로 열린 재도전 등)
            TeardownWorld();
            yield return null; // Destroy가 끝난 다음 프레임에
            yield return StageScene.Close(); // 스테이지 씬을 내리고 지난 스테이지 그림·소리를 해제 (I5)
            RunStats.CommitHeartDust(); // 런 도중 저장은 쉼터에서만 (2026-12-03): 지금까지 얻은 영혼석도 이때 캐릭터에 쌓는다
            RunSave.Save(data); // 쉼터에 들어오는 순간 저장 (앱이 꺼져도 남게)
            if (toMenu)
            {
                RestoreSettingsDevMode();
                ShowMenu();
                yield break;
            }
            OpenRest(data);
        }

        // 라1 (마지막 스테이지에서 졌지만 핵심 NPC의 희생으로 재도전, EndingRule): 판을 치우고 쉼터 저장(스테이지 5 앞)에서 이어 간다.
        // 저장이 없으면(개발자 모드로 스테이지 5부터 시작 등) ContinueWorld가 새 런을 연다.
        // finalRetryActive: 지금 판이 라1 재도전인지. 개발자 모드는 핵심 NPC 희생을 저장하지 않아(SaveData 일반 모드만) 다시 져도 NPC가 살아 있는 것으로 읽혀
        // 라1이 끝없이 되풀이되던 것 (2026-11-30 실행 메모) — 저장 대신 이 판 흐름에서 재도전 여부를 넘긴다 (EndingRule.Final retried).
        // 시작 화면·도시·새 판(Restart)으로 나가면 지운다.
        private bool finalRetryActive;

        private void RetryFinalStage() => StartCoroutine(RetryFinalStageRoutine());

        private IEnumerator RetryFinalStageRoutine()
        {
            TeardownWorld();
            yield return null; // Destroy가 끝난 다음 프레임에
            yield return StageScene.Close();
            finalRetryActive = true;
            ContinueWorld();
        }

        private void OpenRest(RunSave.Data data)
        {
            StartPrebuild(data);
            gameObject.AddComponent<RestMenu>().Initialize(data, d =>
            {
                RunSave.Save(d);
                BuildWorld(d);
            }, d =>
            {
                prebuild = null; // 시작 화면으로 나가면 미리 만든 다음 스테이지는 버린다 (이어하기 때 다시 만든다)
                RunSave.Save(d);
                RestoreSettingsDevMode();
                ShowMenu();
            });
        }

        // 이어하기로 바꾼 개발자 모드를 시작 화면으로 돌아갈 때 원래 설정으로
        private void RestoreSettingsDevMode()
        {
            if (!settingsDevMode.HasValue) return;
            GameSession.DevMode = settingsDevMode.Value;
            SaveData.SaveSettings();
            settingsDevMode = null;
        }

        // 런 도중 앱을 꺼도: 이어 할 때 시간이 저장 시점으로 되감기지 않게 하고, 모드 설정은 원래대로 남긴다.
        private void OnApplicationQuit()
        {
            if (hud != null && !RunStats.Ended) RunSave.UpdateElapsed(hud.RunElapsed);
            if (hud != null && !RunSave.Exists) RunStats.CommitHeartDust(); // 이어 할 쉼터 저장이 없는 판(스테이지 1 도중 등)은 꺼도 버려지는 판이니 영혼석은 남긴다
            if (settingsDevMode.HasValue)
            {
                GameSession.DevMode = settingsDevMode.Value;
                SaveData.SaveSettings();
            }
        }

        // 스테이지 3~5 적 체력·공격력 배율 (StageRoster.HealthScale·DamageScale, 스테이지 1·2와 기능 테스트는 1배). 막 만든 적이라 체력은 가득.
        private static void ScaleForStage(EnemyController enemy, HealthSystem enemyHealth)
        {
            if (GameSession.FeatureTest) return;
            int stage = GameSession.Stage;
            float hp = StageRoster.HealthScale(stage);
            if (enemyHealth != null && hp != 1f) enemyHealth.SetValues(enemyHealth.Max * hp, enemyHealth.Max * hp);
            var stats = enemy.GetComponent<CombatStats>();
            float damage = StageRoster.DamageScale(stage);
            if (stats != null && damage != 1f) stats.DamageMultiplier *= damage;
        }

        private static HealthSystem SpawnEnemy(StageEnemy kind, Vector3 position, Transform parent, LevelArtConfig artConfig, int affixSeed)
        {
            EnemyController enemy;
            switch (kind)
            {
                case StageEnemy.Goblin: enemy = GoblinSpawner.SpawnGoblin(position, artConfig); break;
                case StageEnemy.GoblinArcher: enemy = GoblinArcherSpawner.Spawn(position, artConfig); break;
                case StageEnemy.GoblinSoldier: enemy = GoblinSpawner.SpawnSoldier(position, artConfig); break;
                case StageEnemy.MotherSlime: enemy = MotherSlimeSpawner.Spawn(position, artConfig); break;
                case StageEnemy.GoblinWarrior: enemy = GoblinWarriorSpawner.Spawn(position, artConfig); break;
                case StageEnemy.SlimeKing: enemy = SlimeKingSpawner.Spawn(position, artConfig); break;
                case StageEnemy.SlimeKnightFire: enemy = SlimeKnightSpawner.Spawn(position, Element.Fire, artConfig); break;
                case StageEnemy.SlimeKnightWater: enemy = SlimeKnightSpawner.Spawn(position, Element.Water, artConfig); break;
                case StageEnemy.TreasureGoblin: enemy = TreasureGoblinSpawner.Spawn(position, artConfig); break;
                case StageEnemy.PrismJelly: enemy = PrismJellySpawner.Spawn(position, artConfig); break;
                case StageEnemy.Kobold: enemy = KoboldSpawner.SpawnKobold(position, artConfig); break;
                case StageEnemy.KoboldNetter: enemy = KoboldNetterSpawner.Spawn(position, artConfig); break;
                case StageEnemy.KoboldChief: enemy = KoboldChiefSpawner.Spawn(position, artConfig); break;
                case StageEnemy.BombGoblin: enemy = BombGoblinSpawner.Spawn(position, artConfig); break;
                case StageEnemy.KoboldShaman: enemy = KoboldShamanSpawner.Spawn(position, artConfig); break;
                case StageEnemy.BurrowKobold: enemy = BurrowKoboldSpawner.Spawn(position, artConfig); break;
                case StageEnemy.ForestBat: enemy = ForestBatSpawner.Spawn(position, artConfig); break;
                case StageEnemy.Warg:
                    var warg = KoboldSpawner.SpawnWarg(position, artConfig);
                    KoboldChiefSpawner.JoinPack(warg); // 족장 무리 (보스 체력바·남은 몸 광폭화)
                    enemy = warg;
                    break;
                default: enemy = SlimeSpawner.Spawn(position, artConfig); break;
            }

            if (enemy == null) return null;
            enemy.transform.SetParent(parent, true);
            var enemyHealth = enemy.GetComponent<HealthSystem>();
            // 보물 고블린은 제한 시간 안에 잡는 이벤트 적이라 배율을 받지 않는다 (버그 점검 2026-11-24)
            if (kind != StageEnemy.TreasureGoblin) ScaleForStage(enemy, enemyHealth);
            // 스테이지 3~5 중간보스 박자 (2026-12-07 가안, Chunks/MidBossTempoRule): 패턴 사이 간격을 줄인다
            if (!GameSession.FeatureTest && RoomShaper.IsMidBossEnemy(kind))
            {
                var bossStats = enemy.GetComponent<CombatStats>();
                if (bossStats != null) bossStats.AttackSpeedMultiplier *= MidBossTempoRule.AttackSpeed(GameSession.Stage);
            }
            // 스테이지 3~5 정예 변이 (2026-12-07 가안, Chunks/EliteAffixRule): 스테이지 배율 뒤에 붙인다 (단단한 = 늘어난 체력에서 다시 1.6배)
            if (!GameSession.FeatureTest && EliteAffixRule.IsElite(kind))
            {
                double roll = EliteAffixRule.Roll(affixSeed, Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.y));
                EliteAffixMark.Attach(enemy, EliteAffixRule.For(kind, GameSession.Stage, roll));
            }
            return enemyHealth;
        }

        // 지금 런을 치우고 다시 시작한다. 씬을 다시 불러오지 않아 빌드 설정에 씬을 등록하지 않아도 된다.
        private void Restart(bool backToMenu)
        {
            StartCoroutine(RestartRoutine(backToMenu));
        }

        private IEnumerator RestartRoutine(bool backToMenu)
        {
            finalRetryActive = false;
            TeardownWorld();
            yield return null; // Destroy가 끝난 다음 프레임에 새로 만든다
            yield return StageScene.Close(); // 스테이지 씬을 내리고 쓰지 않는 리소스 해제 (I5)

            // 판이 끝났으면(포기·쓰러짐·클리어) 이어한 런의 모드도 끝난다: 도시·새 런은 설정의 모드로 (버그 점검 2026-11-24 — 개발자 모드 저장을 이어하고 끝나면 일반 설정인데 도시가 개발자 모드였던 것)
            if (backToMenu || !GameSession.FeatureTest) RestoreSettingsDevMode();

            // 영혼석 (2026-12-03, 런 도중 저장은 쉼터에서만): 판이 끝났거나(쓰러짐·클리어 — 이미 쌓음) 포기했거나 이어 할 쉼터 저장이 없으면 쌓는다.
            // 쉼터 저장이 남은 채 스테이지 도중 시작 화면으로 나가면 그 스테이지 몫은 버린다 (이어 하면 같은 스테이지를 처음부터 하므로 다시 캘 수 있었던 것)
            if (!backToMenu || RunStats.Ended || !RunSave.Exists) RunStats.CommitHeartDust();

            if (backToMenu) ShowMenu();
            else if (!GameSession.FeatureTest)
            {
                RunSave.Clear(); // 포기·끝난 판은 이어하기로 되살리지 않는다 (예전 다시 시작의 BuildWorld(null)와 같음, 리뷰 MEDIUM)
                ShowCity(CityArrival.AfterRun); // 일반 판이 끝나거나 포기하면 도시로 (CityDesign.md 2절)
            }
            else BuildWorld(null);
        }

        // 쉼터 창이 열려 있는 동안 다음 스테이지 방 배치·지형을 다른 스레드에서 미리 만든다 (I5, StagePrebuild — 순수 C#이라 스레드 안전).
        // 출발할 때 BuildWorld가 같은 시드·스테이지면 받아 쓰고, 아직 덜 끝났으면 끝날 때까지 기다린다(직접 만드는 것보다 늦지 않음).
        private System.Threading.Tasks.Task<StagePrebuild> prebuild;
        private (int seed, float target, int stage) prebuildKey; // 덜 끝난 것을 기다리기 전에 다른 판이면 버리려고

        private void StartPrebuild(RunSave.Data data)
        {
            prebuild = null;
            if (!roomGrid || data == null) return;
            int stage = StageRoster.Clamp(data.stage);
            int stageSeed = RunFlowRule.StageSeed(data.seed, stage);
            float target = data.targetSeconds > 0f ? data.targetSeconds : targetMinutes * 60f;
            prebuildKey = (stageSeed, target, stage);
            prebuild = System.Threading.Tasks.Task.Run(() => StagePrebuild.Build(stageSeed, target, stage));
        }

        private StagePrebuild TakePrebuilt(int stageSeed, float targetSeconds, int stage)
        {
            var task = prebuild;
            prebuild = null;
            if (task == null) return null;
            if (prebuildKey.seed != stageSeed || prebuildKey.stage != stage || prebuildKey.target != targetSeconds) return null; // 다른 판 (시작 화면에서 새 판 등): 기다리지 않고 버림
            try
            {
                var built = task.Result; // 덜 끝났으면 여기서 기다린다
                return built != null && built.Matches(stageSeed, targetSeconds, stage) ? built : null;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Stage] 미리 만든 스테이지를 못 써서 지금 만든다: {e.Message}");
                return null;
            }
        }

        // 지금 판(스테이지)의 플레이어·맵·HUD·남은 마법을 치운다. 다시 시작·쉼터 가기가 같이 쓴다.
        private void TeardownWorld()
        {
            if (hud != null) Destroy(hud);
            if (cheats != null) Destroy(cheats);
            if (minimap != null) Destroy(minimap);
            if (featureTools != null) Destroy(featureTools);
            if (player != null) Destroy(player);
            if (streamer != null) Destroy(streamer.gameObject); // 청크, 적, 함정이 모두 이 아래에 있다
            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(projectile.gameObject);
            // 땅에 남는 마법(불꽃 벽·땅 가시·물안개)도 씬 뿌리에 있어 새 판까지 남지 않게 치운다 (지운 플레이어 능력치로 계속 때리던 것)
            foreach (var wall in FindObjectsByType<FireWall>(FindObjectsSortMode.None)) Destroy(wall.gameObject);
            foreach (var spike in FindObjectsByType<GroundSpike>(FindObjectsSortMode.None)) Destroy(spike.gameObject);
            foreach (var mist in FindObjectsByType<MistZone>(FindObjectsSortMode.None)) Destroy(mist.gameObject);
        }

        // 플레이어를 쫓아다니는 카메라를 준비하고, 시야를 스테이지 안으로 제한한다 (전투 구역에서는 ArenaZone이 잠깐 좁힌다).
        private void SetupCamera(ChunkStreamer stageStreamer, PlayerMovement playerMovement)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cameraObject.AddComponent<Camera>();
                if (FindAnyObjectByType<AudioListener>() == null) cameraObject.AddComponent<AudioListener>(); // GameAudio가 이미 둔 경우 중복 방지
                cam.orthographicSize = 6f;
            }

            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.165f, 0.13f, 0.31f); // 팔레트 night (배경 그림이 없을 때)
            var background = ParallaxBackground.Attach(cam, stageStreamer.WorldBounds);
            background.SetRoom(stageStreamer.IsRoomMode ? stageStreamer.CurrentRoom : -1); // 첫 방은 이미 들어온 뒤라 지금 방으로 맞춘다
            if (stageStreamer.IsRoomMode)
            {
                stageStreamer.RoomEntered -= background.SetRoom;
                stageStreamer.RoomEntered += background.SetRoom;
            }

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();

            follow.SetBounds(stageStreamer.CameraBounds); // 방 격자 모드에서는 지금 방 (방을 옮길 때마다 스트리머가 바꾼다)
            follow.SetTarget(playerMovement.transform);
        }
    }
}
