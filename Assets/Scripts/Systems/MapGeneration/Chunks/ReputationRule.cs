using System;

namespace IBlameYou.Systems
{
    // NPC가 보는 평판 구간 (선악도 합 HiddenStatsRule.NpcView). 숫자·이름은 화면에 나오지 않는다.
    public enum Reputation
    {
        Hostile,  // 등을 돌림
        Wary,     // 경계
        Neutral,  // 보통 (처음)
        Favored   // 호의
    }

    // 선악도가 바꾸는 NPC 반응 (2026-11-24 사람 결정 B0 4번: "대사, 허가(들여보내 줌/거절), 요청, 가격").
    // 지금 있는 NPC(마을 식당 주인·상인, 쉼터 떠돌이 상인)에만 붙인다 — NPC 15명의 서사·부탁은 사람이 NPCNarrative.md를 채운 뒤.
    // NPC는 아루·벨 선악도의 합을 본다 (OpenDecisions N3). 처음은 30 + 30 = 60 = 보통.
    // 구간·배율은 가안 (플레이테스트 뒤 조정): 선악도 방 이벤트 한 번에 한 사람 ±2~3이라 둘이 같은 쪽을 네 번쯤 고르면 구간이 바뀐다.
    // - 가격: 호의 -10% · 보통 그대로 · 경계 +15% · 등을 돌림 +30% (마을 식당·상점, 쉼터 상인. 파는 값은 그대로)
    // - 허가: 등을 돌리면 마을 식당 주인이 음식을 팔지 않는다 (상점은 비싸게라도 판다)
    // - 대사: 인사·평소 한마디가 구간마다 다르다
    public static class ReputationRule
    {
        public const int FavoredFrom = 80;  // 합이 이 값 이상이면 호의
        public const int WaryAtMost = 40;   // 합이 이 값 이하면 경계
        public const int HostileAtMost = 0; // 합이 이 값 이하면 등을 돌림 (둘 다 악 쪽이거나 한쪽이 크게 악)

        public const float FavoredRate = 0.9f;
        public const float WaryRate = 1.15f;
        public const float HostileRate = 1.3f;

        public static Reputation From(int npcView)
        {
            if (npcView <= HostileAtMost) return Reputation.Hostile;
            if (npcView <= WaryAtMost) return Reputation.Wary;
            return npcView >= FavoredFrom ? Reputation.Favored : Reputation.Neutral;
        }

        public static Reputation From(int alignmentA, int alignmentB) => From(HiddenStatsRule.NpcView(alignmentA, alignmentB));

        // 사는 값 배율 (VillagePrice.Apply에 넣는다)
        public static float PriceRate(Reputation reputation)
        {
            switch (reputation)
            {
                case Reputation.Favored: return FavoredRate;
                case Reputation.Wary: return WaryRate;
                case Reputation.Hostile: return HostileRate;
                default: return 1f;
            }
        }

        // 마을 식당 주인이 음식을 파는지 (허가)
        public static bool RestaurantServes(Reputation reputation) => reputation != Reputation.Hostile;

        // 식당이 거절할 때 창에 나오는 줄
        public const string RestaurantRefusal = "식당 주인이 등을 돌렸다: \"오늘은 팔 음식이 없어요.\"";

        // 판에서 처음 다가왔을 때 인사 (chef = 식당 주인, 아니면 마을 상인)
        public static string Greeting(Reputation reputation, bool chef)
        {
            switch (reputation)
            {
                case Reputation.Favored: return chef ? "어머, 반가운 얼굴! 어서 와요!" : "오, 귀한 손님 오셨네요!";
                case Reputation.Wary: return chef ? "…어서 와요. 소란은 피우지 마요." : "…손님, 지갑은 있겠죠?";
                case Reputation.Hostile: return chef ? "…또 당신들이에요?" : "흥. 돈만 내면 팔긴 하죠.";
                default: return chef ? "어서 와요!" : "어서 오세요, 손님!";
            }
        }

        // 평소 한마디 (보통 구간은 null = 원래 대사를 쓴다)
        public static string[] Lines(Reputation reputation, bool chef)
        {
            switch (reputation)
            {
                case Reputation.Favored: return chef ? ChefFavored : MerchantFavored;
                case Reputation.Wary: return chef ? ChefWary : MerchantWary;
                case Reputation.Hostile: return chef ? ChefHostile : MerchantHostile;
                default: return null;
            }
        }

