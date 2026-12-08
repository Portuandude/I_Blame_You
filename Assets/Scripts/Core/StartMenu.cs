using System;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // HUD를 온라인 친구 화면에도 (Net/NetGUI)
using GUILayout = IBlameYou.Net.NetGUILayout;

namespace IBlameYou.Core
{
    // 게임 시작 전 화면 (기획서 2.8/2.9). 개발자 모드를 켜고 끄고, 볼륨을 맞추고, 로컬 테스트를 시작한다.
    // 설정과 최고 기록은 SaveData(PlayerPrefs)에 남는다.
    // 온라인 2인(호스트 방식, 컴퓨터 두 대)은 아래 버튼의 창에서 방을 열거나 참가한다 (OnlineWindow, Docs/OnlinePlay.md).
    // IMGUI로 그린다 (버튼은 UI/CuteButton.cs의 둥근 그림).
    public class StartMenu : MonoBehaviour
    {
        private Action onStart;
        private Action onContinue;
        private Action onCity; // 일반 판 시작은 스토리 소개 뒤 도시 메뉴로 (CityMenu, 2026-11-15 도시 2단계). 없으면 바로 판
        private RunSave.Data saved; // 이어 할 수 있는 런 (없으면 null)
        private bool confirmNewRun;  // 저장이 있을 때 "새로 시작"은 한 번 더 눌러야 한다
        private float confirmQuitAt = -10f; // "게임 종료"를 한 번 누른 때 (3초 안에 한 번 더 누르면 끈다, 2026-11-23 스팀 출시 준비)
        private const float QuitConfirmSeconds = 3f;
        private bool devMode;
        private bool? pendingDevMode; // 토글로 바꾼 값 (다음 Layout 이벤트에서 devMode로)
        private float musicVolume;
        private float sfxVolume;
        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle recordSmall; // 창이 낮을 때 기록 줄용 작은 글씨
        private bool recordsExpanded; // 접힌 기록 줄을 펼쳤는지 (H 또는 클릭)
        private Vector2 recordScroll;
        private bool recordsTogglePending;
        private readonly DisplaySettingsWindow display = new DisplaySettingsWindow(); // 화면 설정 창 (일시정지 메뉴와 같은 창)
        private readonly KeyBindingsWindow keys = new KeyBindingsWindow(); // P1 조작 키 창 (일시정지 메뉴와 같은 창)
        private readonly RelicCodexWindow codex = new RelicCodexWindow(); // 유물 도감 창 (C 또는 도감 줄 클릭). 게임 중에도 같은 창 (SkillHUD.Codex)
        private readonly OnlineWindow online = new OnlineWindow(); // 온라인 2인 창 (호스트 하기 / 참가하기)
        private readonly DraftFeaturesWindow drafts = new DraftFeaturesWindow(); // 가안 켜기·끄기 창 (사람 플레이 확인용, 2026-12-07)
        private GUIStyle button;
        private GUIStyle toggle;
        private GUIStyle panel;    // 둥근 패널 (HUD와 같은 Resources/UI/HUD/Panel.png)
        private Texture2D sparkle; // 제목 둘레 반짝이 별 (HUD 마나 별 그림)
        private int keySelection;   // 키보드로 고른 아래 큰 버튼 (0부터: 이어하기가 있으면 이어하기, 시작, 기능 테스트)
        private bool keyboardUsed;  // 화살표를 눌렀으면 금색 테두리를 보인다 (마우스만 쓰면 안 보인다)
        private float openedAt = -1f; // 패널이 처음 그려진 시각 (톡 커지는 연출)
        private const float PopTime = 0.3f;
        private float[] letterWidths;  // 제목 글자별 폭 (글자마다 물결치게 따로 그린다)
        private int keyActivate = -1; // Enter·Space로 누른 버튼 (그리는 자리에서 눌린 것으로 처리)
        private bool activateKeyHeld; // Enter·Space를 누른 채면 키 반복으로 "새로 시작" 확인이 저절로 넘어가지 않게, 뗄 때까지 무시
        private string[] letters;     // 제목 글자 (매 프레임 ToString 하지 않게)
        private int tipIndex = -1;    // 오늘의 팁 (처음 그릴 때 무작위)
        private bool tipAdvancePending;
        private int pendingSlotDelta; // ◀▶로 누른 슬롯 이동 (다음 Layout에서 ChangeSlot)
        private int pendingCharacterDelta; // 캐릭터 ◀▶·Q/E로 누른 캐릭터 이동 (다음 Layout에서 ChangeCharacter)
        private float tipMaxHeight = -1f; // 모든 팁 가운데 가장 높은 줄 (팁을 넘겨도 기록 줄 접힘이 바뀌지 않게)
        private float tipHeightWidth;
        private Texture2D glow;        // 반딧불 둥근 빛 (한 번 만든다)
        private Vector4[] fireflies;   // 반딧불마다 (가로 자리 0~1, 처음 높이 0~1, 오르는 속도, 깜빡임 위상)
        private const int FireflyCount = 26;

