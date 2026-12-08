using System;

namespace IBlameYou.Systems
{
    // 아루·벨 한마디 (2026-12-06 자동 개발, 글은 모두 가안 — 사람 확인 전).
    // 사람 결정 K3 "인과율이 오르면 대사 + 배경 + 음악이 어두워진다"의 대사 쪽: 배경·음악은 GloomRule로 이미 어두워지는데
    // 아루·벨 대사 자체가 없어 미뤄 두었다. 판 안 몇몇 순간에 플레이어 머리 위로 둘이 한 줄씩 주고받는다 (Story.md 1장 성격·입버릇).
    // 인과율이 보통 이상이면 GloomRule.UseGloomyLine대로 어두운 대화를 고른다. 숫자·힌트는 없다.
    // 플레이를 막지 않게 짧게, 드물게: 같은 순간은 스테이지마다 한 번(체력 낮음만 쿨다운), 대화 사이 최소 간격.
    public enum BanterMoment
    {
        StageStart,   // 스테이지 첫 방
        MidBossDoor,  // 중간보스 방에 처음 들어감
        BossDoor,     // 보스 방에 처음 들어감
        PuzzleRoom,   // 퍼즐 방에 처음 들어감
        Village,      // 마을 방에 처음 들어감
        LowHealth,    // 체력이 25% 아래로 떨어짐
        EliteDown,    // 정예를 쓰러뜨림
        MidBossDown,  // 중간보스를 모두 쓰러뜨림
        StageClear,   // 출구를 밟음 (스테이지 5는 엔딩 판정이 먼저라 말하지 않는다)
        RestArrive,   // 스테이지 사이 쉼터에 도착
        ManaSpring,   // 마나 샘 방에 처음 들어감
        AlignmentRoom,// 선악도 방에 처음 들어감 (선악도 숫자·힌트는 말하지 않는다)
        CityAfterRun, // 판을 마치고 걸어 다니는 도시 광장에 옴 (탑지기 한마디 뒤)
        RouletteAru,  // A·B 선택지가 갈려 룰렛이 아루 쪽을 골랐다 (벨이 투덜)
        RouletteBel,  // 룰렛이 벨 쪽을 골랐다 (아루가 투덜)
        TreasureGoblin, // 보물 고블린이 있는 방에 들어감
        TreasureRoom,   // 보물 방에 처음 들어감
        ForestStart,    // 스테이지 2 숲 첫 방 (2026-12-06, StageStart 대신. 3~5 테마는 미정이라 숲 이야기는 2에서만)
        NewMonster,     // 처음 보는 적을 쓰러뜨려 몬스터 도감에 올랐다 (2026-12-06, Core/MonsterCodexLog.NewEntry)
        ForestBossDoor, // 스테이지 2 보스(코볼트 족장) 방에 처음 들어감 (BossDoor 대신)
        NetSnared,      // 코볼트 그물에 처음 걸림 (Systems/StatusEffects/NetSnare.Caught)
        CursedChest,    // 저주받은 상자를 깨움 (Stage/CursedChest.Awakened)
        BombFired,      // 불 마법으로 폭탄 고블린을 터뜨림 (2026-12-06, BombGoblinController.FireDetonated) — "누구 탓" 거리
        BombDefused,    // 물 마법으로 폭탄 고블린 도화선을 끔 (BombGoblinController.Defused)
        CounterHint,    // 상성 금고에서 틀려서 벽화 힌트가 깜빡이기 시작 (Puzzles/CounterSeal.HintShown)
        HalfwayStart,   // 스테이지 3·4 첫 방 (2026-12-06, StageStart 대신 — 테마 말고 "얼마나 왔나" 이야기만)
        FinalStageStart,// 마지막 스테이지(5) 첫 방
        LanternFaded,   // 꺼지는 등불: 시간이 다 돼 등불이 모두 꺼짐 (2026-12-06, Puzzles/LanternPuzzle.Faded) — "누구 탓" 거리
        ShamanDrumStopped, // 불 마법으로 코볼트 주술사의 치유 북을 멎게 함 (2026-12-07, KoboldShamanController.HealInterrupted)
        BurrowFlushed,  // 물 마법으로 땅굴 코볼트를 끌어냄 (2026-12-07, BurrowKoboldController.Flushed)
        ComboStrike,    // 아루 연계 베기 (2026-12-07, AruMelee.ComboStruck) — 스테이지마다 한 번
        BatShotDown,    // 맴도는 덤불 박쥐를 쓰러뜨림 (2026-12-07, ForestBatController.ShotDownAloft)
        EliteFrenzy,    // 스테이지 3~5 성난 정예가 체력 반 아래에서 달아오름 (2026-12-07, EliteAffixMark.Frenzy)
        WispSnuffed,    // 떠도는 정령: 틀린 속성으로 켜진 정령이 모두 꺼짐 (2026-12-07, Puzzles/WispPuzzle.Snuffed) — "누구 탓" 거리
        FlawlessClear,  // 전투 구역을 피해 없이 돌파 (2026-12-08, ArenaZone.FlawlessCleared)
        ShadowLit,      // 숨은 발판 방: 불 마법으로 발판을 비춤 (2026-12-08, Puzzles/ShadowStep.FireRevealed)
        TrapCrush,      // 떨어진 종유석·통나무가 적을 쓰러뜨림 (2026-12-08, Traps/Stalactite.EnemyCrushed)
        FlameDoused,    // 물 마법으로 분출구 불을 끔 (2026-12-08, Traps/FlameJetTrap.Doused)
        ArrowPlugged,   // 땅 마법으로 화살 발사대를 막음 (2026-12-08, Traps/ArrowTrap.Plugged)
        ArrowParried,   // 아루 베기로 화살·그물을 쳐냄 (2026-12-08, Player/AruMelee.Parried)
        TwinCrystals,   // 쌍둥이 수정을 공명시킴 (2026-12-08, ChunkStreamer.TwinCrystalsSolved)
        BloodOffered,   // 피의 제단에 피를 바침 (2026-12-08, ChunkStreamer.BloodOffered) — "누구 탓" 거리
        ChallengeWon,   // 도전 석판 싸움을 돌파 (2026-12-08, ArenaZone.ChallengeCleared)
        BountyClaimed,  // 현상금 표적을 제때 쓰러뜨림 (2026-12-09, BountyMark.Claimed)
        WishDud,        // 소원 우물이 꽝 (2026-12-09, ChunkStreamer.WishMade) — "누구 탓" 거리
        WishJackpot,    // 소원 우물 대박 (2026-12-09, ChunkStreamer.WishMade)
        ElementReaction, // 속성 반응이 처음 터짐 (2026-12-09, ElementReactions.Reacted, 방마다 한 번쯤)
        EchoMissed,     // 메아리 종: 틀린 종을 쳐서 처음부터 (2026-12-08, Puzzles/EchoBellPuzzle.Missed) — "누구 탓" 거리
    }

