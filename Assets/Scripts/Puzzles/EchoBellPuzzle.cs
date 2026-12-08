using System;
using System.Collections;
using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 퍼즐 방 "메아리 종" (2026-12-08 자동 개발 가안, 규칙 Chunks/EchoBellRules). 몹 없는 퍼즐 방.
    // - 종 넷: 낮은 종 둘(따뜻한 빛)은 아루 베기로만, 높은 종 둘(차가운 빛)은 벨 마법 탄으로만 울린다. 다른 쪽이 치면 "툭" 소리만.
    // - 방에 처음 들어오면 잠깐 뒤 가락을 한 번 들려준다 (종이 차례로 빛나며 음높이가 다른 소리). 오른쪽 끝 악보 돌을 치면 다시 들려준다.
    // - 같은 순서로 치면 맞은 종이 빛을 머금고, 틀리면 모두 붉게 깜빡이고 처음부터 (가락을 다시 들려줌). 다 맞히면 onSolved.
    // - 가락을 들려주는 동안 친 종은 무시한다. 그림은 원·마름모 자리 표시 (아트 BLOCKED).
    public class EchoBellPuzzle : MonoBehaviour
    {
        private const float BellHover = 1.1f;     // 서는 칸 바닥에서 종 가운데까지
        private const float FirstPlayDelay = 1.2f;
        private const float NoteGap = 0.55f;
        private const float WrongReplayDelay = 1.1f;

        private static readonly Color MeleeIdle = new Color(0.95f, 0.7f, 0.35f, 0.85f);
        private static readonly Color MagicIdle = new Color(0.45f, 0.7f, 1f, 0.85f);
        private static readonly Color RingFlash = new Color(1f, 1f, 0.85f);
        private static readonly Color WrongFlash = new Color(1f, 0.3f, 0.3f);
        private static readonly Color SolvedColor = new Color(1f, 0.88f, 0.4f);
        private static readonly Color MuralColor = new Color(0.55f, 0.5f, 0.6f);

        public static event Action Solved; // 한마디용
        public static event Action Missed; // 틀려서 처음부터 (한마디)

        private EchoSequence sequence;
        private readonly SpriteRenderer[] bells = new SpriteRenderer[EchoBellRules.BellCount];
        private readonly Vector3[] bellBase = new Vector3[EchoBellRules.BellCount];
        private readonly float[] flashUntil = new float[EchoBellRules.BellCount];
        private readonly Color[] flashColor = new Color[EchoBellRules.BellCount];
        private Action onSolved;
        private bool playing;
        private float lastThunk = -1f;

        // bellGround: 종 번호 순서로 종 아래 서는 칸 (월드). melody: 종 번호 순서. muralGround: 악보 돌 자리.
        public static EchoBellPuzzle Create(Transform parent, IList<Vector2> bellGround, IList<int> melody, Vector2 muralGround, bool solved, Action onSolved)
        {
            var go = new GameObject("EchoBellPuzzle");
            go.transform.SetParent(parent, false);
            var puzzle = go.AddComponent<EchoBellPuzzle>();
            puzzle.sequence = new EchoSequence(melody);
            puzzle.onSolved = onSolved;
            for (int bell = 0; bell < EchoBellRules.BellCount && bell < bellGround.Count; bell++)
                puzzle.MakeBell(bell, bellGround[bell]);
            puzzle.MakeMural(muralGround);
            if (solved)
            {
                puzzle.sequence.MarkSolved();
                puzzle.ShowSolved();
            }
            return puzzle;
        }

        private void MakeBell(int bell, Vector2 ground)
        {
            var go = new GameObject("EchoBell" + bell);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(ground.x, ground.y + BellHover, 0f);
            bellBase[bell] = go.transform.position;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.75f, 0.9f, 1f);
            var renderer = body.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateCircle();
            renderer.color = IdleColor(bell);
            renderer.sortingOrder = -2;
            bells[bell] = renderer;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 1.5f);
            var side = go.AddComponent<EchoBellSide>();
            side.Owner = this;
            side.Bell = bell;
        }

        private void MakeMural(Vector2 ground)
        {
            var go = new GameObject("EchoMural");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(ground.x, ground.y + 0.8f, 0f);
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.9f, 1.6f, 1f);
            var renderer = body.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateSquare();
            renderer.color = MuralColor;
            renderer.sortingOrder = -3;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 1.6f);
            var side = go.AddComponent<EchoBellSide>();
            side.Owner = this;
            side.Bell = -1; // 악보 돌
        }

        private static Color IdleColor(int bell) => EchoBellRules.Requires(bell) == CrystalHit.Melee ? MeleeIdle : MagicIdle;

        private void Start()
        {
            if (sequence != null && !sequence.Solved) StartCoroutine(PlayMelody(FirstPlayDelay));
        }

        private void OnDisable() => playing = false; // 방을 떠나 꺼지면 코루틴도 멈춘다 (다시 오면 새로 만든다)

        public void Touch(int bell, CrystalHit kind)
        {
            if (sequence == null || sequence.Solved || IBlameYou.Core.RunStats.Ended) return; // 결과 창 뒤 날아간 마법은 무시 (버그 점검 2026-12-09)
            if (bell < 0)
            {
                if (!playing) StartCoroutine(PlayMelody(0.2f)); // 악보 돌: 다시 듣기 (진행은 처음부터)
                return;
            }
            if (playing) return;
            var result = sequence.Ring(bell, kind);
            switch (result)
            {
                case EchoRing.Ignored:
                    if (Time.time - lastThunk > 0.15f)
                    {
                        lastThunk = Time.time;
                        GameAudio.PlaySfx("GateDeflect", 0.4f); // 이 종은 다른 사람이 쳐야 한다
                    }
                    break;
                case EchoRing.Advanced:
                    Ring(bell, RingFlash, 0.35f);
                    break;
                case EchoRing.Wrong:
                    Ring(bell, WrongFlash, 0.35f);
                    for (int i = 0; i < EchoBellRules.BellCount; i++) Flash(i, WrongFlash, 0.5f);
                    GameAudio.PlaySfx("Fizzle", 0.6f);
                    Missed?.Invoke();
                    StartCoroutine(PlayMelody(WrongReplayDelay));
                    break;
                case EchoRing.Solved:
                    Ring(bell, RingFlash, 0.35f);
                    ShowSolved();
                    GameAudio.PlaySfx("Switch_On", 0.8f);
                    GameAudio.PlaySfxDelayed("StarShard", 0.15f, 0.7f);
                    Solved?.Invoke();
                    onSolved?.Invoke();
                    break;
            }
        }

        private void Ring(int bell, Color color, float seconds)
        {
            Flash(bell, color, seconds);
            GameAudio.PlaySfxPitched("StarShard", EchoBellRules.Pitch[bell], 0.7f);
            EffectLibrary.PlayHit(EchoBellRules.Requires(bell) == CrystalHit.Magic ? Element.Water : Element.Neutral, bellBase[bell], 0.5f);
        }

        private void Flash(int bell, Color color, float seconds)
        {
            flashUntil[bell] = Time.time + seconds;
            flashColor[bell] = color;
        }

        private IEnumerator PlayMelody(float delay)
        {
            playing = true;
            sequence.Reset();
            yield return new WaitForSeconds(delay);
            for (int i = 0; i < sequence.Length && sequence != null && !sequence.Solved; i++)
            {
                Ring(sequence.NoteAt(i), RingFlash, NoteGap * 0.8f);
                yield return new WaitForSeconds(NoteGap);
            }
            playing = false;
        }

        private void ShowSolved()
        {
            StopAllCoroutines();
            playing = false;
            for (int i = 0; i < EchoBellRules.BellCount; i++)
                if (bells[i] != null) bells[i].color = SolvedColor;
        }

        private void Update()
        {
            float now = Time.time;
            bool solved = sequence != null && sequence.Solved;
            for (int i = 0; i < EchoBellRules.BellCount; i++)
            {
                var bell = bells[i];
                if (bell == null) continue;
                float sway = Mathf.Sin(now * 1.8f + i) * 0.08f;
                bell.transform.parent.position = bellBase[i] + new Vector3(0f, sway, 0f);
                bool flashing = now < flashUntil[i];
                bell.color = flashing ? flashColor[i] : solved ? SolvedColor : IdleColor(i);
                bell.transform.localScale = flashing ? new Vector3(0.9f, 1.05f, 1f) : new Vector3(0.75f, 0.9f, 1f);
            }
        }
    }
}
