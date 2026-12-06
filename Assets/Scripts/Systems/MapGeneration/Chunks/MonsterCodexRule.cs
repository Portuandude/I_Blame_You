using System.Collections.Generic;

namespace IBlameYou.Systems
{
    // 몬스터 도감 (2026-12-06 자동 개발, 가안 — 유물 도감·장비 도감과 같은 줄기).
    // 한 번이라도 쓰러뜨린 적은 이름·등급·사는 곳·한 줄 설명·쓰러뜨린 수가 보이고, 아직이면 ??? (설명도 숨김 — 직접 만나 보는 재미).
    // 세는 곳은 Core/MonsterCodexLog (적 처치 이벤트, 컴퓨터 하나에 하나·모드별, 기능 테스트 모드는 세지 않음).
    // 보는 곳은 도시 업적 창 넷째 쪽 "몬스터 도감". 설명 글은 모두 가안 (사람 확인 전).
    public enum MonsterRank { Normal, Elite, MidBoss, Boss, Event }

    public struct MonsterCodexEntry
    {
        public StageEnemy Kind;
        public string Name;
        public MonsterRank Rank;
        public int Stage;          // 처음 나오는 스테이지 (1 초원 · 2 숲)
        public string Description;

        public MonsterCodexEntry(StageEnemy kind, string name, MonsterRank rank, int stage, string description)
        {
            Kind = kind;
            Name = name;
            Rank = rank;
            Stage = stage;
            Description = description;
        }
    }

    public static class MonsterCodexRule
    {
        public const string UnseenLine = "???";

        // 도감 순서 = 스테이지 → 쫄몹 → 정예 → 이벤트 → 중간보스 → 보스
        private static readonly MonsterCodexEntry[] entries =
        {
            new MonsterCodexEntry(StageEnemy.Slime, "슬라임", MonsterRank.Normal, 1, "웅크렸다가 통 튀어 덤빈다. 눈은 없지만 어디 있는지는 귀신같이 안다."),
            new MonsterCodexEntry(StageEnemy.Goblin, "고블린", MonsterRank.Normal, 1, "녹슨 단검 하나로 세상을 다 가진 줄 안다. 짧게 찌르고 도망치지 않는다."),
            new MonsterCodexEntry(StageEnemy.GoblinSoldier, "고블린 병사", MonsterRank.Normal, 1, "고블린 중 그나마 훈련받은 쪽. 그래도 줄은 잘 못 선다."),
            new MonsterCodexEntry(StageEnemy.GoblinArcher, "고블린 궁수", MonsterRank.Normal, 1, "거리를 두고 쏜다. 시위를 당기는 소리가 들리면 피할 때다."),
            new MonsterCodexEntry(StageEnemy.MotherSlime, "어미 슬라임", MonsterRank.Elite, 1, "쓰러뜨리면 새끼 셋이 튀어나온다. 엄마는 강하다."),
            new MonsterCodexEntry(StageEnemy.GoblinWarrior, "고블린 대전사", MonsterRank.Elite, 1, "화가 나면 붉은 김을 뿜으며 빨라진다. 헉헉대면 지금이 기회."),
            new MonsterCodexEntry(StageEnemy.TreasureGoblin, "보물 고블린", MonsterRank.Event, 1, "금화 자루를 메고 도망만 다닌다. 10초 안에 못 잡으면 연기처럼 사라진다."),
            new MonsterCodexEntry(StageEnemy.SlimeKnightFire, "불의 슬라임 기사", MonsterRank.MidBoss, 1, "쌍둥이 중 형. 투구를 쓰고 앞만 보고 돌진한다."),
            new MonsterCodexEntry(StageEnemy.SlimeKnightWater, "물의 슬라임 기사", MonsterRank.MidBoss, 1, "쌍둥이 중 동생. 물 방패 뒤에 숨는다. 바람과 땅이면 방패가 깨진다."),
            new MonsterCodexEntry(StageEnemy.PrismJelly, "프리즘 젤리", MonsterRank.MidBoss, 1, "몸 색이 바뀔 때마다 속성도 바뀌는 수정 젤리. 빛줄기를 조심하자."),
            new MonsterCodexEntry(StageEnemy.SlimeKing, "슬라임 킹", MonsterRank.Boss, 1, "초원의 왕. 체력이 반쯤 줄면 둘로 갈라져 더 사나워진다."),
            new MonsterCodexEntry(StageEnemy.Kobold, "코볼트", MonsterRank.Normal, 2, "고블린보다 한 수 위라고 우기는 숲의 돌격대. 실제로 조금 더 세다."),
            new MonsterCodexEntry(StageEnemy.BombGoblin, "폭탄 고블린", MonsterRank.Normal, 2, "가까이 오면 도화선에 불을 붙인다. 물을 끼얹으면 꺼지고, 불을 붙이면 그 자리에서 펑."),
            new MonsterCodexEntry(StageEnemy.BurrowKobold, "땅굴 코볼트", MonsterRank.Normal, 2, "땅속으로 숨어 발밑에서 튀어나온다. 흙더미에 물을 부으면 콜록거리며 기어 나온다."),
            new MonsterCodexEntry(StageEnemy.ForestBat, "덤불 박쥐", MonsterRank.Normal, 2, "머리 위에서 빙빙 돌다가 끽 소리를 내고 내리꽂는다. 높이 뛰어야 마법이 닿는다."),
            new MonsterCodexEntry(StageEnemy.KoboldNetter, "그물 코볼트", MonsterRank.Normal, 2, "그물을 던져 발을 묶는다. 묶이면 이동 키를 마구 눌러 빠져나오자."),
            new MonsterCodexEntry(StageEnemy.KoboldShaman, "코볼트 주술사", MonsterRank.Elite, 2, "뒤에서 북을 치며 부하를 부르고 상처를 낫게 한다. 다가가면 펑 하고 사라진다. 불이 닿으면 북이 멎는다."),
            new MonsterCodexEntry(StageEnemy.Warg, "와르그", MonsterRank.Elite, 2, "코볼트 족장이 길들인 늑대. 짝을 잃으면 더 빨라진다."),
            new MonsterCodexEntry(StageEnemy.KoboldChief, "코볼트 족장", MonsterRank.Boss, 2, "숲의 우두머리. 와르그 둘을 거느리고 돌격 사이사이 그물을 던진다."),
        };

