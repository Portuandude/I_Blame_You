using IBlameYou.Net;
using UnityEngine;

namespace IBlameYou.Player
{
    // 아루(P1)·벨(P2)이 플레이 중 얼마나 조작하고 있었는지 잰다 (2026-12-02 사람 목표: 둘 다 90~99%, ControlLoadRules).
    // 결과 창 "조작 비율" 줄과 개발자 모드 왼쪽 아래 작은 숫자로 보인다. 친구와 실제로 해 보고 분담을 고치는 데 쓴다.
    // 일시정지·창 때문에 게임 시간이 멈춘 동안(Time.deltaTime 0)과 방 이동 잠금 동안은 세지 않는다.
    // 개발자 모드(한 사람이 A·B 함께)에서는 숫자가 두 역할을 섞으므로 참고만 한다.
    [RequireComponent(typeof(PlayerControlState))]
    public class InputActivityTracker : MonoBehaviour
    {
        public static readonly BusyMeter A = new BusyMeter();
        public static readonly BusyMeter B = new BusyMeter();

        private const float AimPixels = 3f; // 이만큼 이상 움직여야 조준으로 친다 (손 떨림·친구 화면 비율 반올림 무시)

        private PlayerControlState control;
        private SpellCaster caster;
        private Vector3 lastMouse;
        private bool hasMouse;
        private Vector3 lastHostMouse; // 온라인에서 호스트 마우스 = 아루 마우스
        private bool hasHostMouse;

        // 새 판마다 처음부터 (PlaytestBootstrap.BuildWorld가 플레이어에 붙이고, 새 판이면 부른다. 쉼터 뒤 다음 스테이지는 이어서 센다)
        // 이번 판 벨 명상 바퀴 수 (SpellCaster가 센다, 결과 창 줄 끝)
        public static int MeditationCycles { get; private set; }
        public static void AddMeditationCycle() => MeditationCycles++;

        public static void ResetAll()
        {
            A.Reset();
            B.Reset();
            MeditationCycles = 0;
        }

        private void Awake()
        {
            control = GetComponent<PlayerControlState>();
        }

        private void Update()
        {
            float dt = control.Locked ? 0f : Time.deltaTime;
            A.Tick(dt, KindA(control) ?? AruAim());
            B.Tick(dt, KindB());
        }

        private static ControlKind? KindA(PlayerControlState control)
        {
            if (KeyBindings.GetDown(P1Action.Teleport)) return ControlKind.Teleport;
            if (KeyBindings.GetDown(P1Action.Dash) || RoleInput.MouseDashDown(control)) return ControlKind.Dash;
            if (KeyBindings.Get(P1Action.Melee) || (RoleInput.AruMouse && Input.GetMouseButton(0))) return ControlKind.Melee;
            if (KeyBindings.Get(P1Action.Jump)) return ControlKind.Jump;
            if (KeyBindings.Get(P1Action.Left) || KeyBindings.Get(P1Action.Right) || KeyBindings.Get(P1Action.Up)
                || KeyBindings.Get(P1Action.Down) || KeyBindings.Get(P1Action.Run)) return ControlKind.Move;
            return null;
        }

        // 온라인 아루가 마우스로 대시·베기 방향을 잡는 것 (호스트 마우스)
        private ControlKind? AruAim()
        {
            if (!RoleInput.AruMouse) { hasHostMouse = false; return null; }
            var mouse = Input.mousePosition;
            bool moved = hasHostMouse && (mouse - lastHostMouse).sqrMagnitude >= AimPixels * AimPixels;
            lastHostMouse = mouse;
            hasHostMouse = true;
            return moved ? ControlKind.Aim : (ControlKind?)null;
        }

        private ControlKind? KindB()
        {
            var mouse = P2Input.mousePosition;
            bool moved = hasMouse && (mouse - lastMouse).sqrMagnitude >= AimPixels * AimPixels;
            lastMouse = mouse;
            hasMouse = true;

            if (caster == null) caster = GetComponent<SpellCaster>();
            if (caster != null && caster.PatternOpen) return ControlKind.Pattern; // 패턴·마법진을 보는 동안은 손을 멈춰도 마법 입력 중
            if (control.ChantActive) return ControlKind.Circle;
            if (RoleInput.Dial.IsOpen || P2Input.GetMouseButton(1) || P2Input.mouseScrollDelta.y != 0f) return ControlKind.Pattern;
            if (AnyTopRowDown()) return ControlKind.Pattern;
            if (RoleInput.PatternKeyDown(out _)) return ControlKind.Meditation; // 마법 패턴이 닫힌 채 치는 W/A/S/D = 명상
            if (P2Input.GetMouseButton(0)) return ControlKind.BasicAttack;
            if (moved) return ControlKind.Aim;
            return null;
        }

        private static bool AnyTopRowDown()
        {
            for (var k = KeyCode.Alpha0; k <= KeyCode.Alpha9; k++)
                if (P2Input.GetKeyDown(k)) return true;
            return false;
        }

        // 결과 창 한 줄 (판에서 1초도 안 셌으면 빈 문자열)
        public static string ResultLine()
        {
            if (A.Total < 1.0) return "";
            string line = ControlLoadRules.Line(A.Ratio, B.Ratio);
            return MeditationCycles > 0 ? line + $" · 명상 {MeditationCycles}바퀴" : line;
        }
    }
}