    public struct BanterLine
    {
        public bool Bel;     // false = 아루(A), true = 벨(B)
        public string Text;

        public BanterLine(bool bel, string text)
        {
            Bel = bel;
            Text = text;
        }

        public string Speaker => Bel ? "벨" : "아루";
    }

    public static class BanterRule
    {
        public const float MinGap = 25f;          // 대화와 대화 사이 최소 (초)
        public const float LowHealthCooldown = 120f;
        public const float LowHealthRatio = 0.25f;
        public const float FirstDelay = 1.2f;     // 방에 들어가고 말풍선이 뜨기까지 (방 전환 연출과 겹치지 않게)

        // 줄마다 "A:" 아루 / "B:" 벨
        private static readonly string[][] StageStartLines =
        {
            new[] { "A:좋아, 간다! 생각은 나중에!", "B:그 '나중에'가 온 적이 없잖아." },
            new[] { "B:지도부터 보자. 방이 몇 개냐면…", "A:걸으면서 봐!" },
            new[] { "A:오늘은 내가 앞장선다.", "B:몸은 하나거든?" },
            new[] { "B:이번엔 마나 아껴. 순간이동 남발 금지.", "A:네네, 반장님." },
        };
        private static readonly string[][] StageStartGloomy =
        {
            new[] { "A:…또 여기네.", "B:세지 마. 세면 더 무거워져." },
            new[] { "B:몸이 좀 무겁지 않아?", "A:…기분 탓이겠지." },
            new[] { "A:이번엔 진짜 끝까지 가자.", "B:…저번에도 그렇게 말했어." },
        };
        private static readonly string[][] MidBossDoorLines =
        {
            new[] { "A:중간 점검이다!", "B:시험이라면 자신 있어." },
            new[] { "B:안에서 큰 기척이 나.", "A:크면 맞히기 쉽겠네!" },
        };
        private static readonly string[][] MidBossDoorGloomy =
        {
            new[] { "A:…여기도 지나가야 해?", "B:돌아갈 길은 없어." },
        };
        private static readonly string[][] BossDoorLines =
        {
            new[] { "B:저 문 너머야. 느낌이 안 좋아.", "A:그럼 빨리 끝내면 되지!" },
            new[] { "A:큰 녀석 냄새가 나.", "B:마나 다 찼을 때 들어가자. 제발." },
            new[] { "B:계획: 피하고, 맞히고, 또 피한다.", "A:그거 계획 맞아?" },
        };
        private static readonly string[][] BossDoorGloomy =
        {
            new[] { "A:…저 안에서 또 쓰러지면.", "B:그 생각은 하지 마." },
            new[] { "B:이번엔 네 탓 안 할게.", "A:…그게 더 무섭다." },
        };
        private static readonly string[][] PuzzleRoomLines =
        {
            new[] { "B:드디어 내 차례군.", "A:머리는 네가 써. 데려다주는 건 나." },
            new[] { "A:…이건 뭘 하라는 거야?", "B:주위부터 봐. 단서가 있을 거야." },
        };
        private static readonly string[][] VillageLines =
        {
            new[] { "A:오, 모자 쓴 슬라임이다!", "B:골드부터 세 보자." },
            new[] { "B:여기선 좀 쉬어 가자.", "A:배고파. 식당 어디야?" },
        };
        private static readonly string[][] LowHealthLines =
        {
            new[] { "B:체력! 체력 봐!", "A:보고 있어! 피하는 중이야!" },
            new[] { "A:아야… 방금 누가 맞았어?", "B:우리. 우리 둘 다." },
            new[] { "B:그러니까 내가 먼저 하자고 했잖아.", "A:지금 그 말 할 때야?!" },
        };
        private static readonly string[][] LowHealthGloomy =
        {
            new[] { "A:…또야?", "B:정신 차려. 아직이야." },
            new[] { "B:몸이… 흐려지는 것 같아.", "A:버텨. 같이 버텨." },
        };
        private static readonly string[][] EliteDownLines =
        {
            new[] { "A:봤지? 내 발놀림!", "B:마법은 내가 쐈거든." },
            new[] { "B:계산대로야.", "A:계산 안 했잖아, 방금." },
        };
        private static readonly string[][] EliteDownGloomy =
        {
            new[] { "A:…해냈다.", "B:응. 아직은." },
        };
        private static readonly string[][] MidBossDownLines =
        {
            new[] { "A:…쟤들은 안 싸우네.", "B:…그러게." },
            new[] { "B:중간 점검 통과.", "A:점수는?" },
        };
        private static readonly string[][] StageClearLines =
        {
            new[] { "A:끝! 다음!", "B:잠깐, 숨 좀 쉬고." },
            new[] { "B:생각보다 할 만했네.", "A:그치? 내 덕이지?" },
        };
        private static readonly string[][] StageClearGloomy =
        {
            new[] { "B:…살았다.", "A:이번엔." },
        };