        public static IReadOnlyList<MonsterCodexEntry> All => entries;

        public static int Total => entries.Length;

        public static bool TryGet(StageEnemy kind, out MonsterCodexEntry entry)
        {
            foreach (var e in entries)
            {
                if (e.Kind != kind) continue;
                entry = e;
                return true;
            }
            entry = default(MonsterCodexEntry);
            return false;
        }

        // 적 오브젝트 이름(스포너가 붙인 이름) → 도감 종류. 모르는 이름이면 false.
        // "Slime_Fire"처럼 속성 붙은 슬라임, 프리팹 복제 "(Clone)", 에디터 번호 " (1)"도 받는다.
        public static bool TryKindFromObjectName(string objectName, out StageEnemy kind)
        {
            kind = StageEnemy.Slime;
            if (string.IsNullOrEmpty(objectName)) return false;
            string name = objectName;
            int clone = name.IndexOf("(Clone)", System.StringComparison.Ordinal);
            if (clone >= 0) name = name.Substring(0, clone);
            int space = name.IndexOf(' ');
            if (space >= 0) name = name.Substring(0, space);
            name = name.Trim();
            if (name.StartsWith("Slime_", System.StringComparison.Ordinal)) name = "Slime";
            switch (name)
            {
                case "Slime": kind = StageEnemy.Slime; return true;
                case "Goblin": kind = StageEnemy.Goblin; return true;
                case "GoblinSoldier": kind = StageEnemy.GoblinSoldier; return true;
                case "GoblinArcher": kind = StageEnemy.GoblinArcher; return true;
                case "MotherSlime": kind = StageEnemy.MotherSlime; return true;
                case "GoblinWarrior": kind = StageEnemy.GoblinWarrior; return true;
                case "TreasureGoblin": kind = StageEnemy.TreasureGoblin; return true;
                case "SlimeKnightFire": kind = StageEnemy.SlimeKnightFire; return true;
                case "SlimeKnightWater": kind = StageEnemy.SlimeKnightWater; return true;
                case "PrismJelly": kind = StageEnemy.PrismJelly; return true;
                case "SlimeKing": kind = StageEnemy.SlimeKing; return true;
                case "Kobold": kind = StageEnemy.Kobold; return true;
                case "KoboldNetter": kind = StageEnemy.KoboldNetter; return true;
                case "Warg": kind = StageEnemy.Warg; return true;
                case "KoboldChief": kind = StageEnemy.KoboldChief; return true;
                case "BombGoblin": kind = StageEnemy.BombGoblin; return true;
                case "KoboldShaman": kind = StageEnemy.KoboldShaman; return true;
                case "BurrowKobold": kind = StageEnemy.BurrowKobold; return true;
                case "ForestBat": kind = StageEnemy.ForestBat; return true;
                default: return false;
            }
        }

