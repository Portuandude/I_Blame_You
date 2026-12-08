using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;

namespace IBlameYou.Core
{
    // 가안 켜기·끄기 창 (IMGUI, 2026-12-07 자동 개발). 시작 화면 "조작 키·화면 설정" 옆 "가안" 버튼으로 연다.
    // 사람 플레이 확인을 기다리는 가안을 줄마다 눌러 켜고 끈다 (바로 저장, DraftFeatureSettings). 다음에 만드는 스테이지부터 적용.
    // 조작: 마우스 클릭, 또는 ↑↓(W·S)로 줄 고르기 + Enter·Space로 바꾸기. Esc·닫기로 닫는다.
    public class DraftFeaturesWindow
    {
        private readonly DerivedStyle headStyle = new DerivedStyle();
        private readonly DerivedStyle noteStyle = new DerivedStyle();
        private readonly DerivedStyle rowStyle = new DerivedStyle();
        private static readonly Color OnColor = new Color(0.55f, 0.95f, 0.6f);
        private static readonly Color OffColor = new Color(1f, 0.55f, 0.5f);

        private int RowAllOn => DraftFeatures.All.Length;
        private int RowClose => DraftFeatures.All.Length + 1;
        private int RowCount => DraftFeatures.All.Length + 2;

        private int selection = -1; // -1 = 키보드로 아직 안 고름
        private int openedFrame = -1;

        public bool IsOpen { get; private set; }

        public static string ButtonLabel()
        {
            int off = DraftFeatures.OffCount;
            return off > 0 ? $"가안 ({off} 꺼짐)" : "가안";
        }

        public void Show()
        {
            IsOpen = true;
            selection = -1;
            openedFrame = Time.frameCount;
            GameAudio.PlaySfx("PauseOpen", 0.5f, 0.03f);
        }

        public void Close(bool playSound = false)
        {
            if (!IsOpen) return;
            if (playSound) GameAudio.PlaySfx("PauseClose", 0.6f);
            IsOpen = false;
        }

        public void Draw(GUIStyle panel, GUIStyle body, GUIStyle button)
        {
            if (!IsOpen) return;
            HandleKeys(Event.current);
            if (!IsOpen) return;

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            const float width = 480f;
            // 가안이 늘어도 화면에 들어가게 줄 높이를 줄인다 (2026-12-08: 17개, 720p에서 28 → 화면이 더 작으면 최소 18)
            const float rowGap = 3f;
            float rowHeight = Mathf.Clamp((Screen.height - 20f - 112f) / RowCount - rowGap, 18f, 30f);
            float height = 100f + RowCount * (rowHeight + rowGap) + 12f;
            var rect = new Rect((Screen.width - width) / 2f, Mathf.Max(10f, Mathf.Min((Screen.height - height) / 2f, Screen.height - height - 10f)), width, height);
            GUI.Box(rect, GUIContent.none, panel);
            GUI.Box(rect, GUIContent.none, panel);
            var head = headStyle.Get(body, s => { s.alignment = TextAnchor.MiddleCenter; s.fontSize = 22; s.fontStyle = FontStyle.Bold; });
            var note = noteStyle.Get(body, s => { s.fontSize = 13; s.alignment = TextAnchor.MiddleCenter; s.wordWrap = true; });
            var row = rowStyle.Get(button, s => { s.alignment = TextAnchor.MiddleLeft; s.fontSize = 15; });
            GUI.Label(new Rect(rect.x, rect.y + 10f, rect.width, 30f), "가안 켜기·끄기", head);
            previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.7f);
            GUI.Label(new Rect(rect.x + 16f, rect.y + 42f, rect.width - 32f, 44f),
                "플레이 확인을 기다리는 가안입니다. 끄면 그 가안 전 동작으로 돌아갑니다. 다음에 시작(또는 쉼터에서 만드는) 스테이지부터 적용.", note);
            GUI.color = previous;

            float y = rect.y + 92f;
            for (int i = 0; i < RowCount; i++)
            {
                var r = new Rect(rect.x + 16f, y, rect.width - 32f, rowHeight);
                if (i == selection) DrawSelection(r);
                if (i < DraftFeatures.All.Length)
                {
                    var feature = DraftFeatures.All[i];
                    bool on = DraftFeatures.On(feature);
                    previous = GUI.color;
                    GUI.color = on ? OnColor : OffColor;
                    if (CuteButton.Button(r, $"  {(on ? "켬" : "끔")}   {DraftFeatures.Label(feature)}", row)) { selection = i; Toggle(i); }
                    GUI.color = previous;
                }
                else if (i == RowAllOn)
                {
                    if (CuteButton.Button(r, "  모두 켜기 (처음대로)", row)) { selection = i; AllOn(); }
                }
                else if (CuteButton.Button(r, "  닫기 (Esc)", row)) Close(true);
                y += rowHeight + rowGap;
            }
        }

        private static void DrawSelection(Rect r)
        {
            var previous = GUI.color;
            GUI.color = new Color(1f, 0.86f, 0.45f, 0.9f);
            GUI.DrawTexture(new Rect(r.x - 4f, r.y - 2f, r.width + 8f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x - 4f, r.yMax, r.width + 8f, 2f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void HandleKeys(Event e)
        {
            if (e == null || e.type != EventType.KeyDown || Time.frameCount == openedFrame) return;
            switch (e.keyCode)
            {
                case KeyCode.Escape:
                    Close(true);
                    break;
                case KeyCode.UpArrow:
                case KeyCode.W:
                    selection = selection <= 0 ? RowCount - 1 : selection - 1;
                    GameAudio.PlaySfx("UiClick", 0.2f, 0.04f);
                    break;
                case KeyCode.DownArrow:
                case KeyCode.S:
                    selection = selection < 0 || selection >= RowCount - 1 ? 0 : selection + 1;
                    GameAudio.PlaySfx("UiClick", 0.2f, 0.04f);
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Space:
                    if (selection < 0) return; // 고르기 전 Enter는 무시 (창을 연 키가 새지 않게)
                    if (selection < DraftFeatures.All.Length) Toggle(selection);
                    else if (selection == RowAllOn) AllOn();
                    else Close(true);
                    break;
                default:
                    return;
            }
            e.Use();
        }

        private void Toggle(int index)
        {
            var feature = DraftFeatures.All[index];
            DraftFeatureSettings.Set(feature, !DraftFeatures.On(feature));
            GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
        }

        private static void AllOn()
        {
            DraftFeatureSettings.TurnAllOn();
            GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
        }
    }
}