        private static readonly string[][] RestArriveLines =
        {
            new[] { "A:모닥불이다! 좀 앉자.", "B:샘물부터 마셔. 상처 보이잖아." },
            new[] { "B:다음 스테이지 준비부터 하자.", "A:준비는 걸으면서 해도 돼." },
            new[] { "A:방금 거, 내가 잘했지?", "B:절반은 내 마법이었어." },
        };
        private static readonly string[][] RestArriveGloomy =
        {
            new[] { "B:…불이 좀 약하네.", "A:우리 탓은 아니겠지." },
            new[] { "A:여기까지는 왔어.", "B:…응. 여기까지는." },
        };
        private static readonly string[][] ManaSpringLines =
        {
            new[] { "B:마나 샘이야. 머리가 맑아져.", "A:그럼 이제 막 써도 되지?" },
        };
        private static readonly string[][] AlignmentRoomLines =
        {
            new[] { "A:여긴 뭔가 고르는 곳 같은데.", "B:이번엔 같은 걸 고르자. 제발." },
            new[] { "B:어느 쪽이 맞는 걸까.", "A:생각은 나중에!" },
        };

        private static readonly string[][] CityAfterRunLines =
        {
            new[] { "A:다시 도시다.", "B:한 판 더? 계획부터 세우고." },
            new[] { "B:영혼석 생겼어. 탑부터 가.", "A:성문부터 가고 싶은데." },
            new[] { "A:다음엔 진짜 끝까지 간다.", "B:그 말, 기억해 둘게." },
        };
        private static readonly string[][] CityAfterRunGloomy =
        {
            new[] { "B:…몇 번째지?", "A:세지 말자며." },
            new[] { "A:몸이 점점 내 것 같지 않아.", "B:…나도." },
        };

        private static readonly string[][] RouletteAruLines =
        {
            new[] { "B:…내 걸 골랐어야 했는데.", "A:룰렛이 그렇대잖아!" },
            new[] { "A:봤지? 룰렛도 내 편이야.", "B:나중에 탓하기 없기다." },
            new[] { "B:이건 네 탓이다. 기억해 둘게.", "A:기억은 무슨!" },
        };
        private static readonly string[][] RouletteBelLines =
        {
            new[] { "A:에이, 내 쪽이 더 재밌었는데.", "B:재미로 고르는 거 아니거든." },
            new[] { "B:당연한 결과야.", "A:룰렛한테 뇌물 줬지?" },
            new[] { "A:잘못되면 네 탓이다?", "B:잘되면 내 덕이고." },
        };

