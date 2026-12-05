using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // 온라인 친구 화면에도 (Net/NetGUI)

namespace IBlameYou.UI
{
    // 벨 명상 표시 (2026-12-02, MeditationRules): 치는 동안 캐릭터 머리 위에 작은 W D S A 네 칸이 진행만큼 밝아지고,
    // 한 바퀴를 마치면 "+1 마나"가 잠깐 떠오른다. 마법 패턴이 열려 있으면 그쪽이 대신 보인다.
    public partial class SkillHUD
    {
        private GUIStyle meditationKeyStyle;

        private void DrawMeditation()
        {
            if (caster == null || caster.PatternOpen || caster.CircleOpen || Event.current.type != EventType.Repaint) return;
            var m = caster.Meditation;
            float now = Time.unscaledTime;
            float sinceInput = now - m.LastInputAt;
            float sinceCycle = now - m.LastCycleAt;
            bool active = sinceInput < MeditationRules.ResetAfterSeconds;
            if (!active && sinceCycle > 0.9f) return;
            if (meditationKeyStyle == null) meditationKeyStyle = new GUIStyle(labelCenter) { fontSize = 12, fontStyle = FontStyle.Bold };

            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(caster.transform.position + new Vector3(0f, 1.45f, 0f));
            var anchor = new Vector2(sp.x, Screen.height - sp.y);
            const float cell = 16f, gap = 3f;
            var seq = MeditationRules.Sequence;
            float width = seq.Length * cell + (seq.Length - 1) * gap;
            float left = anchor.x - width / 2f, top = anchor.y - cell;
            var previous = GUI.color;
            var mana = new Color(0.45f, 0.7f, 1f);

            if (active)
            {
                float alpha = Mathf.Clamp01((MeditationRules.ResetAfterSeconds - sinceInput) / 0.4f);
                for (int i = 0; i < seq.Length; i++)
                {
                    var rect = new Rect(left + i * (cell + gap), top, cell, cell);
                    bool done = i < m.Index;
                    GUI.color = done ? new Color(mana.r, mana.g, mana.b, 0.9f * alpha) : new Color(0.15f, 0.15f, 0.25f, 0.75f * alpha);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 1f, 1f, (done ? 0.6f : 1f) * alpha);
                    GUI.Label(rect, SpellPatternRules.Glyph(seq[i]), meditationKeyStyle);
                }
            }

            if (sinceCycle < 0.9f)
            {
                float t = sinceCycle / 0.9f;
                GUI.color = new Color(mana.r, mana.g, mana.b, 1f - t);
                GUI.Label(new Rect(anchor.x - 40f, top - 18f - t * 18f, 80f, 18f), "+1 마나", meditationKeyStyle);
            }
            GUI.color = previous;
        }
    }
}
