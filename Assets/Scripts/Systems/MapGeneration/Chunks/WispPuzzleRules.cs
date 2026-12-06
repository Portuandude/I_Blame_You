using System;

namespace IBlameYou.Systems
{
    public enum WispPath { Bob, Sway, Circle }
    public enum WispReaction { Ignore, Light, ResetAll }

    // 퍼즐 방 "떠도는 정령" 규칙 (2026-12-07 가안, 순수 C#, EditMode 테스트 대상. Docs/PuzzleRoomDesign.md 2절 6번).
    // 정령 셋이 높이가 다른 세 자리(등불 순서 방과 같은 발판)에서 서로 다른 길(세로로 오르내림 · 가로로 흔들림 · 원)을 따라 떠다닌다.
    // 정령은 색이 없다. 벽화에는 세 길 모양이 속성 색으로 그려져 있다 → 정령이 그리는 길 모양을 벽화와 맞춰 속성을 알아내는 추리.
    // B의 마법은 가로로만 날아가므로, A가 그 정령 높이로 데려가고 B가 정령이 그 높이를 지나는 때를 맞춰 쏜다 (특히 세로 정령).
    // 맞는 속성이면 그 정령이 켜지고(순서 없음), 틀린 속성 마법이면 켜진 정령이 모두 꺼진다. 평타는 무시. 셋 다 켜면 유물 상자.
    public static class WispPuzzleRules
    {
        public const int Count = 3;
        public const float BaseHeight = 1.0f;    // 정령 길 가운데 = 선 칸 바닥 + 이만큼 (등불 머리 판정 0.1~1.8의 가운데쯤)
        public const float BobAmplitude = 1.1f;  // 세로: 가운데 ±1.1 (선 칸 바닥 -0.1 ~ 2.1)
        public const float SwayAmplitude = 2f;   // 가로: 가운데 ±2칸
        public const float CircleRadiusX = 1.3f;
        public const float CircleRadiusY = 1f;
        public const float HitSize = 0.8f;       // 정령 판정 (정사각형 한 변)
        public const float Period = 3.2f;        // 한 바퀴 (스테이지 1·2)
        public const int FastStage = 3;          // 이 스테이지부터 조금 빨라진다 (뒤 스테이지 퍼즐은 조금 더 어렵게, 가안)
        public const float FastPeriod = 2.6f;

        public static float PeriodFor(int stage) => stage >= FastStage ? FastPeriod : Period;

        // 길 위 자리 (가운데 기준). phase: 0~1 (한 바퀴)
        public static (float dx, float dy) Offset(WispPath path, float phase)
        {
            double a = phase * 2.0 * Math.PI;
            switch (path)
            {
                case WispPath.Bob: return (0f, (float)(BobAmplitude * Math.Sin(a)));
                case WispPath.Sway: return ((float)(SwayAmplitude * Math.Sin(a)), 0f);
                default: return ((float)(CircleRadiusX * Math.Cos(a)), (float)(CircleRadiusY * Math.Sin(a)));
            }
        }

        // 정령 하나가 마법·평타를 맞았을 때. element: Element 순서 정수, magic: 마법인지, wanted: 그 정령의 속성, lit: 이미 켜졌는지.
        // 무 속성(벨 기본 마법 등)은 튕기기만 한다 — 정령 속성은 불·물·바람 셋뿐이라 무로는 틀릴 수도 맞을 수도 없다.
        public const int Neutral = 4;

        public static WispReaction React(int element, bool magic, int wanted, bool lit)
        {
            if (!magic || lit || element == Neutral) return WispReaction.Ignore;
            return element == wanted ? WispReaction.Light : WispReaction.ResetAll;
        }

        // 벽화에 그릴 길 점 i번째 (count개로 한 바퀴를 고르게 나눈 자리)
        public static (float dx, float dy) PathDot(WispPath path, int i, int count) => Offset(path, i / (float)Math.Max(1, count));
    }
}
