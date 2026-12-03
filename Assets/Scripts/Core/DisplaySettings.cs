using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 화면 설정 (2026-11-12 플레이테스트 21번): 화면 비율 16:9 고정(레터박스), 해상도, 창 / 테두리 없는 창 / 전체 화면.
    // PlayerPrefs에 저장하고, 실행 뒤 처음 시작 화면에서(SaveData.LoadSettings) 한 번 적용한다. 계산 규칙은 Chunks/DisplayRules.
    public static class DisplaySettings
    {
        private const string KeyResolution = "Settings.Resolution";
        private const string KeyWindowMode = "Settings.WindowMode";
        private const string KeyFrameLimit = "Settings.FrameLimit";

        public static int Resolution { get; private set; } = -1; // DisplayRules.Resolutions 번호
        public static int Mode { get; private set; } = DisplayRules.Borderless;
        public static int FrameLimit { get; private set; } = DisplayRules.FrameDefault; // DisplayRules.FrameLimitNames 번호

        // "기본"으로 돌아갈 때 쓸 처음 값 (프로젝트 품질 설정)
        private static int originalVSync = -1;
        private static int originalFrameRate = -1;

        // 모니터 해상도 (창 모드에서는 Screen.currentResolution이 모니터, Screen.width가 창 크기).
        public static int MonitorWidth => Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
        public static int MonitorHeight => Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;

        private static bool loaded;

        // 에디터는 도메인 리로드를 꺼 두어 loaded가 다음 플레이에 남는다: 그러면 Load가 바로 돌아가 지난 플레이 끝에 지워진
        // 레터박스(DontDestroyOnLoad)를 다시 만들지 않아 16:9 검은 띠가 사라지던 것
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false; // originalVSync/FrameRate는 남긴다: 지난 플레이가 바꾼 값을 '원래 값'으로 잡지 않게
            NotApplied = false;
        }

        // 실행마다 한 번만 (시작 화면으로 돌아올 때마다 다시 적용하면 창이 깜빡이거나 손으로 바꾼 크기가 되돌아간다).
        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            int saved = PlayerPrefs.GetInt(KeyResolution, -1);
            if (saved < 0) saved = System.Array.IndexOf(DisplayRules.Resolutions, (Screen.width, Screen.height)); // 처음 실행: 지금 창 크기가 목록에 있으면 그것을 보여 준다
            Resolution = DisplayRules.Sanitize(saved, MonitorWidth, MonitorHeight);
            int defaultMode = Screen.fullScreenMode == FullScreenMode.Windowed ? DisplayRules.Windowed
                : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? DisplayRules.Fullscreen : DisplayRules.Borderless;
            Mode = DisplayRules.SanitizeMode(PlayerPrefs.GetInt(KeyWindowMode, defaultMode));
            if (PlayerPrefs.HasKey(KeyResolution)) Apply(); // 처음 실행(저장 없음)은 Unity 기본 화면을 그대로 둔다
            else
            {
                var shown = DisplayRules.Resolutions[Resolution];
                NotApplied = shown.width != Screen.width || shown.height != Screen.height;
            }
            if (originalVSync < 0)
            {
                originalVSync = QualitySettings.vSyncCount;
                originalFrameRate = Application.targetFrameRate;
            }
            FrameLimit = DisplayRules.SanitizeFrameLimit(PlayerPrefs.GetInt(KeyFrameLimit, DisplayRules.FrameDefault));
            if (FrameLimit != DisplayRules.FrameDefault) ApplyFrameLimit();
            EnsureLetterbox();
        }

        // 처음 실행에 지금 창 크기가 목록에 없어 설정 창이 실제와 다른 해상도를 "지금"으로 보이는 중 (적용 전).
        // 이때 같은 해상도로 [적용]을 눌러도 바뀐 게 없다며 닫혀 창이 그대로이던 것 → 설정 창이 적용할 것으로 본다
        public static bool NotApplied { get; private set; }

        public static void Set(int resolution, int mode)
        {
            NotApplied = false;
            Resolution = DisplayRules.Sanitize(resolution, MonitorWidth, MonitorHeight);
            Mode = DisplayRules.SanitizeMode(mode);
            PlayerPrefs.SetInt(KeyResolution, Resolution);
            PlayerPrefs.SetInt(KeyWindowMode, Mode);
            PlayerPrefs.Save();
            Apply();
        }

        // 프레임 제한만 바꾼다 (해상도·창은 다시 만들지 않는다).
        public static void SetFrameLimit(int limit)
        {
            FrameLimit = DisplayRules.SanitizeFrameLimit(limit);
            PlayerPrefs.SetInt(KeyFrameLimit, FrameLimit);
            PlayerPrefs.Save();
            ApplyFrameLimit();
        }

        private static void ApplyFrameLimit()
        {
            var (vSync, fps) = DisplayRules.FrameSettings(FrameLimit);
            if (vSync < 0) // 기본: 처음 값으로
            {
                if (originalVSync >= 0) QualitySettings.vSyncCount = originalVSync;
                Application.targetFrameRate = originalFrameRate;
                return;
            }
            QualitySettings.vSyncCount = vSync;
            Application.targetFrameRate = fps;
        }

        private static void Apply()
        {
            if (Application.isEditor) return; // 에디터 Game 창 크기는 바꿀 수 없다 (레터박스만 적용)
            var r = DisplayRules.Resolutions[Resolution];
            Screen.SetResolution(r.width, r.height, ToUnity(Mode));
        }

        private static FullScreenMode ToUnity(int mode)
        {
            switch (mode)
            {
                case DisplayRules.Windowed: return FullScreenMode.Windowed;
                case DisplayRules.Fullscreen: return FullScreenMode.ExclusiveFullScreen;
                default: return FullScreenMode.FullScreenWindow;
            }
        }

        private static void EnsureLetterbox()
        {
            if (Object.FindAnyObjectByType<AspectLetterbox>() != null) return;
            var go = new GameObject("AspectLetterbox");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AspectLetterbox>();
        }
    }

    // 창 비율이 16:9가 아니면 메인 카메라 영역을 16:9로 줄여 가운데 두고, 남는 곳은 검은 띠로 칠한다.
    // 검은 띠: 아무것도 그리지 않는 뒤 카메라(깊이 -100)가 화면 전체를 검게 지운다. IMGUI(HUD)는 창 전체 기준 그대로.
    public class AspectLetterbox : MonoBehaviour
    {
        private Camera backdrop;
        private int lastWidth = -1;
        private int lastHeight = -1;
        private Camera lastCamera;

        private void Awake()
        {
            backdrop = gameObject.AddComponent<Camera>();
            backdrop.depth = -100f;
            backdrop.cullingMask = 0;
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = Color.black;
            backdrop.orthographic = true;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || cam == backdrop) return;
            if (cam == lastCamera && Screen.width == lastWidth && Screen.height == lastHeight) return;
            lastCamera = cam;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            var box = DisplayRules.Letterbox(Screen.width, Screen.height);
            cam.rect = new Rect(box.x, box.y, box.width, box.height);
            if (cam.depth <= backdrop.depth) cam.depth = backdrop.depth + 1f;
        }
    }
}