        private static readonly string[][] TreasureGoblinLines =
        {
            new[] { "A:저 고블린, 금화 자루 멨어!", "B:쫓아! 아니, 순간이동!" },
            new[] { "B:도둑이다. 놓치면 손해야.", "A:달리기라면 맡겨!" },
        };
        private static readonly string[][] TreasureRoomLines =
        {
            new[] { "B:상자다. 이번엔 함정 아니겠지?", "A:열어 보면 알지!" },
            new[] { "A:보물 냄새!", "B:그건 그냥 먼지 냄새야." },
        };

        private static readonly string[][] ForestStartLines =
        {
            new[] { "A:우와, 나무다! 풀밭보다 숨을 데가 많겠다.", "B:적한테도 숨을 데가 많다는 뜻이야." },
            new[] { "B:바닥 덩굴 조심해. 불로 태우면 길이 열려.", "A:태우는 건 자신 있지!" },
            new[] { "A:여긴 고블린 말고 코볼트도 나온다며?", "B:고블린보다 한 수 위래. 방심 금지." },
        };
        private static readonly string[][] ForestStartGloomy =
        {
            new[] { "B:숲이 우리를 보는 것 같아.", "A:…기분 탓이겠지." },
            new[] { "A:여기까지 오는 데 몇 번 쓰러졌더라.", "B:세지 마. 앞만 봐." },
        };
        private static readonly string[][] NewMonsterLines =
        {
            new[] { "A:방금 그거, 처음 보는 녀석이었지?", "B:응. 도감에 적어 둘게." },
            new[] { "B:생김새랑 버릇, 기억해 둬.", "A:기억은 네 담당이잖아." },
            new[] { "A:새 친구 사귀었다!", "B:방금 쓰러뜨린 걸 친구라고 하지 마." },
        };
        private static readonly string[][] NewMonsterGloomy =
        {
            new[] { "B:또 하나 늘었네. 우리가 쓰러뜨린 것.", "A:…적은 적이야." },
        };

