namespace IBlameYou.Systems
{
    // 함정 다루기 첫 안내를 화면 알림으로 (TrapTipRule). 기능 테스트 모드에서도 보인다 (시험할 때 알면 좋다).
    public static class TrapTips
    {
        public static void Show(TrapTip tip)
        {
            string text = TrapTipRule.Take(tip);
            if (text != null) StageEvents.PostNotice(text);
        }
    }
}
