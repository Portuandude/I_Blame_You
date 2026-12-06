using System;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 바닥에 떨어지는 골드 동전 (2026-11-24 사람 결정 D4 "골드는 바닥에 드랍"):
    // 적 자리에서 부채꼴로 톡 튀어 → 중력으로 떨어져 바닥(Ground 층)에 닿으면 작게 한 번 튀고 → 잠깐 누워 있다가 → 플레이어에게 빨려 온다.
    // 줍는 조작은 없다 (지금처럼 저절로 모인다. 골드는 RunStats에 이미 더해졌고 닿을 때 HUD 숫자가 오른다).
    // 바닥을 못 찾으면 조금 떨어진 자리에서 멈춘다. 무슨 일이 있어도 MaxLifetime 안에 onArrive (HUD InFlight가 남지 않게).
    // 그림은 지금 동전 그림 그대로 (돈주머니·더미 그림은 아트 사람 확인 뒤).
    public class GoldCoinFx : MonoBehaviour
    {
        private const float Gravity = 26f;          // 유닛/초²
        private const float MaxFall = 14f;          // 바닥을 찾는 거리
        private const float NoFloorDrop = 1.2f;     // 바닥이 없을 때 멈추는 깊이
        private const float BounceRatio = 0.3f;     // 바닥에 닿을 때 한 번 튀는 세기
        private const float RestTime = 0.4f;        // 바닥에 누워 있는 시간
        private const float StartSpeed = 3f;
        private const float Accel = 32f;
        private const float ArriveDistance = 0.35f;
        public const float MaxLifetime = 2.6f;
        private const float MaxSideSpeed = 1.6f;    // 부채꼴 옆 속도 상한 (유닛/초)

        private enum Phase { Falling, Resting, Homing }

        private Transform target;
        private Vector3 targetOffset;
        private Action onArrive;
        private Vector3 velocity;
        private float floorY;
        private float age;
        private float restLeft = RestTime;
        private float speed = StartSpeed;
        private bool bounced;
        private bool arrived;
        private Phase phase = Phase.Falling;

        // 그림이 없거나 대상이 없으면 연출 없이 바로 onArrive.
        public static void Launch(Vector3 from, Transform target, Vector3 targetOffset, Sprite[] frames, Action onArrive, float scale, Vector3 pop)
        {
            if (frames == null || frames.Length == 0 || target == null)
            {
                onArrive?.Invoke();
                return;
            }

            var go = new GameObject("GoldCoin");
            go.transform.position = from;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            EffectLibrary.CreateVisual(go.transform, "Visual", frames, 16f, true, Color.clear, 0f, 8);
            var fx = go.AddComponent<GoldCoinFx>();
            fx.target = target;
            fx.targetOffset = targetOffset;
            fx.onArrive = onArrive;
            fx.velocity = new Vector3(Mathf.Clamp(pop.x, -MaxSideSpeed, MaxSideSpeed), pop.y, 0f); // 옆으로 멀리 가 벽에 박히거나 낭떠러지 위에 뜨지 않게 (바닥은 시작 자리에서 한 번만 잰다, 리뷰 LOW)
            fx.floorY = FindFloor(from);
        }

        // 바로 아래 바닥 윗면 (동전 그림 반쯤 위). 못 찾으면 조금 아래.
        private static float FindFloor(Vector3 from)
        {
            int ground = LayerMask.NameToLayer("Ground");
            int mask = ground >= 0 ? 1 << ground : Physics2D.DefaultRaycastLayers;
            bool startInside = Physics2D.queriesStartInColliders;
            Physics2D.queriesStartInColliders = false; // 적 몸이 벽·바닥에 붙어 있어도 그 안에서 맞지 않게
            var hit = Physics2D.Raycast(from, Vector2.down, MaxFall, mask);
            Physics2D.queriesStartInColliders = startInside;
            return hit.collider != null ? hit.point.y + 0.12f : from.y - NoFloorDrop;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (target == null || age >= MaxLifetime)
            {
                Arrive();
                return;
            }

            switch (phase)
            {
                case Phase.Falling:
                    velocity.y -= Gravity * dt;
                    var pos = transform.position + velocity * dt;
                    if (velocity.y < 0f && pos.y <= floorY)
                    {
                        pos.y = floorY;
                        if (!bounced && -velocity.y > 2f)
                        {
                            bounced = true;
                            velocity = new Vector3(velocity.x * 0.5f, -velocity.y * BounceRatio, 0f);
                        }
                        else
                        {
                            velocity = Vector3.zero;
                            phase = Phase.Resting;
                        }
                    }
                    transform.position = pos;
                    break;
                case Phase.Resting:
                    restLeft -= dt;
                    if (restLeft <= 0f) phase = Phase.Homing;
                    break;
                default:
                    Vector3 goal = target.position + targetOffset;
                    Vector3 toGoal = goal - transform.position;
                    speed += Accel * dt;
                    float step = speed * dt;
                    if (toGoal.magnitude <= Mathf.Max(ArriveDistance, step))
                    {
                        transform.position = goal;
                        Arrive();
                        return;
                    }
                    transform.position += toGoal.normalized * step;
                    break;
            }
        }

        private void Arrive()
        {
            if (arrived) return;
            arrived = true;
            var callback = onArrive;
            onArrive = null;
            Destroy(gameObject); // 먼저 예약: 받는 쪽이 예외를 내도 동전이 화면에 남아 돌지 않게 (지연 파괴라 아래는 그대로 돈다, 버그 점검 2026-12-06)
            callback?.Invoke();
            if (target != null) VfxPlayer.AimGlint(transform.position);
        }
    }
}
