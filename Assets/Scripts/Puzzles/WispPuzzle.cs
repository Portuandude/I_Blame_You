using System;
using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 퍼즐 방 "떠도는 정령" (2026-12-07 가안, 규칙 Chunks/WispPuzzleRules, Docs/PuzzleRoomDesign.md 2절 6번). 몹 없는 퍼즐 방의 추리 퍼즐.
    // - 정령 셋: 높이가 다른 세 자리(바닥·가운데 발판·높은 발판)에서 서로 다른 길(세로 오르내림·가로 흔들림·원)을 따라 떠다닌다. 색 없음(희뿌연 흰빛).
    // - 벽화: 세 길 모양을 점으로 그리고 점마다 속성 색 — 정령이 그리는 길 모양을 벽화와 맞춰 속성을 알아낸다. 벽화 위 작은 빛이 길을 따라 돈다.
    // - 맞는 속성 마법: 그 정령이 속성 색으로 켜진다 (순서 없음). 틀린 속성: 켜진 정령이 모두 꺼진다 (연기 + 김 빠지는 소리). 무 속성은 "팅" 튕김만.
    // - 셋 다 켜면 onSolved (ChunkStreamer가 유물 상자를 떨군다). 풀다 만 진행은 저장하지 않는다.
    // 그림은 원·사각형 자리 표시 (아트 규칙 — 정식 그림은 pixelfx 시안 뒤). 안내 문구는 없다.
    public class WispPuzzle : MonoBehaviour
    {
        public struct WispSpec
        {
            public Vector2 Center; // 길 가운데 (월드)
            public Element Element;
            public WispPath Path;
        }

        private static readonly Color MuralStone = new Color(0.36f, 0.33f, 0.42f, 1f);
        private static readonly Color MuralLine = new Color(0.62f, 0.58f, 0.7f, 1f);
        private const float MuralWidth = 3.6f;
        private const float MuralHeight = 2.6f;
        private const float MuralBase = 0.9f;
        private const float MuralScale = 0.32f; // 실제 길 → 벽화 그림 크기
        private const int MuralDots = 10;

        private readonly List<WispSpirit> wisps = new List<WispSpirit>();
        private readonly List<(Transform runner, WispPath path, Vector3 center, float offset)> muralRunners = new List<(Transform, WispPath, Vector3, float)>();
        private Action onSolved;
        private bool solved;
        private float period = WispPuzzleRules.Period;
        private int lastResetFrame = -1;

        public static event Action Solved;  // 업적·한마디용 (다른 퍼즐처럼 방 기록으로도 센다)
        public static event Action Snuffed; // 틀린 속성으로 켜진 정령이 모두 꺼졌다 (한마디)

        public static WispPuzzle Create(Transform parent, IList<WispSpec> specs, Vector2 muralBottom, bool alreadySolved, Action onSolved, float period)
        {
            var go = new GameObject("WispPuzzle");
            go.transform.SetParent(parent, false);
            var puzzle = go.AddComponent<WispPuzzle>();
            puzzle.onSolved = onSolved;
            puzzle.solved = alreadySolved;
            puzzle.period = Mathf.Max(0.5f, period);
            puzzle.BuildMural(go.transform, muralBottom, specs);
            for (int i = 0; i < specs.Count; i++)
            {
                var wisp = WispSpirit.Create(go.transform, specs[i], puzzle, i);
                puzzle.wisps.Add(wisp);
                if (alreadySolved) wisp.SetLit(true, false);
            }
            return puzzle;
        }

        public float Period => period;

        // 벽화: 돌판 위에 세 길을 왼쪽부터 (정령 자리 순서와 섞이도록 길 모양 순서 Bob·Sway·Circle로) 점으로 그린다. 점 색 = 그 길 정령의 속성.
        private void BuildMural(Transform parent, Vector2 bottom, IList<WispSpec> specs)
        {
            var mural = new GameObject("WispMural").transform;
            mural.SetParent(parent, false);
            mural.position = bottom;
            TrapCommon.AddSprite(mural, "Slab", null, new Vector2(0f, MuralBase + MuralHeight / 2f), new Vector2(MuralWidth, MuralHeight), MuralStone, -3);
            TrapCommon.AddSprite(mural, "Frame", null, new Vector2(0f, MuralBase + MuralHeight / 2f),
                new Vector2(MuralWidth + 0.2f, MuralHeight + 0.2f), MuralLine, -4);

            var ordered = new List<WispSpec>(specs);
            ordered.Sort((a, b) => a.Path.CompareTo(b.Path));
            var circle = SolidSpriteFactory.CreateCircle();
            for (int k = 0; k < ordered.Count; k++)
            {
                var spec = ordered[k];
                var color = ElementInfo.Color(spec.Element);
                var center = new Vector3((k - (ordered.Count - 1) / 2f) * 1.15f, MuralBase + MuralHeight / 2f, 0f);
                for (int d = 0; d < MuralDots; d++)
                {
                    var (dx, dy) = WispPuzzleRules.PathDot(spec.Path, d, MuralDots);
                    var dot = TrapCommon.AddSprite(mural, $"Dot_{k}", null, new Vector2(center.x + dx * MuralScale, center.y + dy * MuralScale),
                        new Vector2(0.1f, 0.1f), color, -2);
                    dot.sprite = circle;
                }
                var runner = TrapCommon.AddSprite(mural, $"Runner_{k}", null, center, new Vector2(0.17f, 0.17f), Color.white, -1);
                runner.sprite = circle;
                muralRunners.Add((runner.transform, spec.Path, center, WispSpirit.PhaseOffsetFor(specs.IndexOf(spec))));
            }
        }

        private void Update()
        {
            foreach (var (runner, path, center, offset) in muralRunners)
            {
                if (runner == null) continue;
                var (dx, dy) = WispPuzzleRules.Offset(path, Mathf.Repeat(Time.time / period + offset, 1f)); // 정령과 같은 박자
                runner.localPosition = center + new Vector3(dx * MuralScale, dy * MuralScale, 0f);
            }
        }

        // 정령이 마법을 받았다.
        internal void Receive(WispSpirit wisp, Element element)
        {
            if (solved) return;
            switch (WispPuzzleRules.React((int)element, true, (int)wisp.Element, wisp.Lit))
            {
                case WispReaction.Ignore:
                    if (!wisp.Lit) wisp.Deflect();
                    return;
                case WispReaction.ResetAll:
                    if (Time.frameCount == lastResetFrame) return; // 다발 사격이 한 프레임에 여러 번 틀려도 한 번만
                    lastResetFrame = Time.frameCount;
                    bool anyLit = false;
                    foreach (var w in wisps)
                    {
                        if (w.Lit) anyLit = true;
                        if (w.Lit || w == wisp) w.Snuff();
                    }
                    GameAudio.PlaySfx("Fizzle", 0.8f);
                    if (anyLit) Snuffed?.Invoke(); // 켜 둔 것을 잃었을 때만 (처음부터 틀린 것은 한마디 거리가 아님)
                    return;
            }

            wisp.SetLit(true, true);
            lastResetFrame = -1;
            foreach (var w in wisps) if (!w.Lit) return;

            solved = true;
            foreach (var w in wisps) EffectLibrary.PlayHit(w.Element, w.transform.position, 1.8f);
            GameAudio.PlaySfx("GateOpen", 0.9f, 0f);
            Solved?.Invoke();
            onSolved?.Invoke();
        }
    }

    // 정령 하나: 길을 따라 떠다니는 작은 빛 (트리거라 몸이 지나간다 — Projectile이 트리거의 IElementReceiver를 부른다).
    public class WispSpirit : MonoBehaviour, IElementReceiver
    {
        private static readonly Color Pale = new Color(0.92f, 0.94f, 1f, 0.75f);
        private const float DeflectCooldown = 0.4f;

        private WispPuzzle puzzle;
        private WispPuzzle.WispSpec spec;
        private Rigidbody2D body;
        private float phaseOffset;
        private SpriteRenderer core;
        private SpriteRenderer glow;
        private float nextDeflectTime;
        private float flashUntil;

        public Element Element => spec.Element;

        internal static float PhaseOffsetFor(int index) => Mathf.Max(0, index) * 0.37f;
        public bool Lit { get; private set; }

        internal static WispSpirit Create(Transform parent, WispPuzzle.WispSpec spec, WispPuzzle puzzle, int index)
        {
            var go = new GameObject($"Wisp_{index}");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.Center;
            var body = go.AddComponent<Rigidbody2D>(); // 움직이는 트리거: 물리 조회가 지금 자리를 보도록
            body.bodyType = RigidbodyType2D.Kinematic;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(WispPuzzleRules.HitSize, WispPuzzleRules.HitSize);

            var wisp = go.AddComponent<WispSpirit>();
            wisp.body = body;
            wisp.puzzle = puzzle;
            wisp.spec = spec;
            wisp.phaseOffset = PhaseOffsetFor(index); // 셋이 같은 박자로 움직이지 않게
            var circle = SolidSpriteFactory.CreateCircle();
            wisp.glow = TrapCommon.AddSprite(go.transform, "Glow", null, Vector2.zero, new Vector2(0.9f, 0.9f), new Color(1f, 1f, 1f, 0.25f), 3);
            wisp.glow.sprite = circle;
            wisp.core = TrapCommon.AddSprite(go.transform, "Core", null, Vector2.zero, new Vector2(0.45f, 0.45f), Pale, 4);
            wisp.core.sprite = circle;
            wisp.ApplyLook();
            return wisp;
        }

        public void ReceiveElement(Element element) => puzzle.Receive(this, element);

        public void SetLit(bool lit, bool withFx)
        {
            Lit = lit;
            ApplyLook();
            if (!withFx || !lit) return;
            EffectLibrary.PlayHit(Element, transform.position, 1.3f);
            GameAudio.PlaySfx($"Hit_{Element}", 0.6f);
            GameAudio.PlaySfx("Switch_On", 0.8f, 0f);
        }

        public void Snuff()
        {
            Lit = false;
            ApplyLook();
            EffectLibrary.PlayOneShot(transform.position + Vector3.up * 0.2f, TrapCommon.Frames("Smoke"), 12f, new Color(0.7f, 0.7f, 0.75f, 0.7f), 0.6f);
        }

        public void Deflect()
        {
            if (Time.time < nextDeflectTime) return;
            nextDeflectTime = Time.time + DeflectCooldown;
            ElementGateFx.Deflected(transform.position);
            flashUntil = Time.time + 0.15f;
        }

        private void ApplyLook()
        {
            if (core == null) return;
            var color = ElementInfo.Color(spec.Element);
            core.color = Lit ? color : Pale;
            glow.color = Lit ? new Color(color.r, color.g, color.b, 0.45f) : new Color(1f, 1f, 1f, 0.2f);
        }

        private void FixedUpdate()
        {
            // 켜져도 계속 떠다닌다 (어느 길이 어느 정령인지 계속 보이게)
            float phase = Mathf.Repeat(Time.time / puzzle.Period + phaseOffset, 1f);
            var (dx, dy) = WispPuzzleRules.Offset(spec.Path, phase);
            if (body != null && puzzle != null) body.MovePosition(spec.Center + new Vector2(dx, dy));
        }

        private void Update()
        {
            if (core == null) return;
            float pulse = 1f + (Lit ? 0.08f : 0.15f) * Mathf.Sin(Time.time * (Lit ? 9f : 3f));
            glow.transform.localScale = new Vector3(0.9f * pulse, 0.9f * pulse, 1f);
            if (Time.time < flashUntil) core.color = Color.white;
            else ApplyLook();
        }
    }
}
