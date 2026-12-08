using System;

namespace IBlameYou.Systems
{
    // 속성 반응 (2026-12-09 자동 개발 가안, DraftFeature.ElementReactions): 벨의 마법이 이미 걸린 상태이상과 만나면 한 번 더 터진다.
    //  · 증기 폭발: 젖은 적에게 불 마법 → 젖음을 날리고 추가 피해 (공격자 불 속성 데미지 × SteamRatio, 최소 MinSteamDamage)
    //  · 진흙 늪: 젖은 적에게 땅 마법 → 젖음을 날리고 반드시 경직 (+MudExtraStun초 더). 경직이 안 걸리는 보스는 그대로
    //  · 불씨 확산: 불타는 적에게 바람 마법 → 둘레 WildfireRadius 안 다른 적 WildfireMaxTargets마리에게 화상 한 겹
    // 반응은 맞힌 마법 한 번에 하나. 젖음·화상을 거는 확률 판정(StatusEffects)과 따로, 상태만 보고 정한다.
    public enum ElementReaction { None, Steam, Mud, Wildfire }

    public static class ElementReactionRule
    {
        public const float SteamRatio = 1.2f;
        public const float MinSteamDamage = 6f;
        public const float MudExtraStun = 0.8f;
        public const float WildfireRadius = 3f;
        public const int WildfireMaxTargets = 3;

        // enabled: 가안 켜짐 (DraftFeatures.On(DraftFeature.ElementReactions) — 이 어셈블리(Formula)는 판 생성 어셈블리를 모르므로 부르는 쪽이 넘긴다)
        public static ElementReaction For(Element attack, bool targetWet, bool targetBurning, bool enabled = true)
        {
            if (!enabled) return ElementReaction.None;
            if (targetWet && attack == Element.Fire) return ElementReaction.Steam;
            if (targetWet && attack == Element.Earth) return ElementReaction.Mud;
            if (targetBurning && attack == Element.Wind) return ElementReaction.Wildfire;
            return ElementReaction.None;
        }

        public static float SteamDamage(float attackerFireDamage) =>
            Math.Max(MinSteamDamage, (float.IsNaN(attackerFireDamage) ? 0f : attackerFireDamage) * SteamRatio);

        public static string Label(ElementReaction reaction)
        {
            switch (reaction)
            {
                case ElementReaction.Steam: return "증기 폭발!";
                case ElementReaction.Mud: return "진흙 늪!";
                case ElementReaction.Wildfire: return "불씨 확산!";
                default: return "";
            }
        }
    }
}
