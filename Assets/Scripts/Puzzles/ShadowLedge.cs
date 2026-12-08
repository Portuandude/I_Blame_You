using System;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Puzzles
{
    // 숨은 발판 방의 높은 선반 위 (2026-12-08 가안): 플레이어가 선반 위에 서면 한 번 onReached (퍼즐을 푼 것으로 친다).
    // 선반 자체는 지형 발판이고, 이것은 그 위 서는 칸에 놓인 트리거일 뿐이다.
    public class ShadowLedge : MonoBehaviour
    {
        private Action onReached;
        private bool reached;

        // bottomLeft: 선반 위 서는 칸 왼쪽 아래 (월드), width: 칸 수.
        public static ShadowLedge Create(Transform parent, Vector2 bottomLeft, int width, bool alreadySolved, Action onReached)
        {
            var go = new GameObject("ShadowLedge");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bottomLeft.x + width / 2f, bottomLeft.y + 0.75f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(width, 1.5f);
            var ledge = go.AddComponent<ShadowLedge>();
            ledge.onReached = onReached;
            ledge.reached = alreadySolved;
            return ledge;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (reached || TrapCommon.PlayerFrom(other) == null) return;
            // 머리만 닿은 점프(발이 아직 선반 아래)는 치지 않는다: 발이 선반 윗면 근처 이상일 때만.
            if (other.bounds.min.y < transform.position.y - 0.75f - 0.15f) return;
            var health = other.GetComponentInParent<HealthSystem>();
            if (health != null && health.IsDead) return;
            reached = true;
            GameAudio.PlaySfx("GateOpen", 0.8f, 0f);
            onReached?.Invoke();
        }
    }
}
