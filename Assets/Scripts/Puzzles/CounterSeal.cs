using System;
using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 퍼즐 방 "상성 금고" (2026-12-06, Docs/PuzzleRoomDesign.md 2절 5번). 몹 없는 퍼즐 방의 추리 퍼즐.
    // - 선반 위 금고 앞 봉인문(ElementGate.CreateCounter): 문양 둘(아래부터)은 "막는 속성". 그 속성을 이기는 B 마법으로만 한 단계씩 풀린다.
    //   보이는 속성과 같은 색 마법을 쏘면 튕겨 나간다 (색을 맞히는 보통 봉인문과 반대 — 추리 포인트).
    // - 벽화: 돌판 위 상성 고리 (물 → 불 → 무 → 바람 → 땅 → 물, 시계 방향, 작은 점 둘 = 화살). 문양 그림이 없는 땅·무는 색 원 (임시).
    // - 한 단계에서 틀린 속성 마법을 CounterPuzzleRules.HintAfterWrongFor(스테이지)번 맞히면 벽화에서 답 속성 문양이 숨 쉬듯 깜빡인다 (안내 문구 없음).
    // - 다 풀면 onOpened (ChunkStreamer가 금고 안 상자 자리에 유물 상자를 떨군다). 푼 단계는 ChunkStreamer가 기록해 다시 와도 이어진다.
    public class CounterSeal : MonoBehaviour
    {
        private const float SlabWidth = 3.6f;
        private const float SlabHeight = 3.6f;
        private const float SlabBase = 0.5f;
        private const float RingRadius = 1.15f;
        private const float IconSize = 0.55f;
        private const float HintPulse = 0.35f; // 깜빡일 때 커지는 비율
        private const float HintPeriod = 0.9f;

        private static readonly Color Stone = new Color(0.34f, 0.31f, 0.27f, 1f);
        private static readonly Color Line = new Color(0.66f, 0.6f, 0.5f, 1f);
        private static readonly Color Lit = new Color(1f, 0.86f, 0.45f, 1f);

        private readonly Dictionary<int, SpriteRenderer> ringIcons = new Dictionary<int, SpriteRenderer>(); // 속성(int) → 고리 문양
        private readonly List<SpriteRenderer> arrows = new List<SpriteRenderer>();
        private Element[] shown;
        private int step;
        private int wrong;
        private int hintElement = -1;
        private Vector3 hintBaseScale;
        private bool solved;
        private int hintAfterWrong = CounterPuzzleRules.HintAfterWrong; // 스테이지가 뒤일수록 늦게 (HintAfterWrongFor)
        private bool hinted; // 이 방에 들어와 있는 동안 힌트(벽화 깜빡임)를 봤는지

        public static event Action HintShown;    // 벽화 힌트가 깜빡이기 시작했다 (한마디)
        public static event Action<bool> Solved; // 상성 금고를 이 자리에서 다 열었다 (힌트를 봤는지, 업적)

        public static CounterSeal Create(Transform parent, Vector2 muralBottom, Vector2 gateBottom, float gateHeight, Element[] shownElements,
            bool alreadySolved, int startStep, Action<int> onStep, Action onOpened, int hintAfterWrong = CounterPuzzleRules.HintAfterWrong)
        {
            var go = new GameObject("CounterSeal");
            go.transform.SetParent(parent, false);
            var seal = go.AddComponent<CounterSeal>();
            seal.shown = shownElements;
            seal.step = startStep;
            seal.solved = alreadySolved;
            seal.hintAfterWrong = Mathf.Max(1, hintAfterWrong);
            seal.BuildMural(go.transform, muralBottom);

            var required = new Element[shownElements.Length];
            for (int i = 0; i < shownElements.Length; i++) required[i] = (Element)CounterPuzzleRules.Counter((int)shownElements[i]);

            ElementGate.CreateCounter(parent, gateBottom, gateHeight, shownElements, required, alreadySolved, () =>
            {
                seal.Solve();
                Solved?.Invoke(seal.hinted);
                onOpened?.Invoke();
            }, startStep, s =>
            {
                seal.step = s;
                seal.wrong = 0;
                seal.StopHint();
                onStep?.Invoke(s);
            }, seal.OnWrong);

            if (alreadySolved) seal.LightRing();
            return seal;
        }

        private void BuildMural(Transform parent, Vector2 bottom)
        {
            var mural = new GameObject("RingMural").transform;
            mural.SetParent(parent, false);
            mural.position = bottom;
            var center = new Vector2(0f, SlabBase + SlabHeight / 2f);
            TrapCommon.AddSprite(mural, "Slab", null, center, new Vector2(SlabWidth, SlabHeight), Stone, -3);
            TrapCommon.AddSprite(mural, "Frame", null, center, new Vector2(SlabWidth + 0.2f, SlabHeight + 0.2f), Line, -4);

            int n = CounterPuzzleRules.Ring.Length;
            for (int slot = 0; slot < n; slot++)
            {
                int element = CounterPuzzleRules.Ring[slot];
                var pos = center + Polar(CounterPuzzleRules.RingAngle(slot), RingRadius);
                var sprite = TrapCommon.Frame($"RuneSigil_{(Element)element}");
                var icon = TrapCommon.AddSprite(mural, $"Ring_{(Element)element}", sprite, pos, new Vector2(IconSize, IconSize),
                    ElementInfo.Color((Element)element), -1);
                if (sprite != null) icon.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
                else icon.sprite = SolidSpriteFactory.CreateCircle();
                ringIcons[element] = icon;

                // 화살: 이 문양에서 다음 문양 쪽으로 작은 점 → 큰 점 (이기는 쪽에서 지는 쪽으로)
                float a0 = CounterPuzzleRules.RingAngle(slot), a1 = CounterPuzzleRules.RingAngle(slot + 1);
                for (int d = 0; d < 2; d++)
                {
                    float t = 0.4f + 0.2f * d;
                    var dot = TrapCommon.AddSprite(mural, $"Arrow_{slot}_{d}", null, center + Polar(Mathf.Lerp(a0, a1, t), RingRadius),
                        new Vector2(0.09f + 0.06f * d, 0.09f + 0.06f * d), Line, -2);
                    dot.sprite = SolidSpriteFactory.CreateCircle();
                    arrows.Add(dot);
                }
            }
        }

        private static Vector2 Polar(float degrees, float radius)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * radius;
        }

        private void OnWrong(int atStep, Element element)
        {
            if (solved || atStep != step) return;
            wrong++;
            if (wrong >= hintAfterWrong && hintElement < 0 && step < shown.Length)
                StartHint(CounterPuzzleRules.Counter((int)shown[step]));
        }

        private void StartHint(int element)
        {
            if (!ringIcons.TryGetValue(element, out var icon) || icon == null) return;
            hintElement = element;
            hinted = true;
            HintShown?.Invoke();
            hintBaseScale = icon.transform.localScale;
        }

        private void StopHint()
        {
            if (hintElement >= 0 && ringIcons.TryGetValue(hintElement, out var icon) && icon != null) icon.transform.localScale = hintBaseScale;
            hintElement = -1;
        }

        private void Update()
        {
            if (hintElement < 0 || !ringIcons.TryGetValue(hintElement, out var icon) || icon == null) return;
            float pulse = 1f + HintPulse * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / HintPeriod));
            icon.transform.localScale = hintBaseScale * pulse;
        }

        private void Solve()
        {
            solved = true;
            StopHint();
            LightRing();
        }

        private void LightRing()
        {
            foreach (var dot in arrows) if (dot != null) dot.color = Lit;
        }
    }
}
