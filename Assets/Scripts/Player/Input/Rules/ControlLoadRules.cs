using System;
using System.Collections.Generic;

namespace IBlameYou.Player
{
    // 두 플레이어 "조작 중" 비율 (2026-12-02 사람 요청: "플레이 중 90%~99% 이상 조작 중이어야 해", 둘 다 지루하지 않게, 한 가지만 계속해서 피로하지 않게).
    // 게임(InputActivityTracker)과 시뮬레이션(ControlLoadSim)이 같은 계산을 쓴다.
    //
    // 조작 중 = 마지막 입력에서 GraceSeconds 안. 사람은 0.3~0.6초마다 키를 누르거나 마우스를 움직이며, 그 사이 짧은 틈은 "보고 있다"로 친다.
    // 한 가지 쏠림 = 조작 중인 시간 가운데 가장 많이 한 한 가지(이동·전투·마법진 …)의 몫. 높을수록 단조롭고 피로하다.
    public enum ControlKind { Move = 0, Jump, Dash, Teleport, Melee, Aim, BasicAttack, Pattern, Circle, Meditation, Interact }

    public static class ControlLoadRules
    {
        public const float GraceSeconds = 0.75f;
        public const float TargetMin = 0.90f; // 사람 목표 90~99%
        public const float TargetMax = 0.99f;
        public const float MonotonyMax = 0.60f; // 한 가지 쏠림이 이보다 크면 "한 가지만 한다"로 본다 (가안)
        public const int KindCount = 11;

        // 결과 창·도움말 한 줄. 목표 안이면 초록, 모자라면 주황.
        public static string Line(float ratioA, float ratioB)
        {
            return $"조작 비율 아루 {Tint(ratioA)} · 벨 {Tint(ratioB)} (목표 {Pct(TargetMin)}~{Pct(TargetMax)})";
        }

        public static string Pct(float ratio) => $"{(int)Math.Round(ratio * 100f)}%";

        public static bool InTarget(float ratio) => ratio >= TargetMin;

        private static string Tint(float ratio) => $"<color=#{(InTarget(ratio) ? "7dff7a" : "ffa040")}>{Pct(ratio)}</color>";

        public static string KindName(ControlKind kind)
        {
            switch (kind)
            {
                case ControlKind.Move: return "이동";
                case ControlKind.Jump: return "점프";
                case ControlKind.Dash: return "대시";
                case ControlKind.Teleport: return "순간이동";
                case ControlKind.Melee: return "근접 베기";
                case ControlKind.Aim: return "조준";
                case ControlKind.BasicAttack: return "마력탄";
                case ControlKind.Pattern: return "마법 고르기·패턴";
                case ControlKind.Circle: return "마법진";
                case ControlKind.Meditation: return "명상";
                case ControlKind.Interact: return "상호작용";
                default: return "?";
            }
        }
    }

    // 한 플레이어의 조작 중 비율과 종류별 시간. 매 프레임 Tick (멈춘 동안은 dt 0이라 세지 않는다).
    public sealed class BusyMeter
    {
        private readonly float grace;
        private float sinceInput = float.MaxValue;
        private int lastKind = -1;
        private readonly double[] kindTime = new double[ControlLoadRules.KindCount];

        public double Total { get; private set; }
        public double Busy { get; private set; }

        public BusyMeter(float graceSeconds = ControlLoadRules.GraceSeconds) { grace = graceSeconds; }

        public float Ratio => Total <= 0.0 ? 0f : (float)(Busy / Total);

        // kind: 이번 프레임 입력의 종류 (입력이 없으면 null)
        public void Tick(float dt, ControlKind? kind)
        {
            if (dt <= 0f) return;
            if (kind.HasValue)
            {
                sinceInput = 0f;
                lastKind = (int)kind.Value;
            }
            else if (sinceInput < float.MaxValue)
            {
                sinceInput += dt;
            }
            Total += dt;
            if (sinceInput <= grace)
            {
                Busy += dt;
                if (lastKind >= 0) kindTime[lastKind] += dt;
            }
        }

        public double KindTime(ControlKind kind) => kindTime[(int)kind];

