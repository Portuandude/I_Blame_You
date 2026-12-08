namespace IBlameYou.Systems
{
    // 가안 켜기·끄기 (2026-12-07 자동 개발): 사람 플레이 확인을 기다리는 가안(새 적·변이·뒤 스테이지 장치)을 하나씩 끄고 켜서
    // 비교해 볼 수 있게 한다. 기본은 모두 켬 (지금까지와 같음). 끄면 그 가안이 생기기 전의 동작으로 돌아간다.
    // 값은 Core/DraftFeatureSettings가 PlayerPrefs에 저장·불러오고, 시작 화면 "가안 켜기·끄기" 창(Core/DraftFeaturesWindow)에서 바꾼다.
    // 스테이지 방 배치는 판을 시작할 때(쉼터에서 미리 만들 때 포함) 읽으므로, 바꾼 값은 다음에 만드는 스테이지부터 적용된다.
    // 온라인에서는 호스트 값만 쓰인다 (적·지형을 호스트가 만든다).
    public enum DraftFeature
    {
        BombGoblin,    // 폭탄 고블린 (2026-12-06): 숲 고블린 자리 일부
        KoboldShaman,  // 코볼트 주술사 (2026-12-07): 숲 정예 자리 반반
        BurrowKobold,  // 땅굴 코볼트 (2026-12-07): 숲 병사 자리 일부
        ForestBat,     // 덤불 박쥐 (2026-12-07): 숲 슬라임 자리 일부
        EliteAffix,    // 정예 변이 날쌘·단단한·성난 (스테이지 3~5)
        ThreeWargs,    // 스테이지 4·5 보스 방 와르그 셋
        MidBossTempo,  // 스테이지 3~5 중간보스 박자
        LanternFade,   // 꺼지는 등불 (스테이지 3~)
        WindBoxDrift,  // 되밀리는 바람 상자 (스테이지 3~)
        RollingLogs,   // 굴러오는 통나무 (스테이지 3~)
        ComboStrike,   // 연계 베기 (벨 마법 1.2초 안 → 아루 베기 1.3배)
        TodaysSpecial, // 마을 식당 오늘의 특식 (2026-12-08)
        FlawlessGold,  // 무피해 돌파 골드 (2026-12-08)
        WarpStones,    // 워프석 (2026-12-08): 시작 방·마을·회복 샘
        ShadowStepPuzzle, // 퍼즐 방 숨은 발판 (2026-12-08): 끄면 퍼즐 순환 5종
        FlameDouse,    // 물 마법으로 불 분출구 끄기 (2026-12-08)
        ShootDownStalactite, // 마법으로 종유석·통나무 떨어뜨리기 (2026-12-08)
        PlugArrowTrap, // 땅 마법으로 화살 발사대 막기 (2026-12-08)
        ArrowParry,    // 아루 베기로 화살·그물 쳐내기 (2026-12-08)
        NetBurn,       // 불 마법으로 묶인 그물 태우기 (2026-12-08)
        TwinCrystals,  // 방 이벤트 쌍둥이 수정 (2026-12-08 20:22 UTC 실행): 베기 + 마법으로 함께 맞히기
        BloodAltar,    // 방 이벤트 피의 제단 (2026-12-08 20:22 UTC 실행): 체력 25%를 바치고 유물 상자
        ChallengeTablet, // 방 이벤트 도전 석판 (2026-12-08 20:22 UTC 실행): 둘이 고르면 적 체력 ×1.5 대신 골드
        EchoBellPuzzle, // 퍼즐 방 메아리 종 (2026-12-08 20:22 UTC 실행): 끄면 퍼즐 순환에서 빠짐
        BountyTarget,   // 전투 현상금 표적 (2026-12-09 실행): 왕관 적을 12초 안에 쓰러뜨리면 골드
        WishingWell,    // 방 이벤트 소원 우물 (2026-12-09 실행): 세로 전투 방, 골드를 던지면 회복·마나·대박·꽝
        ElementReactions, // 속성 반응 (2026-12-09 실행): 젖음+불 증기 폭발, 젖음+땅 진흙 늪, 화상+바람 불씨 확산
        StageBlessing    // 출발의 축복 (2026-12-09 실행): 시작 방 석상, A·B가 고르는 이번 스테이지 능력치
    }

    public static class DraftFeatures
    {
        public static readonly DraftFeature[] All =
        {
            DraftFeature.BombGoblin, DraftFeature.KoboldShaman, DraftFeature.BurrowKobold, DraftFeature.ForestBat,
            DraftFeature.EliteAffix, DraftFeature.ThreeWargs, DraftFeature.MidBossTempo, DraftFeature.LanternFade,
            DraftFeature.WindBoxDrift, DraftFeature.RollingLogs, DraftFeature.ComboStrike,
            DraftFeature.TodaysSpecial, DraftFeature.FlawlessGold, DraftFeature.WarpStones, DraftFeature.ShadowStepPuzzle,
            DraftFeature.FlameDouse, DraftFeature.ShootDownStalactite, DraftFeature.PlugArrowTrap,
            DraftFeature.ArrowParry, DraftFeature.NetBurn, DraftFeature.TwinCrystals, DraftFeature.BloodAltar, DraftFeature.ChallengeTablet, DraftFeature.EchoBellPuzzle, DraftFeature.BountyTarget, DraftFeature.WishingWell, DraftFeature.ElementReactions, DraftFeature.StageBlessing
        };

        // 꺼진 것만 표시 (기본 false = 켬). 판 생성이 백그라운드 스레드에서 읽어도 bool 한 칸이라 안전하다.
        private static readonly bool[] off = new bool[All.Length];

        public static bool On(DraftFeature feature)
        {
            int i = (int)feature;
            return i < 0 || i >= off.Length || !off[i];
        }

        public static void Set(DraftFeature feature, bool on)
        {
            int i = (int)feature;
            if (i >= 0 && i < off.Length) off[i] = !on;
        }

        // 모두 켬 (테스트 정리·"모두 켜기" 버튼)
        public static void Reset()
        {
            for (int i = 0; i < off.Length; i++) off[i] = false;
        }

        public static int OffCount
        {
            get
            {
                int n = 0;
                foreach (bool o in off) if (o) n++;
                return n;
            }
        }

        // 저장 키 (번호가 아니라 이름: 나중에 순서를 바꿔도 저장값이 엇갈리지 않게)
        public static string PrefKey(DraftFeature feature) => "IBY.Draft." + feature;

        public static string Label(DraftFeature feature)
        {
            switch (feature)
            {
                case DraftFeature.BombGoblin: return "폭탄 고블린 (숲)";
                case DraftFeature.KoboldShaman: return "코볼트 주술사 (숲 정예)";
                case DraftFeature.BurrowKobold: return "땅굴 코볼트 (숲)";
                case DraftFeature.ForestBat: return "덤불 박쥐 (숲)";
                case DraftFeature.EliteAffix: return "정예 변이 (스테이지 3~5)";
                case DraftFeature.ThreeWargs: return "보스 방 와르그 셋 (스테이지 4·5)";
                case DraftFeature.MidBossTempo: return "중간보스 빨라짐 (스테이지 3~5)";
                case DraftFeature.LanternFade: return "꺼지는 등불 (스테이지 3~5)";
                case DraftFeature.WindBoxDrift: return "되밀리는 바람 상자 (스테이지 3~5)";
                case DraftFeature.RollingLogs: return "굴러오는 통나무 (스테이지 3~5)";
                case DraftFeature.ComboStrike: return "연계 베기 (벨 마법 → 아루 베기)";
                case DraftFeature.TodaysSpecial: return "마을 식당 오늘의 특식";
                case DraftFeature.FlawlessGold: return "무피해 돌파 골드";
                case DraftFeature.WarpStones: return "워프석 (시작 방·마을·샘)";
                case DraftFeature.ShadowStepPuzzle: return "퍼즐 방 숨은 발판";
                case DraftFeature.FlameDouse: return "물 마법으로 불 분출구 끄기";
                case DraftFeature.ShootDownStalactite: return "마법으로 종유석·통나무 떨어뜨리기";
                case DraftFeature.PlugArrowTrap: return "땅 마법으로 화살 발사대 막기";
                case DraftFeature.ArrowParry: return "아루 베기로 화살·그물 쳐내기";
                case DraftFeature.NetBurn: return "불 마법으로 묶인 그물 태우기";
                case DraftFeature.TwinCrystals: return "방 이벤트 쌍둥이 수정 (베기 + 마법)";
                case DraftFeature.BloodAltar: return "방 이벤트 피의 제단 (체력 → 유물)";
                case DraftFeature.ChallengeTablet: return "방 이벤트 도전 석판 (센 적 → 골드)";
                case DraftFeature.EchoBellPuzzle: return "퍼즐 방 메아리 종 (가락 따라 치기)";
                case DraftFeature.BountyTarget: return "전투 현상금 표적 (왕관 적 → 골드)";
                case DraftFeature.WishingWell: return "방 이벤트 소원 우물 (골드 → 운)";
                case DraftFeature.ElementReactions: return "속성 반응 (증기·진흙·불씨)";
                case DraftFeature.StageBlessing: return "시작 방 출발의 축복 (A·B 선택)";
                default: return feature.ToString();
            }
        }
    }
}
