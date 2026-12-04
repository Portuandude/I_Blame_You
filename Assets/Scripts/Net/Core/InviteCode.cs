using System.Text;

namespace IBlameYou.Net
{
    // 중계 서버 초대 코드 (Unity Relay 참가 코드, 보통 6자리 영문 대문자·숫자). 순수 C#.
    // 친구가 메신저에서 복사해 붙여 넣으면 공백·줄바꿈·하이픈·소문자가 섞이므로 정리하고, 모양이 맞는지만 본다.
    public static class InviteCode
    {
        public const int MinLength = 6;
        public const int MaxLength = 12;

        // 공백·하이픈·밑줄을 빼고 대문자로. 다른 글자(한글·기호)는 그대로 두어 IsValid가 거른다.
        public static string Normalize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                if (char.IsWhiteSpace(c) || c == '-' || c == '_') continue;
                sb.Append(c >= 'a' && c <= 'z' ? (char)(c - 'a' + 'A') : c);
            }
            return sb.ToString();
        }

        // 정리한 코드가 영문 대문자·숫자만, MinLength~MaxLength 글자인지.
        public static bool IsValid(string normalized)
        {
            if (string.IsNullOrEmpty(normalized) || normalized.Length < MinLength || normalized.Length > MaxLength) return false;
            foreach (char c in normalized)
                if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
            return true;
        }
    }
}