        // 조작 중 시간 가운데 가장 많이 한 한 가지의 몫 (0~1)
        public float Monotony(out ControlKind top)
        {
            top = ControlKind.Move;
            double best = -1;
            for (int i = 0; i < kindTime.Length; i++)
            {
                if (kindTime[i] <= best) continue;
                best = kindTime[i];
                top = (ControlKind)i;
            }
            return Busy <= 0.0 ? 0f : (float)(best / Busy);
        }

        public void Reset()
        {
            sinceInput = float.MaxValue;
            lastKind = -1;
            Total = Busy = 0.0;
            Array.Clear(kindTime, 0, kindTime.Length);
        }
    }

    // 조작 분담안별 조작 비율 어림 (2026-12-02). 사람의 실제 손놀림이 아니라 "구간마다 이 동작을 초당 몇 번, 몇 초씩"이라는 가정에서 나온 값이다.
    // 실제 값은 게임 결과 창의 "조작 비율" 줄(InputActivityTracker)로 친구와 해 보며 잰다.
    public enum PlayPhase { Traverse = 0, Combat, Puzzle }

    public sealed class ControlAction
    {
        public int Player;          // 0 = 아루(P1), 1 = 벨(P2)
        public ControlKind Kind;
        public float[] RatePerSecond; // PlayPhase마다 초당 횟수
        public float HoldSeconds;     // 한 번 하면 손이 묶이는 시간

        public ControlAction(int player, ControlKind kind, float hold, float traverse, float combat, float puzzle)
        {
            Player = player;
            Kind = kind;
            HoldSeconds = hold;
            RatePerSecond = new[] { traverse, combat, puzzle };
        }
    }

    public static class ControlLoadSim
    {
        // 방 하나를 도는 대표 순서 (초): 이동 → 전투 → 이동 → (퍼즐) …  스테이지 14~18방 중 전투 5+·퍼즐 2+ 비율을 대략 따른다.
        public struct Segment
        {
            public PlayPhase Phase;
            public float Seconds;
            public Segment(PlayPhase phase, float seconds) { Phase = phase; Seconds = seconds; }
        }

        public static readonly Segment[] TypicalLoop =
        {
            new Segment(PlayPhase.Traverse, 8f), new Segment(PlayPhase.Combat, 30f), new Segment(PlayPhase.Traverse, 6f), new Segment(PlayPhase.Combat, 25f),
            new Segment(PlayPhase.Traverse, 7f), new Segment(PlayPhase.Puzzle, 20f), new Segment(PlayPhase.Traverse, 5f), new Segment(PlayPhase.Combat, 35f),
        };

        public sealed class Result
        {
            public BusyMeter[] Players = { new BusyMeter(), new BusyMeter() };
            public float Ratio(int player) => Players[player].Ratio;
        }

        // 60fps로 loops번 돈다. 같은 seed면 같은 결과.
        public static Result Run(IList<ControlAction> scheme, int loops = 20, int seed = 12345)
        {
            const float dt = 1f / 60f;
            uint state = (uint)seed * 2654435761u + 1u; // 플랫폼마다 System.Random이 달라 직접 (xorshift) — Unity와 로컬 mono 결과가 같게
            var result = new Result();
            var holdLeft = new float[scheme.Count];
            for (int l = 0; l < loops; l++)
            {
                foreach (var seg in TypicalLoop)
                {
                    var phase = seg.Phase;
                    int frames = (int)(seg.Seconds / dt);
                    for (int f = 0; f < frames; f++)
                    {
                        ControlKind?[] frameKind = { null, null };
                        float[] newest = { float.MaxValue, float.MaxValue }; // 가장 최근에 시작한 동작을 이 프레임의 종류로 (먼저 적힌 동작이 늘 이기지 않게)
                        for (int i = 0; i < scheme.Count; i++)
                        {
                            var a = scheme[i];
                            if (holdLeft[i] > 0f) holdLeft[i] -= dt;
                            else if (Next01(ref state) < a.RatePerSecond[(int)phase] * dt) holdLeft[i] = a.HoldSeconds;
                            if (holdLeft[i] <= 0f) continue;
                            float elapsed = a.HoldSeconds - holdLeft[i];
                            if (elapsed < newest[a.Player])
                            {
                                newest[a.Player] = elapsed;
                                frameKind[a.Player] = a.Kind;
                            }
                        }
                        result.Players[0].Tick(dt, frameKind[0]);
                        result.Players[1].Tick(dt, frameKind[1]);
                    }
                }
            }
            return result;
        }

