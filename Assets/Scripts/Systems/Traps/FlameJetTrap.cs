using UnityEngine;

namespace IBlameYou.Systems
{
    // 바닥 분출구: 쉬다가 → 연기로 예고하고 → 불기둥을 뿜는다. 불기둥에 닿으면 불 속성 피해 + 화상 확률.
    // 예고 동안 불이 솟을 자리에 반투명 주황 기둥 윤곽이 깜빡이고 가까우면 "쉬익"(FlameHiss) 소리가 난다.
    // 불이 꺼지면 잔연기가 잠깐 피어오르고 분출구가 붉게 식는다 (끝났다는 신호, 피해 없음).
    // 물 마법이 지나가면 바로 꺼지고 잠깐 젖어 뿜지 않는다 (2026-12-08 가안, FlameJetDouseRule, 분출구가 파랗게 물듦).
    public class FlameJetTrap : MonoBehaviour
    {
        private const float IdleTime = 2.2f;
        private const float WarnTime = 0.7f;
        private const float BurnTime = 1.3f;
        private const float ColumnHeight = 3.2f;
        private const float TickInterval = 0.5f;
        private const float DamageMultiplier = 0.6f;
        private const float SoundRange = 12f;
        private const float AfterSmokeTime = 0.45f;
        private const float CoolTime = 0.8f;
        private static readonly Color VentFallbackColor = new Color(0.3f, 0.25f, 0.25f);
        private static readonly Color VentHotColor = new Color(1f, 0.45f, 0.2f);
        private static readonly Color VentSoakedColor = new Color(0.5f, 0.75f, 1f);

        private enum Phase { Idle, Warn, Burn }

        private Phase phase = Phase.Idle;
        private float timer;
        private float nextTick;
        private BoxCollider2D column;
        private SpriteRenderer flame;
        private SpriteRenderer smoke;
        private SpriteRenderer preview;
        private SpriteRenderer vent;
        private Color smokeColor;
        private Color ventColor; // 그림이면 흰색(원래 색), 그림이 없으면 단색
        private bool cooling;
        private float soakedUntil = -1f; // 물 마법으로 젖은 동안 (FlameJetDouseRule)
        public static event System.Action Doused; // 뿜던(예고하던) 불을 물 마법으로 껐다 (한마디)
        private bool wasSoaked;

        // position: 분출구가 놓인 바닥 칸의 아래 가운데 (월드). 분출구마다 시작 박자를 다르게 해서 동시에 뿜지 않게 한다.
        public static FlameJetTrap Create(Transform parent, Vector2 position, float phaseOffset)
        {
            var go = new GameObject("FlameJet");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var vent = TrapCommon.AddSprite(go.transform, "Vent", TrapCommon.Frame("FlameVent"), new Vector2(0f, 0.15f), new Vector2(1f, 0.3f),
                VentFallbackColor, 1);

            var trap = go.AddComponent<FlameJetTrap>();
            trap.vent = vent;
            trap.ventColor = vent.color;
            trap.column = go.AddComponent<BoxCollider2D>();
            trap.column.isTrigger = true;
            trap.column.size = new Vector2(0.8f, ColumnHeight);
            trap.column.offset = new Vector2(0f, ColumnHeight / 2f + 0.2f);
            trap.column.enabled = false;

            var flameFrames = TrapCommon.Frames("Flame");
            trap.flame = EffectLibrary.CreateVisual(go.transform, "Flame", flameFrames, 14f, true, new Color(1f, 0.5f, 0.15f, 0.85f), 1f, 3);
            trap.flame.transform.localPosition = new Vector3(0f, ColumnHeight / 2f + 0.2f, 0f);
            if (flameFrames == null) trap.flame.transform.localScale = new Vector3(0.8f, ColumnHeight, 1f);
            trap.flame.gameObject.SetActive(false);

            trap.smoke = EffectLibrary.CreateVisual(go.transform, "Smoke", TrapCommon.Frames("Smoke"), 10f, true,
                new Color(0.5f, 0.45f, 0.45f, 0.6f), 0.6f, 3);
            trap.smoke.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            trap.smoke.gameObject.SetActive(false);
            trap.smokeColor = trap.smoke.color;

            // 예고 기둥 윤곽: 불기둥과 같은 자리·크기의 반투명 주황 사각형
            trap.preview = TrapCommon.AddSprite(go.transform, "WarnColumn", null, new Vector2(0f, ColumnHeight / 2f + 0.2f),
                new Vector2(0.8f, ColumnHeight), new Color(1f, 0.55f, 0.15f, 0f), 2);
            trap.preview.gameObject.SetActive(false);

            // 물 마법을 받는 둘레 (불기둥보다 조금 넓게, 늘 켜짐)
            var douse = new GameObject("DouseZone");
            douse.transform.SetParent(go.transform, false);
            var douseBox = douse.AddComponent<BoxCollider2D>();
            douseBox.isTrigger = true;
            douseBox.size = new Vector2(1.2f, ColumnHeight + 0.4f);
            douseBox.offset = new Vector2(0f, ColumnHeight / 2f + 0.2f);
            douse.AddComponent<FlameJetDouseZone>().Trap = trap;

            trap.timer = IdleTime * Mathf.Repeat(phaseOffset, 1f);
            return trap;
        }

