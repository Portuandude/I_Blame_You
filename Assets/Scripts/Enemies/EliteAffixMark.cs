using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Enemies
{
    // 스테이지 3~5 정예 변이 (2026-12-07 가안, 규칙·수치 Chunks/EliteAffixRule). 스폰 직후 PlaytestBootstrap이 Attach로 붙인다.
    // 몸 색을 바꾸지 않는다 (피격 깜빡임·경직 그림이 색을 되돌리므로): 발밑에 성질 색 고리(단색 원)가 맥박치고, 처음 보일 때 머리 위에 이름 앞말이 뜬다.
    // 그림은 임시 (아트 규칙: 새 그림은 pixelfx 시안 → 사람 확인 뒤).
    public class EliteAffixMark : MonoBehaviour
    {
        private static readonly Color SwiftColor = new Color(0.45f, 0.95f, 1f);
        private static readonly Color ToughColor = new Color(0.75f, 0.7f, 0.6f);
        private static readonly Color FrenzyCalm = new Color(1f, 0.55f, 0.3f);
        private static readonly Color FrenzyHot = new Color(1f, 0.15f, 0.1f);
        private const float AuraAlpha = 0.45f;
        private const float PulseRate = 3f;
        private const float LabelDelay = 0.6f; // 등장 연출(바닥 소환 등) 뒤에 뜨게

        private EliteAffix affix;
        private CombatStats stats;
        private HealthSystem health;
        private Collider2D body;
        private SpriteRenderer aura;
        private bool frenzied;
        private float labelAt;
        private bool labelShown;

        public EliteAffix Affix => affix;
        public bool Frenzied => frenzied;

        public static event System.Action<EliteAffix> Frenzy; // 성난 정예가 달아올랐다 (한마디)

        public static EliteAffixMark Attach(EnemyController enemy, EliteAffix affix)
        {
            if (enemy == null || affix == EliteAffix.None) return null;
            if (enemy.GetComponent<EliteAffixMark>() != null) return null; // 두 번 붙이면 배율·체력이 겹쳐 곱해진다 (버그 점검 2026-12-07)
            var mark = enemy.gameObject.AddComponent<EliteAffixMark>();
            mark.Apply(affix);
            return mark;
        }

        private void Apply(EliteAffix value)
        {
            affix = value;
            stats = GetComponent<CombatStats>();
            health = GetComponent<HealthSystem>();
            body = GetComponent<Collider2D>();
            labelAt = Time.time + LabelDelay;

            switch (affix)
            {
                case EliteAffix.Swift:
                    if (stats != null)
                    {
                        stats.MoveSpeedMultiplier *= EliteAffixRule.SwiftMove;
                        stats.AttackSpeedMultiplier *= EliteAffixRule.SwiftAttackSpeed;
                    }
                    break;
                case EliteAffix.Tough:
                    if (health != null) health.SetValues(health.Max * EliteAffixRule.ToughHealth, health.Max * EliteAffixRule.ToughHealth);
                    if (stats != null) stats.MoveSpeedMultiplier *= EliteAffixRule.ToughMove;
                    var visual = transform.Find("Visual");
                    if (visual != null) visual.localScale *= EliteAffixRule.ToughVisualScale; // 조금 크게 (윤곽을 따르는 슬라임 몸 판정은 다음 그림부터 같이 커진다)
                    break;
                case EliteAffix.Frenzied:
                    if (health != null) health.HealthChanged += OnHealthChanged;
                    break;
            }

            BuildAura();
        }

        private void BuildAura()
        {
            var go = new GameObject("AffixAura");
            go.transform.SetParent(transform, false);
            float width = body != null ? Mathf.Max(body.bounds.size.x * 1.6f, 1f) : 1.4f; // 막 만든 몸이라 bounds가 비어 있을 수 있다
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localScale = new Vector3(width, width * 0.28f, 1f);
            aura = go.AddComponent<SpriteRenderer>();
            aura.sprite = SolidSpriteFactory.CreateCircle();
            aura.sortingOrder = 0; // 몸(1) 뒤
            aura.color = WithAlpha(BaseColor, AuraAlpha);
        }

        private Color BaseColor =>
            affix == EliteAffix.Swift ? SwiftColor : affix == EliteAffix.Tough ? ToughColor : frenzied ? FrenzyHot : FrenzyCalm;

        private void Update()
        {
            if (health != null && health.IsDead)
            {
                if (aura != null) aura.enabled = false;
                return;
            }

            if (!labelShown && Time.time >= labelAt)
            {
                labelShown = true;
                ShowLabel(EliteAffixRule.Prefix(affix) + " 정예", BaseColor);
            }

            if (aura == null) return;
            float rate = frenzied ? PulseRate * 2f : PulseRate;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * rate * Mathf.PI);
            aura.color = WithAlpha(BaseColor, AuraAlpha * pulse);
        }

        private void OnHealthChanged(float current, float max)
        {
            if (frenzied || !EliteAffixRule.Frenzies(current, max)) return;
            frenzied = true;
            if (stats != null)
            {
                stats.MoveSpeedMultiplier *= EliteAffixRule.FrenzyMove;
                stats.AttackSpeedMultiplier *= EliteAffixRule.FrenzyAttackSpeed;
                stats.DamageMultiplier *= EliteAffixRule.FrenzyDamage;
            }
            ShowLabel("성났다!", FrenzyHot);
            GameAudio.PlaySfx("EliteWarn", 0.5f, 0.05f);
            Frenzy?.Invoke(affix);
        }

        private void ShowLabel(string text, Color color)
        {
            Vector3 top = body != null ? new Vector3(body.bounds.center.x, body.bounds.max.y + 0.9f, 0f) : transform.position + Vector3.up * 1.8f;
            DamageNumbers.ShowText(top, text, color, 0.8f);
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private void OnDestroy()
        {
            if (health != null) health.HealthChanged -= OnHealthChanged;
        }
    }
}