        private static readonly string[][] ForestBossDoorLines =
        {
            new[] { "B:늑대 냄새. 족장이 둘을 데리고 있대.", "A:셋이면 한 번에 셋 다 맞히면 되지!" },
            new[] { "A:족장님 계십니까~", "B:노크하지 마!" },
        };
        private static readonly string[][] NetSnaredLines =
        {
            new[] { "A:으악, 그물! 못 움직이겠어!", "B:키를 마구 눌러! 그동안 내가 쏠게." },
            new[] { "B:또 걸렸어?", "A:이번 그물은 유난히 끈적하다고!" },
            new[] { "A:벨, 나 좀 꺼내 줘!", "B:손은 네 담당이잖아. 버둥거려." },
        };
        private static readonly string[][] CursedChestLines =
        {
            new[] { "B:그러니까 함부로 만지지 말랬지!", "A:보물 상자처럼 생겼단 말이야!" },
            new[] { "A:상자가 움직였어!", "B:저주야. 이기면 풀려." },
        };
        private static readonly string[][] BombFiredLines =
        {
            new[] { "A:벨! 방금 불 쏜 거 너지!", "B:어차피 터질 거였어. 저쪽에서." },
            new[] { "B:봤어? 적까지 같이 날아갔어.", "A:내 앞머리도 같이 날아갔거든?" },
            new[] { "A:터뜨리기 전에 말 좀 해!", "B:펑. 이제 말했어." },
        };
        private static readonly string[][] BombFiredGloomy =
        {
            new[] { "A:…일부러 내 쪽에서 터뜨렸지.", "B:아니야. …아마도." },
        };
        private static readonly string[][] BombDefusedLines =
        {
            new[] { "B:치익. 불 껐어.", "A:살았다! 물 마법 최고!" },
            new[] { "A:불 붙은 거 봤어?", "B:응, 그래서 물 끼얹었잖아." },
        };
        private static readonly string[][] CounterHintLines =
        {
            new[] { "B:같은 색은 튕겨 나가네.", "A:벽에 그려진 고리… 화살표 쪽?" },
            new[] { "A:불 문양이면 불 아니야?", "B:불을 이기는 걸 쏘라는 거야." },
        };
        private static readonly string[][] ShamanDrumLines =
        {
            new[] { "B:북 소리 멈췄다!", "A:불 붙은 북은 안 치는구나." },
            new[] { "A:저 북 때문에 자꾸 살아나!", "B:그러니까 불로 북부터 태우자고." },
        };
        private static readonly string[][] BurrowFlushedLines =
        {
            new[] { "B:물 한 바가지면 나오잖아.", "A:콜록거리는 거 봐. 지금 때려!" },
            new[] { "A:발밑에서 튀어나오는 거 싫어.", "B:흙더미 보이면 나한테 말해." },
        };
        private static readonly string[][] ComboStrikeLines =
        {
            new[] { "A:네가 맞힌 데 바로 벴어!", "B:…처음으로 손발이 맞았네." },
            new[] { "B:내가 먼저 맞혔으니까 내 공이야.", "A:마무리는 나잖아!" },
        };
        private static readonly string[][] ComboStrikeGloomy =
        {
            new[] { "A:…호흡은 맞네.", "B:몸이 하나라서겠지." },
        };
        private static readonly string[][] BatShotDownLines =
        {
            new[] { "B:봤지? 공중에서 떨어뜨렸어.", "A:내가 높이 뛰어 줘서잖아." },
            new[] { "A:박쥐는 위로 뛰면 닿아.", "B:뛰기 전에 말 좀 해 줘." },
        };
        private static readonly string[][] EliteFrenzyLines =
        {
            new[] { "A:저거 화났어! 빨개졌어!", "B:반 남았다는 뜻이야. 몰아붙여." },
            new[] { "B:성나면 빨라져. 붙지 마.", "A:붙어야 때리지!" },
        };
        private static readonly string[][] EliteFrenzyGloomy =
        {
            new[] { "A:…화난 건 저쪽만이 아니야.", "B:알아. 끝내고 얘기해." },
        };
        private static readonly string[][] WispSnuffedLines =
        {
            new[] { "A:다 꺼졌잖아!", "B:그 정령이 원을 그리는 줄 알았어…" },
            new[] { "B:벽화 다시 봐. 길 모양이랑 색.", "A:빙글빙글 도는 게 무슨 색이었지?" },
        };
        private static readonly string[][] WispSnuffedGloomy =
        {
            new[] { "A:…또 꺼졌네.", "B:내 탓이라고 하고 싶은 거지." },
        };
        private static readonly string[][] FlawlessClearLines =
        {
            new[] { "A:한 대도 안 맞았어!", "B:내가 다 먼저 쓰러뜨려서야." },
            new[] { "B:오늘 피하는 거 좀 하네.", "A:오늘'만'이 아니거든?" },
            new[] { "A:우리 혹시 잘 맞는 거 아냐?", "B:…착각이야. 골드나 주워." },
        };
        private static readonly string[][] FlawlessClearGloomy =
        {
            new[] { "A:…안 다쳤다.", "B:다치면 또 돌아와야 하니까." },
        };
        private static readonly string[][] ShadowLitLines =
        {
            new[] { "B:봤지? 저기, 저기, 저기.", "A:빨리 꺼지잖아! 다시 한 번!" },
            new[] { "A:발판이 저기 있었어?", "B:외워. 마나 아까우니까." },
        };
        private static readonly string[][] ShadowLitGloomy =
        {
            new[] { "B:…어두운 데는 익숙하잖아.", "A:그래서 더 싫은 거야." },
        };
        private static readonly string[][] TrapCrushLines =
        {
            new[] { "A:우와, 납작해졌다!", "B:내가 노린 거야. 진짜로." },
            new[] { "B:위를 봤어야지.", "A:그 말, 나한테도 하는 거지?" },
        };
        private static readonly string[][] FlameDousedLines =
        {
            new[] { "B:치익. 이걸로 한 번 살려 준 거야.", "A:불 끄는 건 원래 네 일이잖아." },
            new[] { "A:지금! 지금 지나간다!", "B:뛰어, 금방 다시 마른다!" },
        };
        private static readonly string[][] ArrowPluggedLines =
        {
            new[] { "B:구멍에 흙 한 줌. 끝.", "A:…처음부터 그렇게 하지 그랬어." },
            new[] { "A:화살 안 나온다!", "B:5초야. 서둘러." },
        };
        private static readonly string[][] ArrowParriedLines =
        {
            new[] { "A:봤어? 화살을 베었어!", "B:운이야. 다음엔 그냥 피해." },
            new[] { "B:…방금 그거 일부러 한 거야?", "A:당연하지. (아마도)" },
        };
        private static readonly string[][] TwinCrystalLines =
        {
            new[] { "A:하나, 둘… 지금!", "B:네가 반 박자 늦었어. 그래도 됐네." },
            new[] { "B:내 마법이 먼저 닿았어.", "A:아니거든? 내 칼이 먼저였거든?" },
            new[] { "A:우리 박자 맞았다!", "B:…이번 한 번만 인정할게." },
        };
        private static readonly string[][] TwinCrystalGloomy =
        {
            new[] { "B:…같이 울리네. 한 몸이라서.", "A:그 말 좀 그만해." },
        };
        private static readonly string[][] BloodOfferedLines =
        {
            new[] { "A:야! 누가 바치자고 했어?!", "B:W 누른 건 너잖아." },
            new[] { "B:유물이 좋아야 할 텐데.", "A:안 좋으면 네 탓이야." },
            new[] { "A:어지러워…", "B:한 몸이라 나도 어지럽거든." },
        };
        private static readonly string[][] BloodOfferedGloomy =
        {
            new[] { "B:…피 냄새가 익숙해지면 안 되는데.", "A:그러니까 빨리 가자." },
        };
        private static readonly string[][] ChallengeWonLines =
        {
            new[] { "A:봤지? 도전하길 잘했잖아!", "B:도전한다고 고른 건 나야." },
            new[] { "B:…생각보다 단단했어.", "A:그래도 골드는 두둑하다!" },
            new[] { "A:다음 석판도 하자!", "B:체력 보고 말해." },
        };
        private static readonly string[][] BountyLines =
        {
            new[] { "A:왕관 녀석 잡았다!", "B:골드 줍는 건 내가 할게." },
            new[] { "B:시간 안에 끝냈네.", "A:내 칼이 빨랐지!" },
            new[] { "A:현상금은 반반이다?", "B:우린 지갑도 하나야." },
        };
        private static readonly string[][] WishDudLines =
        {
            new[] { "A:…방금 그거 우리 골드였지?", "B:던지자고 한 건 너야." },
            new[] { "B:소원을 뭐라고 빌었는데?", "A:…골드 더 많이." },
            new[] { "A:우물이 먹튀했어!", "B:우물 탓이 아니라 네 탓이야." },
        };
        private static readonly string[][] WishJackpotLines =
        {
            new[] { "A:봐! 우물이 돈을 뱉었어!", "B:…한 번 더 던지면 안 되나?" },
            new[] { "B:이번엔 내 소원이 이긴 거야.", "A:내 동전이었거든?" },
        };
        private static readonly string[][] ElementReactionLines =
        {
            new[] { "A:방금 뭐야, 펑 했어!", "B:물 다음에 불. 과학이야." },
            new[] { "B:젖은 데에 흙을 부으면 진흙이지.", "A:…그건 나도 알아." },
            new[] { "A:불이 옆 녀석한테 옮겨 붙었어!", "B:바람이 좀 도와줬지." },
        };
        private static readonly string[][] BountyGloomy =
        {
            new[] { "B:…누가 저 녀석에게 값을 매긴 걸까.", "A:생각하지 마. 줍기나 하자." },
        };
        private static readonly string[][] ChallengeWonGloomy =
        {
            new[] { "A:…이겼다.", "B:이번엔. 늘 이기지는 못해." },
        };
        private static readonly string[][] EchoMissedLines =
        {
            new[] { "B:도-미-솔이었잖아! 왜 거길 쳐?", "A:네 마법이 먼저 엉뚱한 데 맞았거든?" },
            new[] { "A:한 번만 더 들려줘.", "B:악보 돌 쳐. 이번엔 잘 들어." },
            new[] { "B:…음치구나, 너.", "A:우리 한 몸이야. 그럼 너도 음치야." },
        };
        private static readonly string[][] EchoMissedGloomy =
        {
            new[] { "A:…종소리가 왜 이렇게 슬프지.", "B:틀려서 그래. 다시 하자." },
        };
        private static readonly string[][] TrapCrushGloomy =
        {
            new[] { "A:…저렇게 끝나는 거구나.", "B:우리는 아니야. 아직은." },
        };
        private static readonly string[][] LanternFadedLines =
        {
            new[] { "A:아, 꺼졌다!", "B:네가 발판에서 미끄러져서잖아." },
            new[] { "B:너무 느렸어.", "A:내가 데려다주는 속도는 최선이었거든?" },
        };
        private static readonly string[][] LanternFadedGloomy =
        {
            new[] { "B:…또 꺼졌네.", "A:다시 하자. 이번엔 빨리." },
        };
        private static readonly string[][] HalfwayStartLines =
        {
            new[] { "A:벌써 반 넘게 왔다!", "B:반 넘게 남았다고도 할 수 있지." },
            new[] { "B:적들이 점점 단단해져.", "A:우리도 단단해졌거든." },
            new[] { "A:길이 점점 꼬이네.", "B:끝은 있어. 우리가 느릴 뿐." },
        };
        private static readonly string[][] HalfwayStartGloomy =
        {
            new[] { "B:…여기까지 오는 데 몇 번이었지?", "A:세지 말자며." },
        };
        private static readonly string[][] FinalStageStartLines =
        {
            new[] { "A:마지막이다. 이번엔 진짜로.", "B:끝나면 누구 탓인지 따지자." },
            new[] { "B:여기만 넘으면 돼.", "A:넘으면… 그다음은?" },
        };
        private static readonly string[][] FinalStageStartGloomy =
        {
            new[] { "A:…끝까지 같이 가는 거지?", "B:몸이 하나잖아. 당연하지." },
        };
        private static readonly string[][] CursedChestGloomy =
        {
            new[] { "B:…또 네 손이 먼저 나갔어.", "A:알아. 미안." },
        };