        private static double Next01(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return s / 4294967296.0;
        }

        // ---- 분담안 (가정 수치) ----
        // 마법진 한 번 = 판을 열고 보고 그리기까지 약 2.5초 (MagicCircleDesign 1~2단계 평균 가정).

        // 지금 (2026-12-02 develop): 아루 = 키보드 이동·점프·대쉬·순간이동, 벨 = 마우스 조준·평타·마법진.
        public static List<ControlAction> CurrentScheme() => new List<ControlAction>
        {
            new ControlAction(0, ControlKind.Move,        0.45f, 1.8f, 1.6f, 0.8f),
            new ControlAction(0, ControlKind.Jump,        0.25f, 0.9f, 0.5f, 0.4f),
            new ControlAction(0, ControlKind.Dash,        0.20f, 0.10f, 0.25f, 0.0f),
            new ControlAction(0, ControlKind.Teleport,    0.30f, 0.12f, 0.08f, 0.15f),
            new ControlAction(1, ControlKind.Aim,         0.35f, 0.15f, 1.4f, 0.35f),
            new ControlAction(1, ControlKind.BasicAttack, 0.15f, 0.05f, 1.2f, 0.10f),
            new ControlAction(1, ControlKind.Circle,      2.50f, 0.0f, 0.15f, 0.05f),
        };

        // 2026-12-02 사람 결정: 아루 = 이동 + 근접 베기 + 마우스 대시(온라인 호스트 마우스),
        // 벨 = 마우스 조준·마력탄 + 마법마다 W/A/S/D 패턴(기본·중급 4, 대마법 8, 극대마법 12) → 중급부터 한붓그리기.
        // 패턴 한 번 = 고르기 + 4~8키 약 1.8초(가정), 마법진 = 약 2.5초. 극대마법은 아직 마법이 없어 뺐다.
        public static List<ControlAction> DecidedScheme() => new List<ControlAction>
        {
            new ControlAction(0, ControlKind.Move,        0.45f, 1.8f, 1.6f, 0.8f),
            new ControlAction(0, ControlKind.Jump,        0.25f, 0.9f, 0.5f, 0.4f),
            new ControlAction(0, ControlKind.Dash,        0.20f, 0.15f, 0.35f, 0.0f),
            new ControlAction(0, ControlKind.Teleport,    0.30f, 0.12f, 0.08f, 0.20f),
            new ControlAction(0, ControlKind.Melee,       0.25f, 0.05f, 1.1f, 0.05f),
            new ControlAction(0, ControlKind.Aim,         0.30f, 0.20f, 0.8f, 0.10f), // 대시·베기 방향을 마우스로
            new ControlAction(1, ControlKind.Aim,         0.35f, 0.30f, 1.4f, 0.35f),
            new ControlAction(1, ControlKind.BasicAttack, 0.15f, 0.15f, 1.0f, 0.10f),
            new ControlAction(1, ControlKind.Pattern,     1.80f, 0.05f, 0.25f, 0.15f),
            new ControlAction(1, ControlKind.Circle,      2.50f, 0.0f, 0.08f, 0.03f),
        };

        // 2026-12-02 사람 결정: 벨 명상 — 마법을 쓰지 않을 때 고정 패턴 W→D→S→A 한 바퀴마다 마나 +1 (이단 점프 대신).
        // 한 바퀴 약 0.8초(가정). 이동 구간에 주로 하고, 전투 중에는 마나가 모자랄 때 가끔.
        public static List<ControlAction> WithMeditation(List<ControlAction> scheme)
        {
            scheme.Add(new ControlAction(1, ControlKind.Meditation, 0.80f, 0.60f, 0.10f, 0.35f));
            return scheme;
        }
    }
}
