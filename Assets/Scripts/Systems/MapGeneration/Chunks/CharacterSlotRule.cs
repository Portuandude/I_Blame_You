using System;
using System.Text;

namespace IBlameYou.Systems
{
    // 캐릭터 저장 슬롯 1~3, 캐릭터마다 세이브 슬롯 1~99 (2026-12-03 사람 결정).
    //   캐릭터마다 따로: 도시 진행(영혼석·수정 탑·배운 마법·도시 첫 방문)과 그 캐릭터의 세이브 슬롯 99개.
    //   세이브 슬롯마다 따로: 런 저장(쉼터)·숨은 능력치 (SaveSlotRule).
    //   공용: 설정·최고 기록·유물 도감·본 엔딩.
    // 캐릭터 1은 예전 키 그대로라 지금까지의 저장이 캐릭터 1에 보인다. 캐릭터 2·3은 키 앞에 "CharN."를 붙인다.
    //
    // 캐릭터 코드: 온라인 2인은 두 사람의 캐릭터 코드가 같아야 진행할 수 있다 (같은 두 사람이 같이 키운 캐릭터).
    // 코드는 혼자 할 때는 생기지 않고, 처음 같이 접속할 때 정해진다: 코드 없는 쪽이 상대 코드로 맞추고, 둘 다 없으면 호스트가 새로 만든다 (Match).
    public static class CharacterSlotRule
    {
        public const int Min = 1;
        public const int Max = 3;
        public const int CodeLength = 6;

        // 헷갈리는 글자(0/O, 1/I/L)는 뺀다: 친구에게 불러 줄 때 틀리지 않게
        public const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static int Clamp(int character) => Math.Max(Min, Math.Min(Max, character));

        // 한 칸 옮기기, 끝에서 감아 돈다 (3 → 1, 1 → 3)
        public static int Step(int character, int delta)
        {
            int count = Max - Min + 1;
            int i = ((Clamp(character) - Min + delta) % count + count) % count;
            return Min + i;
        }

        // 캐릭터에 딸린 키 (도시 진행·코드·마지막 세이브 슬롯)
        public static string CharacterKey(string baseKey, int character)
        {
            character = Clamp(character);
            return character == Min ? baseKey : $"Char{character}.{baseKey}";
        }

        // 캐릭터 + 세이브 슬롯에 딸린 키 (런 저장·숨은 능력치). 캐릭터 1은 예전 슬롯 키 그대로 ("Run.Save", "Slot07.Run.Save").
        public static string SaveKey(string baseKey, int character, int slot) => CharacterKey(SaveSlotRule.Key(baseKey, slot), character);

        public static string Label(int character) => $"캐릭터 {Clamp(character)}";

        // 새 코드 (random은 0 이상 아무 수나 돌려주면 된다: 부르는 쪽이 System.Random·UnityEngine.Random을 넘긴다)
        public static string NewCode(Func<int, int> random)
        {
            var sb = new StringBuilder(CodeLength);
            for (int i = 0; i < CodeLength; i++)
            {
                int pick = random(CodeAlphabet.Length);
                sb.Append(CodeAlphabet[((pick % CodeAlphabet.Length) + CodeAlphabet.Length) % CodeAlphabet.Length]);
            }
            return sb.ToString();
        }

        // 사람이 친 코드·저장된 코드를 비교할 수 있게: 대문자로, 쓸 수 없는 글자(빈칸·-)는 버린다. O→0이 아니라 그냥 버린다.
        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            var sb = new StringBuilder(CodeLength);
            foreach (char c in code.ToUpperInvariant())
                if (CodeAlphabet.IndexOf(c) >= 0) sb.Append(c);
            return sb.ToString();
        }

        public static bool IsValid(string code)
        {
            string n = Normalize(code);
            return n.Length == CodeLength && n == (code ?? "").ToUpperInvariant().Replace("-", "").Replace(" ", "");
        }

        // 화면용 "ABC-DEF". 코드가 없으면 "없음".
        public static string Format(string code)
        {
            string n = Normalize(code);
            if (n.Length != CodeLength) return "없음";
            return n.Substring(0, 3) + "-" + n.Substring(3);
        }

        public enum MatchResult
        {
            Same,          // 이미 같다
            HostAdopts,    // 호스트 캐릭터가 처음 → 친구 코드로 맞춘다
            ClientAdopts,  // 친구 캐릭터가 처음 → 호스트 코드로 맞춘다
            BothNew,       // 둘 다 처음 → 호스트가 새 코드를 만들고 친구가 따른다
            Mismatch,      // 둘 다 코드가 있는데 다르다 → 접속 거절
        }

        // 호스트가 친구 인사(Hello)를 받을 때. 없는 코드는 빈 문자열(또는 형식이 틀린 코드)로 본다.
        public static MatchResult Match(string hostCode, string clientCode)
        {
            bool host = IsValid(hostCode);
            bool client = IsValid(clientCode);
            if (host && client) return Normalize(hostCode) == Normalize(clientCode) ? MatchResult.Same : MatchResult.Mismatch;
            if (host) return MatchResult.ClientAdopts;
            if (client) return MatchResult.HostAdopts;
            return MatchResult.BothNew;
        }

        // 거절할 때 두 사람에게 보이는 이유
        public static string MismatchReason(string hostCode, string clientCode) =>
            $"캐릭터 코드가 달라요 (호스트 {Format(hostCode)}, 나 {Format(clientCode)}). " +
            "같이 키운 캐릭터를 골라 주세요. 처음 같이 하면 한 사람이 코드 없는 캐릭터를 골라 접속하면 코드가 맞춰져요.";
    }
}