        // 룰렛이 정한 쪽 (choiceResult가 아루가 고른 것과 같으면 아루). 둘이 같은 걸 골라 룰렛이 안 돌았으면 null.
        public static BanterMoment? ForRoulette(bool spun, int choiceA, int result) =>
            !spun ? (BanterMoment?)null : result == choiceA ? BanterMoment.RouletteAru : BanterMoment.RouletteBel;

        public static int MomentCount => Enum.GetValues(typeof(BanterMoment)).Length;

        // 어두운 대화가 없는 순간은 null (늘 보통 대화)
        internal static string[][] Table(BanterMoment moment, bool gloomy)
        {
            switch (moment)
            {
                case BanterMoment.StageStart: return gloomy ? StageStartGloomy : StageStartLines;
                case BanterMoment.MidBossDoor: return gloomy ? MidBossDoorGloomy : MidBossDoorLines;
                case BanterMoment.BossDoor: return gloomy ? BossDoorGloomy : BossDoorLines;
                case BanterMoment.PuzzleRoom: return gloomy ? null : PuzzleRoomLines;
                case BanterMoment.Village: return gloomy ? null : VillageLines;
                case BanterMoment.LowHealth: return gloomy ? LowHealthGloomy : LowHealthLines;
                case BanterMoment.EliteDown: return gloomy ? EliteDownGloomy : EliteDownLines;
                case BanterMoment.MidBossDown: return gloomy ? null : MidBossDownLines;
                case BanterMoment.StageClear: return gloomy ? StageClearGloomy : StageClearLines;
                case BanterMoment.RestArrive: return gloomy ? RestArriveGloomy : RestArriveLines;
                case BanterMoment.ManaSpring: return gloomy ? null : ManaSpringLines;
                case BanterMoment.AlignmentRoom: return gloomy ? null : AlignmentRoomLines;
                case BanterMoment.CityAfterRun: return gloomy ? CityAfterRunGloomy : CityAfterRunLines;
                case BanterMoment.RouletteAru: return gloomy ? null : RouletteAruLines;
                case BanterMoment.RouletteBel: return gloomy ? null : RouletteBelLines;
                case BanterMoment.TreasureGoblin: return gloomy ? null : TreasureGoblinLines;
                case BanterMoment.TreasureRoom: return gloomy ? null : TreasureRoomLines;
                case BanterMoment.ForestStart: return gloomy ? ForestStartGloomy : ForestStartLines;
                case BanterMoment.NewMonster: return gloomy ? NewMonsterGloomy : NewMonsterLines;
                case BanterMoment.ForestBossDoor: return gloomy ? BossDoorGloomy : ForestBossDoorLines;
                case BanterMoment.NetSnared: return gloomy ? null : NetSnaredLines;
                case BanterMoment.CursedChest: return gloomy ? CursedChestGloomy : CursedChestLines;
                case BanterMoment.BombFired: return gloomy ? BombFiredGloomy : BombFiredLines;
                case BanterMoment.BombDefused: return gloomy ? null : BombDefusedLines;
                case BanterMoment.CounterHint: return gloomy ? null : CounterHintLines;
                case BanterMoment.HalfwayStart: return gloomy ? HalfwayStartGloomy : HalfwayStartLines;
                case BanterMoment.FinalStageStart: return gloomy ? FinalStageStartGloomy : FinalStageStartLines;
                case BanterMoment.LanternFaded: return gloomy ? LanternFadedGloomy : LanternFadedLines;
                case BanterMoment.ShamanDrumStopped: return gloomy ? null : ShamanDrumLines;
                case BanterMoment.BurrowFlushed: return gloomy ? null : BurrowFlushedLines;
                case BanterMoment.ComboStrike: return gloomy ? ComboStrikeGloomy : ComboStrikeLines;
                case BanterMoment.BatShotDown: return gloomy ? null : BatShotDownLines;
                case BanterMoment.EliteFrenzy: return gloomy ? EliteFrenzyGloomy : EliteFrenzyLines;
                case BanterMoment.WispSnuffed: return gloomy ? WispSnuffedGloomy : WispSnuffedLines;
                case BanterMoment.FlawlessClear: return gloomy ? FlawlessClearGloomy : FlawlessClearLines;
                case BanterMoment.ShadowLit: return gloomy ? ShadowLitGloomy : ShadowLitLines;
                case BanterMoment.TrapCrush: return gloomy ? TrapCrushGloomy : TrapCrushLines;
                case BanterMoment.FlameDoused: return FlameDousedLines;
                case BanterMoment.ArrowPlugged: return ArrowPluggedLines;
                case BanterMoment.ArrowParried: return ArrowParriedLines;
                case BanterMoment.TwinCrystals: return gloomy ? TwinCrystalGloomy : TwinCrystalLines;
                case BanterMoment.EchoMissed: return gloomy ? EchoMissedGloomy : EchoMissedLines;
                case BanterMoment.ChallengeWon: return gloomy ? ChallengeWonGloomy : ChallengeWonLines;
                case BanterMoment.BountyClaimed: return gloomy ? BountyGloomy : BountyLines;
                case BanterMoment.WishDud: return WishDudLines;
                case BanterMoment.WishJackpot: return WishJackpotLines;
                case BanterMoment.ElementReaction: return ElementReactionLines;
                case BanterMoment.BloodOffered: return gloomy ? BloodOfferedGloomy : BloodOfferedLines;
                default: return null;
            }
        }

