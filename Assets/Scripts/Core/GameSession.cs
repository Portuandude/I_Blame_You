namespace IBlameYou.Core
{
    // 시작 화면에서 고른 설정을 런 동안 들고 있는다.
    public static class GameSession
    {
        // 개발자 모드: 한 사람이 A/B를 동시에 조작하고, 마법진 그리기를 키보드 상단 숫자키 즉시 발동으로 대체한다 (기획서 2.9).
        public static bool DevMode { get; set; } = true;

        // 한 컴퓨터로 하면 A와 B가 한 키보드를 같이 쓴다. 온라인(친구가 자기 컴퓨터로 B)이면 키보드가 둘이다 (Net/NetSession).
        // (예전 영창 타이핑 때는 이 값이 true인 동안 A 키보드를 막았다. 2026-11-16부터 B는 마법진을 마우스로 그려서 막지 않는다.)
        public static bool SharedKeyboard => !Net.NetSession.RemoteP2Active;

        public static bool Started { get; set; }

        // 기능 테스트 모드: 적 없는 시험용 맵(FeatureTestStage)에서 몬스터·유물·협동 기능을 키로 불러 시험한다.
        // 기록(최고 기록·최근 판·유물 도감)은 남기지 않는다 (SaveData.Record*). 시작 화면 버튼이 정한다.
        public static bool FeatureTest { get; set; }

        // 지금 판의 스테이지 번호 (1 = 슬라임·고블린, 2 = 숲, StageRoster). PlaytestBootstrap.BuildWorld가 정한다.
        public static int Stage { get; set; } = 1;

        // 개발자 모드 시작 화면에서 고른 시작 스테이지 (숲 스테이지 2를 바로 시험). 일반 모드는 늘 1. 저장하지 않는다.
        public static int DevStartStage { get; set; } = 1;

        // 캐릭터 저장 슬롯 1~3 (CharacterSlotRule). 도시 진행(영혼석·탑·마법)이 캐릭터마다 따로다. 고른 값은 SaveData가 공용 키에 남긴다.
        public static int Character { get; set; } = 1;

        // 그 캐릭터의 세이브 슬롯 1~99 (SaveSlotRule). 런 저장(쉼터)·숨은 능력치가 슬롯마다 따로다. 고른 값은 캐릭터 키에 남는다.
        public static int SaveSlot { get; set; } = 1;
    }
}
