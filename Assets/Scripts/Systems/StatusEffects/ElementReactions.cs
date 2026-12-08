using System;
using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 속성 반응 (2026-12-09 자동 개발 가안, 규칙·수치 Formula/ElementReactionRule, DraftFeature.ElementReactions).
    // 벨의 마법이 적을 맞힌 순간 (상태이상 확률 판정 전에) SpellCaster가 부른다. 이미 걸린 젖음·화상을 보고 증기 폭발·진흙 늪·불씨 확산 중 하나를 터뜨린다.
    // 그림은 기존 속성 타격 효과를 키워 쓴다 (새 그림 없음).
    public static class ElementReactions
    {
        private static readonly Color SteamColor = new Color(0.85f, 0.92f, 1f);
        private static readonly Color MudColor = new Color(0.62f, 0.46f, 0.3f);
        private static readonly Color WildfireColor = new Color(1f, 0.55f, 0.2f);
        private static readonly HashSet<HealthSystem> spreadScratch = new HashSet<HealthSystem>();

        // 반응이 터졌다 (업적·한마디)
        public static event Action<ElementReaction> Reacted;

        public static ElementReaction Trigger(HealthSystem target, Element element, CombatStats attacker)
        {
            if (target == null || target.IsDead || target.IsInvulnerable) return ElementReaction.None; // 무적(보스 연출 등)이면 반응도 없음 (리뷰 LOW)
            var effects = target.GetComponent<StatusEffects>();
            if (effects == null) return ElementReaction.None; // 상태이상이 한 번도 안 걸린 적
            var reaction = ElementReactionRule.For(element, effects.IsWet, effects.IsBurning, DraftFeatures.On(DraftFeature.ElementReactions));
            Vector3 at = target.transform.position + Vector3.up * 0.8f;
            switch (reaction)
            {
                case ElementReaction.Steam:
                    effects.ConsumeWet();
                    float fire = attacker != null ? attacker.Stats.ElementDamage(Element.Fire) * attacker.MagicDamageMultiplier : 0f;
                    float damage = ElementReactionRule.SteamDamage(fire);
                    target.TakeDamage(damage);
                    DamageNumbers.Show(at + Vector3.up * 0.4f, damage, false, DamageKind.Magic, Element.Fire);
                    EffectLibrary.PlayHit(Element.Water, at, 1.8f);
                    VfxPlayer.Dust(target.transform.position, 1.2f); // 김이 확 퍼지는 느낌
                    Announce(at, reaction, SteamColor);
                    break;
                case ElementReaction.Mud:
                    // 경직이 안 걸리는 대상(슈퍼아머 보스 등)은 반응 없음: 젖음도 그대로, 업적·한마디도 안 셈 (리뷰 MEDIUM)
                    if (!effects.ForceStun(StatusEffects.StunDuration + ElementReactionRule.MudExtraStun)) return ElementReaction.None;
                    effects.ConsumeWet();
                    EffectLibrary.PlayHit(Element.Earth, at, 1.6f);
                    Announce(at, reaction, MudColor);
                    break;
                case ElementReaction.Wildfire:
                    if (Spread(target, attacker) == 0) return ElementReaction.None; // 옮겨 붙을 적이 없으면 아무 일도 없다
                    EffectLibrary.PlayHit(Element.Fire, at, 1.6f);
                    Announce(at, reaction, WildfireColor);
                    break;
                default:
                    return ElementReaction.None;
            }
            GameAudio.PlaySfx("Hit_Fire", 0.45f);
            Reacted?.Invoke(reaction);
            return reaction;
        }

        private static int Spread(HealthSystem source, CombatStats attacker)
        {
            spreadScratch.Clear();
            int spread = 0;
            foreach (var col in Physics2D.OverlapCircleAll(source.transform.position, ElementReactionRule.WildfireRadius))
            {
                if (spread >= ElementReactionRule.WildfireMaxTargets) break;
                var other = col.GetComponentInParent<HealthSystem>();
                if (other == null || other == source || other.IsDead || !spreadScratch.Add(other)) continue;
                var otherEffects = other.GetComponent<StatusEffects>();
                if (otherEffects != null && otherEffects.IsBurning) continue; // 이미 타는 적은 건너뜀 (관통 바람이 화상 겹을 부풀리지 않게, 리뷰 LOW)
                if (other.GetComponent<IBlameYou.Enemies.EnemyController>() == null) continue; // 플레이어·상자 등은 빼고 적만
                if (!StatusEffects.TryApply(other, StatusDebuff.Burn, attacker, true)) continue;
                EffectLibrary.PlayHit(Element.Fire, other.transform.position + Vector3.up * 0.6f, 0.9f);
                spread++;
            }
            spreadScratch.Clear();
            return spread;
        }

        private static void Announce(Vector3 at, ElementReaction reaction, Color color) =>
            DamageNumbers.ShowText(at + Vector3.up * 1.4f, ElementReactionRule.Label(reaction), color, 1f);
    }
}