        // 인과율 구간에 맞춰 고른 대화. seed는 음수여도 된다. 어두운 대화가 없는 순간은 보통 대화.
        public static BanterLine[] Pick(BanterMoment moment, int seed, int causality)
        {
            bool gloomy = GloomRule.UseGloomyLine(causality, seed & 0x7fffffff);
            var table = Table(moment, gloomy) ?? Table(moment, false);
            if (table == null || table.Length == 0) return new BanterLine[0];
            var lines = table[(int)((uint)seed % (uint)table.Length)];
            var result = new BanterLine[lines.Length];
            for (int i = 0; i < lines.Length; i++) result[i] = Parse(lines[i]);
            return result;
        }

        internal static BanterLine Parse(string raw) =>
            raw.StartsWith("B:") ? new BanterLine(true, raw.Substring(2)) : new BanterLine(false, raw.StartsWith("A:") ? raw.Substring(2) : raw);

        // 한 줄이 떠 있는 시간: 글자 수에 맞춰 1.8~4초
        public static float LineSeconds(string text)
        {
            int n = string.IsNullOrEmpty(text) ? 0 : text.Length;
            float t = 1.2f + 0.09f * n;
            return t < 1.8f ? 1.8f : t > 4f ? 4f : t;
        }

        // 중요한 순간: 간격을 무시하고, 말하던 대화도 끊고 말한다.
        // 쉼터·광장 도착은 클리어 한마디 바로 뒤라 간격에 걸려 사라지지 않게 (리뷰 HIGH), 룰렛은 둘이 막 다툰 순간이라 바로.
        public static bool Important(BanterMoment moment) =>
            moment == BanterMoment.BossDoor || moment == BanterMoment.ForestBossDoor || moment == BanterMoment.StageClear || moment == BanterMoment.MidBossDown
            || moment == BanterMoment.RestArrive || moment == BanterMoment.CityAfterRun
            || moment == BanterMoment.RouletteAru || moment == BanterMoment.RouletteBel;

