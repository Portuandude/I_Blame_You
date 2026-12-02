using IBlameYou.Core;
using IBlameYou.Net;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // HUD를 온라인 친구 화면에도 (Net/NetGUI)

namespace IBlameYou.UI
{
    // P2가 휠로 고른 공격 스킬을 마우스 커서 옆에 작게 보여 준다 (RoleInput.MouseSpell, 우클릭하면 이 스킬의 마법진이 열림).
    // P2는 조준하느라 커서를 보고 있으니 커서 옆이 가장 잘 보인다. 2026-11-15 2인 점검: 숫자줄 대신 마우스만으로 스킬 고르기.
    public partial class SkillHUD
    {
        private GUIStyle mouseSpellStyle;
        private SpellDefinition mouseSpellShown;
        private GUIContent mouseSpellContent;
        private Vector2 mouseSpellSize;
        private int mouseSpellWaitShown = -1;
        private bool mouseSpellCircle;

        private void DrawMouseSpellTag()
        {
            if (Event.current.type != EventType.Repaint) return; // 글자만 그리므로 Layout·입력 이벤트에서는 할 일이 없다
            if (GameSession.DevMode || caster == null || control == null) return;
            if (caster.CircleOpen || control.Locked || health.IsDead || deathHandled || stageCleared) return;
            if (paused || traitWindowOpen || relicWindowOpen || equipCardOpen || villageOpen || choiceOpen) return; // 창 위에는 안 띄운다
            if (RoleInput.Focus == ControlFocus.A) return; // 기능 테스트 A만 조작 중이면 B 표시는 뺀다
            if (RoleInput.Dial.IsOpen) return; // 다이얼이 열리면 다이얼이 대신 보여 준다 (SkillHUD.SpellDial.cs)

            var spell = SpellBook.Get(RoleInput.MouseSpell, RoleInput.SelectedSlot(RoleInput.MouseSpell));
            if (spell == null) return;
            if (mouseSpellStyle == null)
                mouseSpellStyle = new GUIStyle(small) { wordWrap = false, fontStyle = FontStyle.Bold };

            Vector2 mouse = P2Input.mousePosition; // 온라인이면 친구 커서 자리
            var pos = new Vector2(mouse.x + 16f, Screen.height - mouse.y + 14f); // GUI 좌표는 위가 0
            // 빠른 마법(견습·숙련)은 재사용 대기를 0.1초 단위로, 대마법은 "마법진" 표시 (QuickCastRules, 2026-12-02)
            if (spell != mouseSpellShown) mouseSpellCircle = QuickCastRules.UsesCircle(SpellBook.CircleTier(spell)); // 단계 계산은 목록을 만들므로 바뀔 때만
            bool circle = mouseSpellCircle;
            float wait = circle ? 0f : caster.QuickCooldownLeft(spell.Element);
            int waitTenths = Mathf.CeilToInt(wait * 10f);
            if (spell != mouseSpellShown || waitTenths != mouseSpellWaitShown) // 고른 스킬·대기 숫자가 바뀔 때만 글자·크기를 다시 만든다 (늘 보이는 표시라 매 프레임 할당하던 것)
            {
                mouseSpellShown = spell;
                mouseSpellWaitShown = waitTenths;
                string text = circle ? $"우클릭 {spell.Name} (마법진)" : waitTenths > 0 ? $"{spell.Name} {waitTenths / 10f:0.0}초" : $"우클릭 {spell.Name}";
                mouseSpellContent = new GUIContent(text);
                mouseSpellSize = mouseSpellStyle.CalcSize(mouseSpellContent);
            }
            var content = mouseSpellContent;
            Vector2 size = mouseSpellSize;
            pos.x = Mathf.Min(pos.x, Screen.width - size.x - 4f);
            pos.y = Mathf.Min(pos.y, Screen.height - size.y - 4f);

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f); // 글자 뒤 그림자 (배경이 밝아도 읽히게)
            GUI.Label(new Rect(pos.x + 1f, pos.y + 1f, size.x, size.y), content, mouseSpellStyle);
            GUI.color = waitTenths > 0 ? new Color(0.6f, 0.6f, 0.65f) : ElementInfo.Color(spell.Element); // 대기 중이면 흐리게
            GUI.Label(new Rect(pos.x, pos.y, size.x, size.y), content, mouseSpellStyle);
            GUI.color = previous;
        }
    }
}
