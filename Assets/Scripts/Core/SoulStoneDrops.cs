using IBlameYou.Enemies;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 영혼석이 보이게 (2026-11-24 사람 결정 D4·G2): 적을 쓰러뜨리면 그 적 머리 쪽에서 색 돌(흰 1·파랑 5·빨강 10·황금 50)이 톡 떠올라
    // 플레이어에게 빨려 온다. 연출만 한다 — 영혼석은 SkillHUD.OnEnemyKilled가 RunStats에 그대로 더한다 (같은 조건·같은 양을 여기서 다시 셈).
    // 그림은 반짝임(Effects/Sparkle)을 색만 바꿔 쓰는 임시 (정식 영혼석 그림은 아트 사람 확인 뒤).
    public static class SoulStoneDrops
    {
        private static readonly Vector3 TargetOffset = Vector3.up * 0.9f;
        private static PlayerMovement player;

        // 도메인 다시 불러오기를 끈 에디터에서 두 번 붙지 않게 먼저 뗀다 (Achievements와 같은 방식)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            player = null;
            EnemyController.Killed -= OnKilled;
            EnemyController.Killed += OnKilled;
        }

        private static void OnKilled(EnemyController enemy, float experience)
        {
            if (enemy == null || GameSession.FeatureTest) return; // 기능 테스트는 영혼석이 없다 (RunStats.AddHeartDust)
            if (enemy.GetComponent<BossSummon>() != null) return; // 보스가 되풀이해 소환하는 적은 영혼석 없음
            var rank = RunGold.RankOf(enemy);
            // 판이 끝난 뒤의 처치는 보스 몫만 (보스는 클리어와 같은 순간 — SkillHUD와 같은 규칙, 이벤트 순서와 상관없게 보스·중간보스는 늘 보인다)
            if (RunStats.Ended && rank != EnemyRank.Boss && rank != EnemyRank.MidBoss) return;
            int amount = HeartDustRule.ForKill(rank) * RunGold.Shares(enemy);
            var stones = SoulStoneRule.Split(amount);
            if (stones.Length == 0) return;

            if (player == null) player = Object.FindFirstObjectByType<PlayerMovement>();
            if (player == null) return;
            var frames = EffectLibrary.LoadRuntimeFrames("Effects/Sparkle");
            Vector3 head = HeadOf(enemy);
            for (int i = 0; i < stones.Length; i++)
            {
                var tier = stones[i];
                SoulStoneRule.Color(tier, out float r, out float g, out float b);
                // 머리 위로 톡: 여럿이면 좌우로 조금 벌어진다 (골드 동전보다 좁고 높게)
                float spread = stones.Length == 1 ? 0f : (i / (stones.Length - 1f) - 0.5f) * 2f;
                var pop = new Vector3(spread * 1.6f + Random.Range(-0.2f, 0.2f), 5f + Random.Range(0f, 1f), 0f);
                StarShardFx.Launch(head, player.transform, TargetOffset, frames, null, SoulStoneRule.Scale(tier), new Color(r, g, b, 1f), pop);
            }
        }

        // 적 머리 자리: 몸 충돌체 위쪽 끝, 없으면 몸 자리에서 조금 위
        private static Vector3 HeadOf(EnemyController enemy)
        {
            var body = enemy.GetComponent<Collider2D>();
            if (body != null && body.enabled) return new Vector3(body.bounds.center.x, body.bounds.max.y + 0.1f, 0f);
            return enemy.transform.position + Vector3.up * 1f;
        }
    }
}
