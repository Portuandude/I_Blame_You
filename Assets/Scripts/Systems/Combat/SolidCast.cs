using UnityEngine;

namespace IBlameYou.Systems
{
    // 투사체·조준선용 레이캐스트: 한쪽 발판(PlatformEffector2D, usedByEffector)은 막힌 곳으로 치지 않는다 (2026-12-02 투사체 추적 점검).
    // 예전에는 화살·마법이 발판 아랫면·옆면에 박혀 사라졌고, 높은 선반 위 궁수는 자기 발판이 시야를 가려 아래 플레이어를 쏘지 못했다.
    // 몸은 발판 위에 서지만 투사체는 발판을 지나간다 (마법 조준 SpellCaster.FirstWall과 같은 기준).
    public static class SolidCast
    {
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16]; // 메인 스레드에서만 쓰고 결과는 값으로 돌려준다

        // origin에서 direction으로 distance 안의 첫 단단한 충돌 (없으면 collider == null)
        public static RaycastHit2D Raycast(Vector2 origin, Vector2 direction, float distance, LayerMask mask)
        {
            int count = Physics2D.RaycastNonAlloc(origin, direction, Hits, distance, mask);
            RaycastHit2D best = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider == null || hit.collider.usedByEffector) continue;
                if (hit.distance < bestDistance)
                {
                    best = hit;
                    bestDistance = hit.distance;
                }
            }
            return best;
        }

        public static RaycastHit2D Linecast(Vector2 from, Vector2 to, LayerMask mask)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 1e-5f) return default;
            return Raycast(from, delta / length, length, mask);
        }
    }
}