        public void Initialize(Action startCallback, Action continueCallback = null, Action cityCallback = null)
        {
            onStart = startCallback;
            onCity = cityCallback;
            onContinue = continueCallback;
            SaveData.LoadSettings(); // 저장 슬롯도 여기서 읽으니 이어하기보다 먼저
            saved = continueCallback != null ? RunSave.Load() : null;
            devMode = GameSession.DevMode;
            musicVolume = GameAudio.MusicVolume;
            sfxVolume = GameAudio.SfxVolume;
        }

        private void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = false };
            title.normal.textColor = Color.white; // 색은 OutlinedLabel이 GUI.color로 입힌다
            panel = new GUIStyle(GUI.skin.box);
            var panelTexture = Resources.Load<Texture2D>("UI/HUD/Panel");
            if (panelTexture != null)
            {
                panel.normal.background = panelTexture;
                panel.border = new RectOffset(10, 10, 10, 10);
            }
            sparkle = Resources.Load<Texture2D>("UI/HUD/Star");
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            body.normal.textColor = Color.white;
            recordSmall = new GUIStyle(body) { fontSize = 13 };
            recordSmall.hover.textColor = new Color(1f, 0.92f, 0.6f); // 접힌 줄은 버튼처럼 눌리니 올리면 노랗게
            button = CuteButton.Create(20); // 둥근 젤리 버튼 (UI/CuteButton.cs)
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 20 };
        }

        private void OnGUI()
        {
            EnsureStyles();
            // ◀▶ 클릭으로 바꾼 슬롯은 다음 Layout 이벤트 맨 앞에서 반영한다: 클릭 이벤트 도중 saved가 바뀌면
            // 아래 이어하기 버튼 수가 Layout 때와 달라져 IMGUI 오류가 날 수 있다 (버그 점검 2026-11-24)
            if (Event.current.type == EventType.Layout && pendingSlotDelta != 0)
            {
                int delta = pendingSlotDelta;
                pendingSlotDelta = 0;
                ChangeSlot(delta);
            }
            if (Event.current.type == EventType.Layout && pendingCharacterDelta != 0)
            {
                int delta = pendingCharacterDelta;
                pendingCharacterDelta = 0;
                ChangeCharacter(delta);
            }
            // 개발자 모드 토글도 같은 이유로 다음 Layout에서 반영한다: 클릭(MouseUp) 이벤트 도중 바뀌면 바로 아래 "시작 스테이지" 버튼과
            // 도움말·기록 줄 높이가 Layout 때와 달라져 IMGUI 오류가 나고 그 이벤트의 나머지 창이 그려지지 않는다 (버그 점검 2026-11-25)
            if (Event.current.type == EventType.Layout && pendingDevMode.HasValue)
            {
                devMode = pendingDevMode.Value;
                pendingDevMode = null;
            }

            const float width = 640f;
            float height = Mathf.Min(640f, Screen.height - 20f); // 낮은 창에서도 버튼이 잘리지 않게
            var area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            if (openedAt < 0f) openedAt = Time.unscaledTime;
            var screenMatrix = GUI.matrix;
            float pop = PopScale();
            DrawFireflies(); // 패널 뒤 배경 (화면 좌표, 톡 배율 전에)
            if (pop != 1f) GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), area.center); // 도감·화면 설정 창은 원래 크기로 (아래에서 되돌린다)
            GUI.Box(area, GUIContent.none, panel);
            GUI.Box(area, GUIContent.none, panel); // 두 겹으로 덜 비치게 (HUD 창과 같은 방식)

            var e = Event.current;
            if (!display.IsOpen && !keys.IsOpen && !online.IsOpen && !drafts.IsOpen && e.type == EventType.KeyDown && (e.keyCode == KeyCode.C || (codex.IsOpen && e.keyCode == KeyCode.Escape)))
            {
                if (e.keyCode == KeyCode.C && !codex.IsOpen) codex.Show(devMode); // 다시 열면 고른 칸 없이, 메뉴 토글 모드로 시작
                else codex.Close(true); // 사람이 닫으면 "통"
                e.Use();
            }
            if (!display.IsOpen && !keys.IsOpen && !codex.IsOpen && !online.IsOpen && !drafts.IsOpen) HandleMenuKeys(e);
            else if (e.type == EventType.KeyUp && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space))
                activateKeyHeld = false; // 창이 열린 동안 뗐어도 풀어 둔다 (닫은 뒤 첫 Enter가 무시되지 않게, 리뷰 LOW)
            bool wasEnabled = GUI.enabled;
            GUI.enabled = !codex.IsOpen && !display.IsOpen && !keys.IsOpen && !online.IsOpen && !drafts.IsOpen; // 도감·화면 설정·조작 키·온라인 창이 열려 있으면 뒤 메뉴는 누를 수 없게

            GUILayout.BeginArea(new Rect(area.x + 24f, area.y + 16f, width - 48f, height - 32f));
            DrawTitle(GUILayoutUtility.GetRect(width - 48f, 60f, GUILayout.Height(60f)));
            GUILayout.Space(4f); // 예전 Label의 아래 여백 (리뷰 LOW)
            GUILayout.Label(IntroText, body);
            GUILayout.Space(12f);

            bool shownDev = pendingDevMode ?? devMode; // 누른 순간 체크 표시는 바로 바뀌게 (컨트롤 구조는 devMode로)
            bool toggledDev = GUILayout.Toggle(shownDev, "  개발자 모드 (한 사람이 A/B 동시 조작, 미니게임 생략)", toggle);
            if (toggledDev != shownDev) pendingDevMode = toggledDev;
            if (devMode) // 개발자 모드만: 시작 스테이지 1~5 (누를 때마다 다음, 5 다음 1) — 숲·쉼터·마지막 스테이지 시험
            {
                int stage = StageRoster.Clamp(GameSession.DevStartStage);
                string theme = StageRoster.IsForest(stage) ? " (숲)" : "";
                if (IBlameYou.UI.CuteButton.LayoutButton($"시작 스테이지 {stage}{theme} — 눌러서 바꾸기", recordSmall))
                {
                    GameSession.DevStartStage = stage >= StageRoster.LastStage ? StageRoster.FirstStage : stage + 1;
                    GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
                }
            }
            GUILayout.Space(8f);
            GUILayout.Label(devMode ? DevModeHelp : NormalModeHelp, body);
            GUILayout.Space(12f);
            musicVolume = VolumeSlider("배경음악", musicVolume);
            sfxVolume = VolumeSlider("효과음", sfxVolume);
            GameAudio.MusicVolume = musicVolume; // 메뉴 음악에 바로 반영
            GameAudio.SfxVolume = sfxVolume;
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (IBlameYou.UI.CuteButton.LayoutButton($"{SaveData.RelicCodexSummary(devMode, IBlameYou.Player.RelicBook.All.Length)} — 보기 (C)", recordSmall))
            {
                codex.Show(devMode);
            }
            GUILayout.FlexibleSpace();
            if (IBlameYou.UI.CuteButton.LayoutButton("조작 키", recordSmall)) keys.Show();
            if (IBlameYou.UI.CuteButton.LayoutButton("화면 설정", recordSmall)) display.Show();
            if (IBlameYou.UI.CuteButton.LayoutButton(DraftFeaturesWindow.ButtonLabel(), recordSmall)) drafts.Show(); // 가안 켜기·끄기 (플레이 확인용, 2026-12-07)
            GUILayout.EndHorizontal();
            DrawSaveSlot();
            DrawTip(width - 48f);
            DrawRecords(width - 48f, height - 32f);
            GUILayout.FlexibleSpace();

            if (saved != null)
            {
                string mode = saved.devMode ? "개발자 모드" : "일반 모드";
                string where = saved.atStageStart ? (saved.stage > 1 ? $"스테이지 {saved.stage} 앞 쉼터" : $"스테이지 {saved.stage} 처음부터") : $"스테이지 {Mathf.Max(1, saved.stage)}";
                if (MenuButton(0, $"이어하기 — {where} · 레벨 {saved.level} · {SaveData.FormatTime(saved.elapsed)} ({mode})", 44f) && !launching)
                {
                    launching = true;
                    GameSession.DevMode = pendingDevMode ?? devMode; // 메뉴의 토글이 설정값 (런은 저장된 모드로 진행, PlaytestBootstrap.ContinueWorld)
                    SaveData.SaveSettings();
                    GameSession.Started = true;
                    GameSession.FeatureTest = false;
                    Launch(onContinue);
                }

                GUILayout.Space(4f);
            }

            string startLabel = saved == null ? "플레이 테스트 시작 (일반 판)"
                : confirmNewRun ? "정말 새로 시작? 이어하던 런이 지워진다 (한 번 더 누르기)" : "플레이 테스트 새로 시작";
            bool startPressed = MenuButton(StartSlot, startLabel, 48f);
            if (startPressed && saved != null && !confirmNewRun)
            {
                confirmNewRun = true;
            }
            else if (startPressed)
            {
                StartRun(false); // GUILayout 영역을 닫아야 하므로 return 없이 아래까지 그린다 (예전 시작 버튼과 같음)
            }

            // 기능 테스트 모드: 적 없는 시험용 맵에서 몬스터·유물·협동 기능을 키로 불러 시험 (이어하던 런은 건드리지 않는다)
            GUILayout.Space(4f);
            if (MenuButton(StartSlot + 1, "기능 테스트 시작 (빈 방에서 몬스터·유물·협동 기능 시험, 기록 안 남음)", 40f))
            {
                StartRun(true);
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal(); // 온라인 2인 · 게임 종료 (한 줄이라 메뉴 높이는 그대로)
            if (MenuButton(StartSlot + 2, OnlineWindow.ButtonLabel(), 40f)) online.Show();
            bool confirmingQuit = Time.unscaledTime - confirmQuitAt < QuitConfirmSeconds;
            if (MenuButton(StartSlot + 3, confirmingQuit ? "정말 종료? (한 번 더)" : "게임 종료", 40f, 170f))
            {
                if (confirmingQuit) QuitGame();
                else confirmQuitAt = Time.unscaledTime;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            GUI.enabled = wasEnabled;
            GUI.matrix = screenMatrix;
            if (codex.IsOpen) codex.Draw(panel, body, recordSmall, button);
            bool displayWasOpen = display.IsOpen || keys.IsOpen || drafts.IsOpen;
            drafts.Draw(panel, body, button);
            display.Draw(panel, body, button);
            keys.Draw(panel, body, button);
            online.Draw(panel, body, button);
            // 화면 설정 창을 Enter·Space로 닫고 그 키를 누르고 있으면, 키 반복이 뒤 메뉴 버튼을 누르지 않게 (리뷰 LOW)
            if (displayWasOpen && !display.IsOpen && !keys.IsOpen && !drafts.IsOpen && (Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.Space)))
                activateKeyHeld = true;
        }

        // 캐릭터 저장 슬롯 1~3 (CharacterSlotRule): ◀ 캐릭터 N ▶ · 코드 · 영혼석. Q/E 키로도 바꾼다. 캐릭터마다 도시 진행·세이브 슬롯 99개가 따로.
        // 저장 슬롯 1~99 (SaveSlotRule): ◀ 슬롯 NN ▶ · 그 슬롯 저장 요약. ←→ 키로도 바꾼다. 슬롯마다 이어하기·숨은 능력치가 따로.
        private void DrawSaveSlot()
        {
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            int characterDelta = 0;
            bool canChangeCharacter = !CharacterLocked;
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && canChangeCharacter;
            if (IBlameYou.UI.CuteButton.LayoutButton("◀", recordSmall, GUILayout.Width(36f))) characterDelta = -1;
            GUILayout.Label(CharacterSlotRule.Label(GameSession.Character), body, GUILayout.Width(80f));
            if (IBlameYou.UI.CuteButton.LayoutButton("▶", recordSmall, GUILayout.Width(36f))) characterDelta = 1;
            GUI.enabled = wasEnabled;
            string code = SaveData.CharacterCode();
            string characterLine = $"코드 {CharacterSlotRule.Format(code)} · 영혼석 {SaveData.HeartDust(devMode)}";
            if (code.Length == 0) characterLine += " (코드는 처음 같이 접속할 때 정해져요)";
            if (!canChangeCharacter) characterLine += " · 친구 접속 중";
            GUILayout.Label(characterLine, recordSmall);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (characterDelta != 0) pendingCharacterDelta = characterDelta; // OnGUI 맨 앞 Layout에서 바꾼다

            GUILayout.BeginHorizontal();
            int delta = 0;
            if (IBlameYou.UI.CuteButton.LayoutButton("◀", recordSmall, GUILayout.Width(36f))) delta = -1;
            GUILayout.Label(SaveSlotRule.Label(GameSession.SaveSlot), body, GUILayout.Width(80f));
            if (IBlameYou.UI.CuteButton.LayoutButton("▶", recordSmall, GUILayout.Width(36f))) delta = 1;
            string summary = saved != null ? $"쉼터 저장 — 스테이지 {saved.stage} · 레벨 {saved.level}" : "비어 있음 (새 판)";
            GUILayout.Label(summary, body);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (delta != 0) pendingSlotDelta = delta; // OnGUI 맨 앞 Layout에서 바꾼다
        }

        // 친구가 들어와 있으면 캐릭터를 못 바꾼다 (접속할 때 두 사람 캐릭터 코드를 맞춰 받아 줬다, Net/NetSession)
        private static bool CharacterLocked => IBlameYou.Net.NetSession.RemoteP2Active;

        private void ChangeCharacter(int delta)
        {
            if (launching || CharacterLocked) return;
            int oldStart = StartSlot;
            SaveData.SelectCharacter(CharacterSlotRule.Step(GameSession.Character, delta));
            saved = onContinue != null ? RunSave.Load() : null;
            confirmNewRun = false;
            keySelection = Mathf.Clamp(keySelection + StartSlot - oldStart, 0, MenuButtonCount - 1); // ChangeSlot과 같은 이유
            GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
        }

        private void ChangeSlot(int delta)
        {
            if (launching) return;
            int oldStart = StartSlot;
            SaveData.SelectSaveSlot(SaveSlotRule.Step(GameSession.SaveSlot, delta));
            saved = onContinue != null ? RunSave.Load() : null;
            confirmNewRun = false;
            // 이어하기 버튼이 생기거나 없어지면 고른 버튼이 한 칸 밀린다: 같은 버튼(새로 시작 등)을 계속 가리키게 (빈 슬롯으로 가면 Enter가 기능 테스트를 시작하던 것)
            keySelection = Mathf.Clamp(keySelection + StartSlot - oldStart, 0, MenuButtonCount - 1);
            GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
        }

        // 아래 큰 버튼 수: (이어하기) · 시작 · 기능 테스트 · 온라인 2인 · 게임 종료.
        private int StartSlot => saved != null ? 1 : 0;
        private int MenuButtonCount => StartSlot + 4;

        // 실행 파일에서는 끈다. 에디터에서는 플레이 모드만 멈춘다 (Application.Quit은 에디터에서 아무 일도 안 한다).
        private static void QuitGame()
        {
            SaveData.SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 키보드로 아래 큰 버튼 고르기 (↑↓·W/S) · 누르기 (Enter·Space). 일시정지 창과 같은 방식.
        // OnGUI는 Update 뒤에 돌고, 시작하면 만들어지는 플레이어는 다음 프레임부터 Update를 돌아 이 Enter·Space가 순간이동·점프로 새지 않는다.
        private void HandleMenuKeys(Event e)
        {
            if (e.type == EventType.KeyUp && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space))
                activateKeyHeld = false;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow) // 저장 슬롯 바꾸기
            {
                pendingSlotDelta = e.keyCode == KeyCode.LeftArrow ? -1 : 1; // ◀▶ 클릭처럼 다음 Layout에서 바꾼다 (키 이벤트 도중 이어하기 버튼 수가 바뀌면 IMGUI 오류, 버그 점검 2026-11-24)
                e.Use();
                return;
            }
            if (e.keyCode == KeyCode.Q || e.keyCode == KeyCode.E) // 캐릭터 바꾸기
            {
                if (!CharacterLocked) pendingCharacterDelta = e.keyCode == KeyCode.Q ? -1 : 1;
                e.Use();
                return;
            }
            int step = 0;
            if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.W) step = -1;
            else if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.S) step = 1;
            if (step != 0)
            {
                // 첫 화살표는 지금 고른 칸(처음엔 맨 위 버튼)을 보여 주기만 한다
                if (keyboardUsed) keySelection = (keySelection + step + MenuButtonCount) % MenuButtonCount;
                keyboardUsed = true;
                GameAudio.PlaySfx("UiClick", 0.35f, 0.04f);
                e.Use();
                return;
            }

            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space)
            {
                e.Use();
                if (activateKeyHeld) return; // 누른 채 키 반복
                activateKeyHeld = true;
                keyActivate = Mathf.Clamp(keySelection, 0, MenuButtonCount - 1);
                keyboardUsed = true;
                e.Use();
            }
        }

        // 아래 큰 버튼 하나: 마우스로 눌렀거나 Enter·Space로 골라 눌렀으면 true. 고른 버튼에는 금색 테두리.
        private bool MenuButton(int slot, string label, float height, float width = 0f)
        {
            bool pressed = width > 0f
                ? IBlameYou.UI.CuteButton.LayoutButton(label, button, GUILayout.Height(height), GUILayout.Width(width))
                : IBlameYou.UI.CuteButton.LayoutButton(label, button, GUILayout.Height(height));
            if (keyboardUsed && slot == keySelection && GUI.enabled) IBlameYou.UI.CuteButton.DrawSelection(GUILayoutUtility.GetLastRect());
            if (pressed) keySelection = slot; // 마우스로 누른 버튼도 고른 칸으로 (새로 시작 확인을 Enter로 이어 누를 수 있게)
            if (keyActivate == slot)
            {
                keyActivate = -1;
                if (GUI.enabled && !pressed)
                {
                    GameAudio.PlaySfx("UiClick", 0.7f, 0.04f); // 마우스로 누를 때와 같은 소리
                    pressed = true;
                }
            }
            return pressed;
        }

        private bool launching; // 같은 프레임에 버튼이 두 번 눌려도(클릭 + Enter) 판을 한 번만 시작 (Destroy는 프레임 끝에 일어난다)

        private void StartRun(bool featureTest)
        {
            if (launching) return;
            launching = true;
            GameSession.DevMode = pendingDevMode ?? devMode;
            SaveData.SaveSettings();
            GameSession.Started = true;
            GameSession.FeatureTest = featureTest;
            if (featureTest)
            {
                Launch(onStart);
                return;
            }
            if (!StoryIntro.Enabled)
            {
                // 2026-11-24: 인트로를 꺼 둔 동안은 바로 도시 메뉴 (없으면 바로 출발)
                if (onCity != null)
                {
                    var toCity = onCity;
                    Destroy(this);
                    toCity(); // 도시 메뉴의 "출발"이 판을 시작한다
                    return;
                }
                Launch(onStart);
                return;
            }
            // 일반 판은 먼저 웹툰식 스토리 소개 (2026-11-14 사람 지시). 끝나거나 둘이 같이 건너뛰면 출발한다.
            var start = onStart;
            var city = onCity;
            var intro = gameObject.AddComponent<StoryIntro>();
            Destroy(this);
            intro.Begin(() =>
            {
                if (city != null)
                {
                    city(); // 도시 메뉴의 "출발"이 판을 시작한다
                    return;
                }
                start?.Invoke();
                GameAudio.PlaySfx("RunStart", 0.8f);
                ScreenFlash.StartFade();
            });
        }

        // 출발: 밝은 "따-링!"(Tools/AudioGen RunStart) + 월드를 만든 뒤 어두운 덮개에서 0.5초 동안 밝아지며 시작 (ScreenFlash.StartFade).
        // 덮개는 월드가 만든 카메라에 붙어야 하므로 callback 뒤에 부른다 (Destroy는 프레임 끝에 일어나 이 코드는 끝까지 돈다).
        private void Launch(Action callback)
        {
            Destroy(this);
            callback?.Invoke();
            GameAudio.PlaySfx("RunStart", 0.8f);
            ScreenFlash.StartFade();
        }

        // 제목: 진한 외곽선 + gold 테두리 + 크림 글자, 위아래로 둥실, 둘레에 반짝이 별 4개가 번갈아 깜빡임.
        private static readonly Vector2[] SparkleSpots = { new Vector2(-0.36f, -0.3f), new Vector2(0.38f, -0.25f), new Vector2(-0.3f, 0.4f), new Vector2(0.33f, 0.42f) };

        // 패널이 열린 직후 톡 커지는 배율 (0.85 → 1.04 → 1, 일시정지 창과 같은 모양). 끝났으면 1.
        private float PopScale()
        {
            float t = (Time.unscaledTime - openedAt) / PopTime;
            if (t >= 1f || t < 0f) return 1f;
            return t < 0.6f
                ? Mathf.Lerp(0.85f, 1.04f, Mathf.SmoothStep(0f, 1f, t / 0.6f))
                : Mathf.Lerp(1.04f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
        }

        // 패널 뒤 배경: 아래에서 천천히 떠오르며 좌우로 흔들리고 깜빡이는 반딧불 (연두·금빛). Repaint 때만 그린다.
        private void DrawFireflies()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (fireflies == null)
            {
                var random = new System.Random(20261113); // 매번 같은 배치 (화면을 다시 열어도 튀지 않게)
                fireflies = new Vector4[FireflyCount];
                for (int i = 0; i < FireflyCount; i++)
                    fireflies[i] = new Vector4((float)random.NextDouble(), (float)random.NextDouble(),
                        0.025f + 0.035f * (float)random.NextDouble(), (float)random.NextDouble() * Mathf.PI * 2f);
            }
            if (glow == null) glow = MakeGlow();

            float time = Time.unscaledTime;
            float span = Screen.height + 40f; // 화면 아래 밖 20픽셀에서 위 밖 20픽셀까지
            var previous = GUI.color;
            for (int i = 0; i < fireflies.Length; i++)
            {
                var f = fireflies[i];
                float rise = Mathf.Repeat(f.y + time * f.z, 1f);
                float y = Screen.height + 20f - rise * span;
                float x = f.x * Screen.width + Mathf.Sin(time * 0.7f + f.w) * 24f;
                float twinkle = 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(time * 2.1f + f.w * 3f));
                float edge = Mathf.Min(1f, Mathf.Min(rise, 1f - rise) * 6f); // 위아래 끝에서 흐려지며 나타나고 사라진다
                float size = 10f + 6f * ((i * 7) % 5) / 4f;
                GUI.color = (i % 3 == 0 ? new Color(1f, 0.85f, 0.4f) : new Color(0.75f, 1f, 0.45f)) * new Color(1f, 1f, 1f, 0.8f * twinkle * edge);
                GUI.DrawTexture(new Rect(x - size / 2f, y - size / 2f, size, size), glow, ScaleMode.StretchToFill, true);
            }
            GUI.color = previous;
        }

        // 가운데가 밝고 가장자리로 흐려지는 16×16 둥근 빛
        private static Texture2D MakeGlow()
        {
            const int n = 16;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * n + x] = new Color(1f, 1f, 1f, a * a);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow); // 런을 시작하면 메뉴가 사라지므로 만든 텍스처도 치운다
        }

        private const string TitleText = "I Blame You!";

        private void DrawTitle(Rect rect)
        {
            float time = Time.unscaledTime;
            // 글자마다 따로 그려 왼쪽부터 물결치듯 통통 (한 글자씩 0.45 라디안 늦게, 위로만 튄다)
            if (letterWidths == null)
            {
                letterWidths = new float[TitleText.Length];
                letters = new string[TitleText.Length];
                for (int i = 0; i < TitleText.Length; i++) letters[i] = TitleText[i].ToString();
                for (int i = 0; i < TitleText.Length; i++)
                {
                    // 글자 폭만 (스타일 여백은 빼서 글자 사이가 벌어지지 않게). 공백은 CalcSize가 작게 잡으니 글자 크기의 0.3
                    letterWidths[i] = TitleText[i] == ' ' ? title.fontSize * 0.3f
                        : Mathf.Max(1f, title.CalcSize(new GUIContent(letters[i])).x - title.padding.horizontal);
                }
            }
            float total = 0f;
            for (int i = 0; i < letterWidths.Length; i++) total += letterWidths[i];
            float x = rect.center.x - total / 2f;
            for (int i = 0; i < TitleText.Length; i++)
            {
                float w = letterWidths[i];
                if (TitleText[i] != ' ')
                {
                    // 예전 둥실(±3)처럼 위로 3픽셀까지만 넘게: 2픽셀 내려 앉혀 두고 5픽셀 튄다 (BeginArea 위쪽에서 잘리지 않게)
                    float hop = Mathf.Max(0f, Mathf.Sin(time * 3.2f - i * 0.45f)) * 5f - 2f;
                    float boxWidth = w + title.padding.horizontal + 8f; // 외곽선이 잘리지 않게 양옆 4픽셀 여유 (가운데 정렬이라 글자는 x+w/2에 선다)
                    var letter = new Rect(x + w / 2f - boxWidth / 2f, rect.y - hop, boxWidth, rect.height);
                    OutlinedLabel.Draw(letter, letters[i], title, OutlinedLabel.Cream, OutlinedLabel.Gold, 2.5f, 2f);
                }
                x += w;
            }

            if (sparkle == null) return;
            var previous = GUI.color;
            for (int i = 0; i < SparkleSpots.Length; i++)
            {
                float pulse = Mathf.Max(0f, Mathf.Sin(time * 3f + i * 1.7f)); // 0이면 숨는다
                if (pulse <= 0.01f) continue;
                float size = 10f + 8f * pulse;
                var center = new Vector2(rect.center.x + SparkleSpots[i].x * 400f, rect.center.y + SparkleSpots[i].y * rect.height);
                GUI.color = new Color(1f, 1f, 1f, pulse);
                GUI.DrawTexture(new Rect(center.x - size / 2f, center.y - size / 2f, size, size), sparkle, ScaleMode.ScaleToFit, true);
            }

            GUI.color = previous;
        }

        // 시작하지 않고 메뉴에서 바로 끄더라도 바꾼 설정은 남긴다.
        private void OnApplicationQuit()
        {
            GameSession.DevMode = pendingDevMode ?? devMode;
            SaveData.SaveSettings();
        }

        private float VolumeSlider(string name, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{name} {value * 100f:0}%", body, GUILayout.Width(150f));
            value = GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.Height(24f));
            GUILayout.EndHorizontal();
            return value;
        }

        // 오늘의 팁: 메뉴를 열 때 무작위 한 줄, 누르면 다음 팁. 바꾸기는 Layout 때만 (한 이벤트 안에서 레이아웃이 어긋나지 않게).
        private void DrawTip(float innerWidth)
        {
            if (tipIndex < 0) tipIndex = UnityEngine.Random.Range(0, Tips.Length);
            if (Event.current.type == EventType.Layout && tipAdvancePending)
            {
                tipIndex = (tipIndex + 1) % Tips.Length;
                tipAdvancePending = false;
            }
            if (IBlameYou.UI.CuteButton.LayoutButton(TipLabel(tipIndex), recordSmall, GUILayout.Height(TipMaxHeight(innerWidth))))
                tipAdvancePending = true;
        }

        private static string TipLabel(int index) => $"오늘의 팁 · {Tips[index].Replace("{TELEPORT}", IBlameYou.Player.KeyBindings.TeleportKeys)} ▸";

        private float TipMaxHeight(float innerWidth)
        {
            if (tipMaxHeight >= 0f && Mathf.Approximately(tipHeightWidth, innerWidth)) return tipMaxHeight;
            tipHeightWidth = innerWidth;
            tipMaxHeight = 0f;
            for (int i = 0; i < Tips.Length; i++)
                tipMaxHeight = Mathf.Max(tipMaxHeight, recordSmall.CalcHeight(new GUIContent(TipLabel(i)), innerWidth - recordSmall.margin.horizontal));
            return tipMaxHeight;
        }

        private static readonly string[] Tips =
        {
            "B가 마법진을 50% 이하로 그리면 마나만 날아간다. 90% 이상이면 피해가 커진다",
            "순간이동은 {TELEPORT}. 아래로 가면 발판을 뚫고 내려간다", // {TELEPORT} = 지금 P1 키 (TipLabel)
            "안 가 본 방 문 앞에는 금빛 마름모가 반짝인다",
            "마을은 스테이지마다 하나. 식당에서 배를 채우고 상점에서 장비를 산다",
            "C를 누르면 게임 중에도 유물 도감을 볼 수 있다",
            "위험한 길 끝에는 동전 무더기가 숨어 있곤 하다",
            "정예가 나오면 화면 가장자리가 보라색으로 깜빡인다",
            "골드는 그 판에서만 쓸 수 있다. 아끼지 말자",
            "Esc 일시정지 창 왼쪽에서 전체 지도를 볼 수 있다",
            "대쉬·달리기 점프로 넓은 틈도 건널 수 있다",
        };

        private const string IntroText = "한 마법사를 두 사람이 나눠 조작한다. P1(A)은 이동·방어, P2(B)는 공격. 마나는 하나뿐이다.";

        // 기록 줄(최고·최근 클리어·쓰러진 곳)이 늘어 낮은 창에서 버튼을 밀어내지 않게:
        // 다 들어가면 보통 글씨, 모자라면 작은 글씨, 그래도 모자라면 첫 줄만 두고 "기록 더 보기 (H)"로 접는다.
        private void DrawRecords(float innerWidth, float innerHeight)
        {
            string full = RecordLine(devMode);
            float available = innerHeight - FixedContentHeight(innerWidth);
            if (body.CalcHeight(new GUIContent(full), innerWidth) <= available)
            {
                recordsTogglePending = false; // 접을 필요가 없어졌으면 남은 전환 요청은 버린다 (리뷰 LOW)
                GUILayout.Label(full, body);
                return;
            }
            if (recordSmall.CalcHeight(new GUIContent(full), innerWidth) <= available)
            {
                recordsTogglePending = false;
                GUILayout.Label(full, recordSmall);
                return;
            }

            // 펼침 상태는 Layout 이벤트에서만 바꾼다: 한 이벤트 안에서 Layout과 다른 컨트롤 구조가 되지 않게
            if (Event.current.type == EventType.Layout && recordsTogglePending)
            {
                recordsExpanded = !recordsExpanded;
                recordsTogglePending = false;
            }
            if (GUI.enabled && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.H) // 도감·설정·온라인 창이 열려 있으면 H는 그 창 몫 (주소 칸 글자 등)
            {
                recordsTogglePending = true;
                Event.current.Use();
            }
            int firstBreak = full.IndexOf('\n');
            if (firstBreak < 0) // 한 줄뿐이면 접을 것이 없다
            {
                GUILayout.Label(full, recordSmall);
                return;
            }
            string shown = recordsExpanded ? full + "\n▲ 기록 접기 (H)" : full.Substring(0, firstBreak) + "\n▼ 기록 더 보기 (H)";
            if (!recordsExpanded)
            {
                if (IBlameYou.UI.CuteButton.LayoutButton(shown, recordSmall)) recordsTogglePending = true;
                return;
            }
            // 펼쳐도 버튼을 밀어내지 않게 남는 높이 안에서 스크롤한다 (리뷰 MEDIUM)
            recordScroll = GUILayout.BeginScrollView(recordScroll, GUILayout.Height(Mathf.Max(40f, available)));
            if (IBlameYou.UI.CuteButton.LayoutButton(shown, recordSmall)) recordsTogglePending = true;
            GUILayout.EndScrollView();
        }

        // 기록 줄을 뺀 나머지(제목·설명·토글·조작법·음량·버튼)가 차지하는 높이 어림값. GUILayout 기본 여백(줄마다 약 4px)까지 더한다.
        private float FixedContentHeight(float innerWidth)
        {
            float h = 60f + 4f + body.CalcHeight(new GUIContent(IntroText), innerWidth) + 12f;
            h += toggle.CalcHeight(new GUIContent("  개발자 모드"), innerWidth) + 8f;
            h += body.CalcHeight(new GUIContent(devMode ? DevModeHelp : NormalModeHelp), innerWidth) + 12f;
            h += 2f * 26f + 8f;                       // 음량 슬라이더 두 줄
            h += 22f;                                 // 유물 도감 줄
            h += 26f + 4f;                            // 저장 슬롯 줄
            h += TipMaxHeight(innerWidth) + 4f;       // 오늘의 팁 (가장 긴 팁 기준)
            if (saved != null) h += 44f + 4f;         // 이어하기 버튼
            h += 48f + 4f + 40f + 40f;                // 시작·기능 테스트·온라인 버튼
            return h + 12f * 4f;                      // 요소 사이 기본 여백
        }

        private static string RecordLine(bool dev)
        {
            int level = SaveData.BestLevel(dev);
            int gold = SaveData.BestGold(dev); // 한 판에 모은 골드
            string mode = dev ? "개발자 모드" : "일반 모드";
            string line = $"최고 기록 ({mode})  클리어 {SaveData.FormatTime(SaveData.BestClearTime(dev))} · 최고 레벨 {(level > 0 ? level.ToString() : "-")} · 최고 골드 {(gold > 0 ? gold.ToString() : "-")}";
            int endings = EndingRule.SeenCount(SaveData.EndingsMask(dev)); // 본 엔딩 (E7 — 새 게임에도 남는다, 본 적이 있을 때만)
            if (endings > 0) line += $" · 엔딩 {endings}/{EndingRule.DistinctEndingCount}";
            string recent = SaveData.RecentClearSummary(dev); // 최근 5판 평균 (15분 조정 판단용)
            if (!string.IsNullOrEmpty(recent)) line += "\n" + recent;
            string defeats = SaveData.RecentDefeatSummary(dev); // 최근 쓰러진 판들이 간 방 거리 평균 (어려운 구간 찾기용)
            if (!string.IsNullOrEmpty(defeats)) line += "\n" + defeats;
            return line;
        }

        // P1 줄은 지금 조작 키로 (KeyBindings, 기본값이면 예전 문구와 같은 키 이름)
        private static string P1KeysLine =>
            $"이동 {IBlameYou.Player.KeyBindings.MoveKeys} · 점프 {IBlameYou.Player.KeyBindings.Name(IBlameYou.Player.P1Action.Jump)} · 달리기 {IBlameYou.Player.KeyBindings.Name(IBlameYou.Player.P1Action.Run)} · 대쉬 {IBlameYou.Player.KeyBindings.Name(IBlameYou.Player.P1Action.Dash)} · 순간이동 {IBlameYou.Player.KeyBindings.TeleportKeys} · 근접 베기 {IBlameYou.Player.KeyBindings.Name(IBlameYou.Player.P1Action.Melee)} (온라인은 호스트 마우스: 좌클릭 베기 · 우클릭 마우스 쪽 대쉬)";

        private static string DevModeHelp =>
            "A  " + P1KeysLine + "\n" +
            "B  평타 마우스 좌클릭 (마우스 쪽으로)\n" +
            "B  공격 스킬 상단 1~4 또는 6~9 (불/물/바람/땅) 마법진 없이 즉시 발동\n" +
            "치트  F1 무적 · F2 마나 무한 · F3 방 안의 적 처치 · F4 체력 회복";

        private static string NormalModeHelp =>
            "P1(A)  키보드: " + P1KeysLine + "\n" +
            "P2(B)  마우스: 평타 좌클릭\n" +
            "P2(B)  공격 스킬 우클릭 꾹 → 다이얼에서 고르고 떼기(또는 휠+우클릭, 상단 1~4) → 머리 위 W/A/S/D 패턴 치기 (온라인은 W/A/S/D, 한 키보드면 방향키. 기본·중급 4개, 대마법 8개, 극대마법 12개) → 중급부터 이어서 마법진 한붓그리기 (우클릭·Esc 취소)\n" +
            "P2가 마법을 쓰는 동안에도 게임은 그대로 흐르고 P1은 계속 움직일 수 있다.";
    }
}
