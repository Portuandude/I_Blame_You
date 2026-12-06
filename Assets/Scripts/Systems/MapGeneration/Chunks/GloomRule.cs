using System;

namespace IBlameYou.Systems
{
    // 인과율이 오르면 어두워지는 연출 (2026-11-24 사람 결정 K3 "대사 + 배경 + 음악", B0 6). 숫자·힌트는 보이지 않는다.
    // 어둠 정도 gloom = HiddenStatsRule.Gloom(인과율) 0~1. 세기는 가안 (플레이테스트 뒤 조정): 너무 세면 판이 답답해지므로 약하게 시작한다.
    // - 배경: 밝기 최대 -30%, 채도 최대 -45% (하늘·먼 층·가까운 층 색조에 곱한다)
    // - 음악: 빠르기(음 높이) 최대 -6% — 같은 곡이 조금 낮고 느리게 들린다
    // - 대사: 도시 탑지기·선생님, 쉼터 상인 한마디가 "보통" 구간부터 가끔, "높음"부터 늘 어두운 줄로
    public static class GloomRule
    {
        public const float MaxDarken = 0.3f;
        public const float MaxDesaturate = 0.45f;
        public const float MaxPitchDrop = 0.06f;

        private static float Clamp01(float v) => Math.Min(1f, Math.Max(0f, float.IsNaN(v) ? 0f : v));

        public static float Brightness(float gloom) => 1f - MaxDarken * Clamp01(gloom);
        public static float Desaturate(float gloom) => MaxDesaturate * Clamp01(gloom);
        public static float MusicPitch(float gloom) => 1f - MaxPitchDrop * Clamp01(gloom);

        // 어두운 한마디를 쓸지: 낮음 = 안 씀, 보통 = 방문 수(seed)가 짝수일 때만, 높음·임계치 = 늘
        public static bool UseGloomyLine(int causality, int seed)
        {
            switch (HiddenStatsRule.Band(causality))
            {
                case CausalityBand.Low: return false;
                case CausalityBand.Normal: return (seed & 1) == 0;
                default: return true;
            }
        }

        // 판을 마치고 도시에 오면 탑지기 (CityTalkRule.AfterRun 대신)
        public static readonly string[] KeeperLines =
        {
            "또 왔구나… 수정 핵이 빚는 몸이 조금씩 흐려지는 것 같구나.",
            "너희가 쓰러질 때마다 탑의 빛이 조금씩 식는단다.",
            "몇 번째인지 세는 건 그만두었단다. 세어 봐야 무엇 하겠니.",
            "악신이 오늘은 웃지 않더구나. 지켜보고 있다는 뜻이지.",
        };

        // 시작 화면에서 오면 선생님 (CityTalkRule.FromStart 대신)
        public static readonly string[] TeacherLines =
        {
            "…요즘 둘 다 말수가 줄었구나.",
            "성문 밖 하늘이 예전보다 어둡지 않니?",
            "주문은 잊지 않았겠지. 몸이 먼저 기억하길 바란다.",
        };

        // 쉼터 상인 (RestRule 대신)
        public static readonly string[] MerchantLines =
        {
            "모닥불 앞 떠돌이 상인: \"…또 그 얼굴이군. 눈 밑이 거뭇해.\"",
            "모닥불 앞 떠돌이 상인: \"요즘 모닥불이 잘 안 붙어. 너희 탓은 아니겠지.\"",
            "모닥불 앞 떠돌이 상인: \"살아서 오긴 왔는데, 어딘가 덜 돌아온 것 같군.\"",
        };

        public static string Pick(string[] lines, int seed)
        {
            int i = seed % lines.Length;
            if (i < 0) i += lines.Length;
            return lines[i];
        }
    }
}