        private void Update()
        {
            timer += Time.deltaTime;
            switch (phase)
            {
                case Phase.Idle:
                    if (timer >= AfterSmokeTime && smoke.gameObject.activeSelf) smoke.gameObject.SetActive(false);
                    bool soaked = FlameJetDouseRule.Soaked(soakedUntil, Time.time);
                    if (soaked)
                    {
                        cooling = false;
                        vent.color = VentSoakedColor;
                        timer = FlameJetDouseRule.HeldIdleTimer(timer, IdleTime); // 젖은 동안은 쉬는 시간 절반에서 멈춤
                    }
                    else if (wasSoaked) vent.color = ventColor; // 말랐다
                    wasSoaked = soaked;
                    if (cooling)
                    {
                        vent.color = Color.Lerp(VentHotColor, ventColor, Mathf.Clamp01(timer / CoolTime));
                        if (timer >= CoolTime) cooling = false;
                    }
                    if (timer >= IdleTime) Enter(Phase.Warn);
                    break;
                case Phase.Warn:
                    // 끝으로 갈수록 진해지며 깜빡인다
                    float strength = Mathf.Lerp(0.12f, 0.32f, timer / WarnTime);
                    float blink = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? 1f : 0.55f;
                    preview.color = new Color(1f, 0.55f, 0.15f, strength * blink);
                    if (timer >= WarnTime) Enter(Phase.Burn);
                    break;
                case Phase.Burn:
                    if (timer >= BurnTime) Enter(Phase.Idle);
                    break;
            }
        }

        private void Enter(Phase next)
        {
            bool burnEnded = phase == Phase.Burn && next == Phase.Idle;
            phase = next;
            timer = 0f;
            // 불이 꺼진 직후에는 옅은 잔연기를 AfterSmokeTime 동안 남긴다
            smoke.gameObject.SetActive(next == Phase.Warn || burnEnded);
            smoke.color = burnEnded ? new Color(smokeColor.r, smokeColor.g, smokeColor.b, smokeColor.a * 0.6f) : smokeColor;
            cooling = burnEnded;
            if (!burnEnded) vent.color = ventColor;
            flame.gameObject.SetActive(next == Phase.Burn);
            preview.gameObject.SetActive(next == Phase.Warn);
            column.enabled = next == Phase.Burn;
            if (next == Phase.Warn && PlayerNear())
            {
                GameAudio.PlaySfx("FlameHiss", 0.6f);
                TrapTips.Show(TrapTip.FlameJet);
            }
            if (burnEnded) TrapHitFx.FlameOut(transform.position + new Vector3(0f, 0.3f, 0f)); // 연출: 남은 불씨
            if (next == Phase.Burn)
            {
                nextTick = 0f;
                TrapHitFx.FlameBurst(transform.position + new Vector3(0f, 0.3f, 0f)); // 연출: 솟는 순간 불똥
                if (PlayerNear()) GameAudio.PlaySfx("Cast_Fire", 0.6f);
            }
        }

        // 물 마법이 분출구 둘레를 지나감 (FlameJetDouseZone). 뿜거나 예고 중이면 바로 끄고, 젖은 시간을 처음부터 다시 잰다.
        public void Douse(Element element)
        {
            if (!FlameJetDouseRule.Douses(element == Element.Water)) return;
            bool wasLit = phase != Phase.Idle;
            bool wasBurning = phase == Phase.Burn; // 뿜다 꺼지면 Enter가 이미 불씨 연출을 낸다
            bool fresh = !FlameJetDouseRule.Soaked(soakedUntil, Time.time);
            soakedUntil = Time.time + FlameJetDouseRule.DouseSeconds;
            if (wasLit)
            {
                Doused?.Invoke();
                Enter(Phase.Idle);
                timer = AfterSmokeTime * 0.5f; // 잔연기(김)는 조금 남긴다
            }
            if (wasLit || fresh)
            {
                if (!wasBurning) TrapHitFx.FlameOut(transform.position + new Vector3(0f, 0.3f, 0f)); // 치익 하고 김
                if (PlayerNear()) GameAudio.PlaySfx("Fizzle", 0.6f, 0.08f);
            }
        }

        private bool PlayerNear()
        {
            var cam = Camera.main;
            return cam != null && Mathf.Abs(cam.transform.position.x - transform.position.x) < SoundRange;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (phase != Phase.Burn || Time.time < nextTick) return;
            var player = TrapCommon.PlayerFrom(other);
            if (player == null) return;

            var health = player.GetComponent<HealthSystem>();
            if (health == null || health.IsDead || health.IsInvulnerable) return;

            bool hit = TrapCommon.Strike(player, DamageKind.Magic, Element.Fire, DamageMultiplier) > 0f;
            nextTick = Time.time + TickInterval; // 피해도 다음 틱까지 기다린다 (매 물리 프레임 다시 굴려 회피가 사실상 없던 것, 버그 점검 2026-12-04)
            if (!hit) return; // 피했으면(회피 유물 등) 화상도 없음 (가시 덤불과 같게)
            StatusEffects.TryApply(player, StatusDebuff.Burn, TrapCommon.Source);
            TrapHitFx.FlameTouch(other.bounds.center); // 연출: 몸에서 불똥 + "치익"
        }
    }
}