        // 지금 말해도 되는가. sinceLast = 지난 대화가 끝나고 흐른 초 (처음이면 아주 큰 값), saidThisStage = 이번 스테이지에 이 순간을 말했는지,
        // sinceLowHealth = 지난 "체력 낮음" 대화 뒤 흐른 초, talking = 지금 다른 대화가 떠 있는지.
        public static bool ShouldSpeak(BanterMoment moment, float sinceLast, bool saidThisStage, float sinceLowHealth, bool talking)
        {
            if (moment == BanterMoment.LowHealth)
                return !talking && sinceLowHealth >= LowHealthCooldown && sinceLast >= MinGap;
            if (saidThisStage) return false;
            if (Important(moment)) return true;
            return !talking && sinceLast >= MinGap;
        }

        // 스테이지 첫 방 순간: 스테이지 2(숲)는 숲 이야기, 나머지는 보통 시작
        // 스테이지 첫 방: 1 = 보통, 2 = 숲, 3·4 = 반 넘게 옴, 마지막(5) = 마지막 (3~5 테마는 미정이라 테마 이야기는 하지 않는다)
        public static BanterMoment StartMoment(int stage)
        {
            if (stage == StageRoster.ForestStage) return BanterMoment.ForestStart;
            if (stage >= StageRoster.LastStage) return BanterMoment.FinalStageStart;
            if (stage > StageRoster.ForestStage) return BanterMoment.HalfwayStart;
            return BanterMoment.StageStart;
        }

        // 방 종류·스테이지 → 처음 들어갔을 때 말할 순간. 스테이지 2 보스 방은 숲 족장 이야기
        public static BanterMoment? ForRoom(RoomKind kind, int stage)
        {
            var moment = ForRoom(kind);
            return moment == BanterMoment.BossDoor && stage == StageRoster.ForestStage ? BanterMoment.ForestBossDoor : moment;
        }

        // 방 종류 → 처음 들어갔을 때 말할 순간 (없으면 null)
        public static BanterMoment? ForRoom(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.MidBoss: return BanterMoment.MidBossDoor;
                case RoomKind.Boss: return BanterMoment.BossDoor;
                case RoomKind.Puzzle: return BanterMoment.PuzzleRoom;
                case RoomKind.Village: return BanterMoment.Village;
                case RoomKind.ManaSpring: return BanterMoment.ManaSpring;
                case RoomKind.Alignment: return BanterMoment.AlignmentRoom;
                case RoomKind.Treasure: return BanterMoment.TreasureRoom;
                default: return null;
            }
        }
    }
}
