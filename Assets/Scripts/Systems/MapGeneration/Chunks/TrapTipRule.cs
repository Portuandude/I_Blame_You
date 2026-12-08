namespace IBlameYou.Systems
{
    // 함정 다루기 첫 안내 (2026-12-08 자동 개발 가안): B의 속성 마법으로 함정을 다루는 가안(분출구 끄기·종유석 떨어뜨리기·발사대 막기)은
    // 해 보기 전에는 알 길이 없으므로, 그 함정이 처음 움직이는 것을 볼 때(실행 한 번에 함정 종류마다 한 번) 화면 알림으로 알려 준다.
    // 그 가안이 꺼져 있으면 알리지 않는다. 글은 가안.
    public enum TrapTip { FlameJet, Stalactite, ArrowTrap }

    public static class TrapTipRule
    {
        private static readonly bool[] shown = new bool[3];

        public static string Text(TrapTip tip)
        {
            switch (tip)
            {
                case TrapTip.FlameJet: return "팁: 벨의 물 마법이 분출구를 지나가면 불이 잠깐 꺼져요";
                case TrapTip.Stalactite: return "팁: 매달린 종유석·통나무는 마법으로 맞혀 떨어뜨릴 수 있어요 (적에게 2배)";
                case TrapTip.ArrowTrap: return "팁: 벨의 땅 마법으로 화살 발사대 구멍을 잠깐 막을 수 있어요";
                default: return null;
            }
        }

        private static bool DraftOn(TrapTip tip)
        {
            switch (tip)
            {
                case TrapTip.FlameJet: return DraftFeatures.On(DraftFeature.FlameDouse);
                case TrapTip.Stalactite: return DraftFeatures.On(DraftFeature.ShootDownStalactite);
                case TrapTip.ArrowTrap: return DraftFeatures.On(DraftFeature.PlugArrowTrap);
                default: return false;
            }
        }

        // 지금 보여 줄 글 (보여 준 것으로 표시), 없으면 null.
        public static string Take(TrapTip tip)
        {
            int i = (int)tip;
            if (i < 0 || i >= shown.Length || shown[i] || !DraftOn(tip)) return null;
            shown[i] = true;
            return Text(tip);
        }

        public static void Reset()
        {
            for (int i = 0; i < shown.Length; i++) shown[i] = false;
        }
    }
}