        private static readonly string[] ChefFavored =
        {
            "착한 손님한텐 곱빼기!", "소문 들었어요, 좋은 일 했다면서요?", "오늘은 조금 깎아 줄게요~", "든든하게 먹고 가요~"
        };
        private static readonly string[] ChefWary =
        {
            "그릇은 깨지 마요.", "값은 먼저 받을게요.", "…요즘 안 좋은 소문이 돌던데.", "먹을 거면 빨리 먹어요."
        };
        private static readonly string[] ChefHostile =
        {
            "우리 가게엔 당신들 자리 없어요.", "문 닫을 시간이에요. 아직 낮이지만.", "그 손으로 무슨 짓을 했는지 다 알아요."
        };
        private static readonly string[] MerchantFavored =
        {
            "좋은 분께 좋은 물건을!", "단골은 특별가예요~", "튼튼한 로브 하나 어때요?", "또 와 주셔서 고마워요!"
        };
        private static readonly string[] MerchantWary =
        {
            "만지지 말고 눈으로만.", "값은 조금 올랐어요. 요즘 사정이…", "훔쳐 갈 생각은 마세요.", "구경은… 공짜긴 하죠."
        };
        private static readonly string[] MerchantHostile =
        {
            "당신들한텐 웃돈 받아요.", "물건 사고 얼른 가요.", "경비를 부르기 전에 고르세요."
        };

        // 쉼터 떠돌이 상인 한마디 (보통 구간이면 null = RestRule 원래 한마디)
        public static string RestMerchantLine(Reputation reputation, int seed)
        {
            string[] lines;
            switch (reputation)
            {
                case Reputation.Favored: lines = RestFavored; break;
                case Reputation.Wary: lines = RestWary; break;
                case Reputation.Hostile: lines = RestHostile; break;
                default: return null;
            }
            return GloomRule.Pick(lines, seed);
        }

        // 도시 탑지기(keeper)·담임 선생님 한마디 (보통 구간이면 null = 원래 한마디). CityTalkRule이 부른다.
        public static string CityLine(Reputation reputation, bool keeper, int seed)
        {
            string[] lines;
            switch (reputation)
            {
                case Reputation.Favored: lines = keeper ? KeeperFavored : TeacherFavored; break;
                case Reputation.Wary: lines = keeper ? KeeperWary : TeacherWary; break;
                case Reputation.Hostile: lines = keeper ? KeeperHostile : TeacherHostile; break;
                default: return null;
            }
            return GloomRule.Pick(lines, seed & 0x7fffffff);
        }

        private static readonly string[] KeeperFavored =
        {
            "밖에서 좋은 일을 했다지? 수정 핵도 오늘은 따뜻하구나.",
            "너희 이야기가 성문 밖에서부터 들려오더구나. 좋은 쪽으로.",
        };
        private static readonly string[] KeeperWary =
        {
            "…밖에서 들려오는 이야기가 썩 좋지는 않구나.",
            "힘이 생기면 쓰고 싶어지는 법이지. 어디에 쓰는지가 문제란다.",
        };
        private static readonly string[] KeeperHostile =
        {
            "마을 사람들이 너희 이름만 들어도 문을 닫는다더구나.",
            "악신이 바라는 게 바로 이런 모습일지도 모르겠구나.",
        };
        private static readonly string[] TeacherFavored =
        {
            "칭찬받을 일을 했다고? 둘이 같이 했다니 더 기특하구나.",
            "다른 반 아이들이 너희 이야기를 하더라. 좋은 이야기로.",
        };
        private static readonly string[] TeacherWary =
        {
            "요즘 둘에 대한 소문이 들리는데… 사실이 아니길 바란다.",
            "마법은 남을 돕는 데 쓰라고 가르쳤을 텐데.",
        };
        private static readonly string[] TeacherHostile =
        {
            "교무실에 항의 편지가 쌓였다. 전부 너희 이야기더구나.",
            "…둘 다 내 눈을 똑바로 보거라. 무슨 짓을 하고 다니는 거니.",
        };

        private static readonly string[] RestFavored =
        {
            "모닥불 앞 떠돌이 상인: \"좋은 소문이 먼저 와 있더군. 오늘은 싸게 주지.\"",
            "모닥불 앞 떠돌이 상인: \"너희 같은 손님이면 장사할 맛이 나.\"",
        };
        private static readonly string[] RestWary =
        {
            "모닥불 앞 떠돌이 상인: \"…값은 먼저 받겠어. 요즘 길이 험해서.\"",
            "모닥불 앞 떠돌이 상인: \"이상한 소문을 들었는데. 뭐, 돈만 있으면 상관없지.\"",
        };
        private static readonly string[] RestHostile =
        {
            "모닥불 앞 떠돌이 상인: \"너희한텐 웃돈이야. 싫으면 말고.\"",
            "모닥불 앞 떠돌이 상인: \"불 쬐는 건 공짜지만, 내 짐엔 손대지 마.\"",
        };
    }
}