        public static string RankName(MonsterRank rank)
        {
            switch (rank)
            {
                case MonsterRank.Elite: return "정예";
                case MonsterRank.MidBoss: return "중간보스";
                case MonsterRank.Boss: return "보스";
                case MonsterRank.Event: return "방 이벤트";
                default: return "일반";
            }
        }

        public static string StageName(int stage) => stage <= 1 ? "초원" : "숲";

        // 도감에 오른 종류 수 (한 번이라도 쓰러뜨림). kills: 종류 → 쓰러뜨린 수
        public static int FoundCount(System.Func<StageEnemy, int> kills)
        {
            int count = 0;
            if (kills == null) return 0;
            foreach (var e in entries) if (kills(e.Kind) > 0) count++;
            return count;
        }

        // 머리줄: "초원 7/11" (그 스테이지에서 처음 나오는 종류 중 오른 수)
        public static string StageHeader(int stage, System.Func<StageEnemy, int> kills)
        {
            int total = 0, found = 0;
            foreach (var e in entries)
            {
                if (e.Stage != stage) continue;
                total++;
                if (kills != null && kills(e.Kind) > 0) found++;
            }
            return $"{StageName(stage)} {found}/{total}";
        }

        public static IEnumerable<int> Stages()
        {
            int last = 0;
            foreach (var e in entries)
            {
                if (e.Stage == last) continue;
                last = e.Stage;
                yield return e.Stage;
            }
        }

        // 이름 줄: "어미 슬라임 · 정예 · 쓰러뜨림 12" / 아직이면 "???"
        public static string NameLine(MonsterCodexEntry entry, int killCount)
        {
            if (killCount <= 0) return UnseenLine;
            return $"{entry.Name} · {RankName(entry.Rank)} · 쓰러뜨림 {FormatCount(killCount)}";
        }

        // 설명 줄: 아직이면 빈 줄 (힌트 없음)
        public static string DescriptionLine(MonsterCodexEntry entry, int killCount) => killCount > 0 ? entry.Description : "";

        // 9999를 넘으면 "9999+" (줄이 넘치지 않게)
        public const int CountCap = 9999;

        public static string FormatCount(int count) => count > CountCap ? $"{CountCap}+" : count.ToString();

        // 창 위 안내 줄: 가장 많이 쓰러뜨린 적 (같으면 도감 순서가 앞인 쪽). 아직 없으면 안내 문구.
        public static string TopLine(System.Func<StageEnemy, int> kills)
        {
            MonsterCodexEntry best = default(MonsterCodexEntry);
            int bestCount = 0;
            if (kills != null)
                foreach (var e in entries)
                {
                    int n = kills(e.Kind);
                    if (n > bestCount) { best = e; bestCount = n; }
                }
            return bestCount <= 0 ? "한 번이라도 쓰러뜨린 적은 이름과 버릇이 적힌다." : $"가장 많이 쓰러뜨린 적: {best.Name} ({FormatCount(bestCount)})";
        }

        // 처음 쓰러뜨린 적 알림 (오른쪽 위, Core/AchievementToast.ShowNote)
        public static string NewEntryTitle(MonsterCodexEntry entry) => $"◆ 몬스터 도감 — {entry.Name}";

        public const string NewEntryBody = "처음 쓰러뜨렸다. 도시 업적 창 몬스터 도감에 적어 둔다.";

        // 탭 글: "몬스터 도감 5/15"
        public static string Summary(int found) => $"몬스터 도감 {found}/{Total}";
    }
}
