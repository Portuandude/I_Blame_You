using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // 패턴을 온라인 친구 화면에도 (Net/NetGUI)

namespace IBlameYou.UI
{
    // 벨(P2) 마법 W/A/S/D 패턴 입력 화면 (2026-12-02 사람 결정, SpellPatternRules).
    // 캐릭터 머리 위에 키 칸을 한 줄로 (12개면 두 줄): 친 칸은 속성 색으로 채워지고, 칠 칸은 금색 테두리로 통통 튄다.
    // 틀리면 줄 전체가 흔들리고 빨갛게 번쩍. 아래 막대 = 남은 시간. 게임은 멈추지 않는다.
    public partial class SkillHUD
    {
        private GUIStyle patternKeyStyle;
        private GUIStyle patternTitleStyle;
        private static readonly string[] PatternGlyphs = { "W", "A", "S", "D" };

        private void DrawSpellPattern()
        {
            if (caster == null || !caster.PatternOpen || Event.current.type != EventType.Repaint) return;
            var pattern = caster.Pattern;
            var spell = caster.PendingSpell;
            if (pattern.Keys.Length == 0 || spell == null) return;
            if (patternKeyStyle == null)
            {
                patternKeyStyle = new GUIStyle(labelCenter) { fontSize = 20, fontStyle = FontStyle.Bold };
                patternTitleStyle = new GUIStyle(labelCenter) { fontSize = 14, fontStyle = FontStyle.Bold };
            }

            int count = pattern.Keys.Length;
            int perRow = count > 8 ? 6 : count;
            int rows = (count + perRow - 1) / perRow;
            const float cell = 34f, gap = 6f;
            float rowWidth = perRow * cell + (perRow - 1) * gap;

            // 캐릭터 머리 위 (화면 밖이면 화면 안으로)
            var cam = Camera.main;
            Vector2 anchor = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
            if (cam != null && caster != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(caster.transform.position + new Vector3(0f, 1.6f, 0f));
                anchor = new Vector2(sp.x, Screen.height - sp.y);
            }
            float height = 26f + rows * (cell + gap) + 10f;
            float left = Mathf.Clamp(anchor.x - rowWidth / 2f, 8f, Screen.width - rowWidth - 8f);
            float top = Mathf.Clamp(anchor.y - height, 8f, Screen.height - height - 8f);

            float now = Time.unscaledTime;
            float sinceMiss = now - pattern.LastMistakeAt;
            float shake = sinceMiss < 0.25f ? Mathf.Sin(sinceMiss * 70f) * 6f * (1f - sinceMiss / 0.25f) : 0f;
            left += shake;

            var main = ElementInfo.Color(spell.Element);
            var previous = GUI.color;

            // 뒤판
            GUI.color = new Color(0.07f, 0.05f, 0.16f, 0.72f);
            GUI.DrawTexture(new Rect(left - 10f, top - 4f, rowWidth + 20f, height + 4f), Texture2D.whiteTexture);
            if (sinceMiss < 0.2f)
            {
                GUI.color = new Color(1f, 0.25f, 0.25f, 0.35f * (1f - sinceMiss / 0.2f));
                GUI.DrawTexture(new Rect(left - 10f, top - 4f, rowWidth + 20f, height + 4f), Texture2D.whiteTexture);
            }

            // 제목: 마법 이름 · 단계 · 틀린 수
            int rank = SpellBook.Rank(spell);
            string title = $"{spell.Name} · {SpellPatternRules.RankName(rank)}" + (pattern.Mistakes > 0 ? $" · 틀림 {pattern.Mistakes}/{SpellPatternRules.AllowedMistakes(count)}" : "");
            GUI.color = Color.Lerp(main, Color.white, 0.5f);
            GUI.Label(new Rect(left - 10f, top, rowWidth + 20f, 20f), title, patternTitleStyle);

            float y0 = top + 24f;
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, col = i % perRow;
                bool done = i < pattern.Index, current = i == pattern.Index;
                float bounce = current ? Mathf.Abs(Mathf.Sin(now * 9f)) * 3f : 0f;
                var rect = new Rect(left + col * (cell + gap), y0 + row * (cell + gap) - bounce, cell, cell);
                if (current)
                {
                    GUI.color = new Color(1f, 0.83f, 0.3f, 1f); // 금색 테두리
                    GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), Texture2D.whiteTexture);
                }
                GUI.color = done ? new Color(main.r, main.g, main.b, 0.85f) : new Color(0.2f, 0.18f, 0.3f, 0.95f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = done ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                GUI.Label(rect, PatternGlyphs[(int)pattern.Keys[i]], patternKeyStyle);
            }

            // 남은 시간 막대
            float frac = pattern.TimeLimit > 0f ? Mathf.Clamp01(pattern.TimeLeft / pattern.TimeLimit) : 0f;
            var bar = new Rect(left, y0 + rows * (cell + gap) + 1f, rowWidth, 5f);
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = frac < 0.3f ? new Color(1f, 0.45f, 0.3f) : main;
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, bar.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
