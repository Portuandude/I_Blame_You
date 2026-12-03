using System;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 마나를 쓰는 주체. 플레이어 A와 B는 한 캐릭터의 마나를 공유한다 (기획서 0.1의 12번).
    public enum ManaUser
    {
        PlayerA,
        PlayerB,
        Other
    }

    public class ManaSystem : MonoBehaviour
    {
        [SerializeField] private float maxMana = 100f;
        [SerializeField] private float regenPerSecond = 5f;

        private float current;
        private readonly float[] spentByUser = new float[3];
        private readonly float[] wastedByUser = new float[3];

        public float Max => maxMana;

        // 레벨업 특성용 배율: 재생 속도, 소모량, 헛되이 날린 마나 중 돌려받는 비율.
        public float RegenMultiplier { get; set; } = 1f;
        // 마나 샘 방 (2026-11-24): 이 시각(Time.time)까지 재생 +ManaSpringRule.RegenBonus. RegenMultiplier(샘물 반지 등)에 더해진다 (중첩)
        public float SpringUntil { get; private set; } = -1f;
        public float SpringRemaining => ManaSpringRule.Remaining(Time.time, SpringUntil);
        public void StartSpring() => SpringUntil = Time.time + ManaSpringRule.RegenSeconds;
        public float CostMultiplier { get; set; } = 1f;
        // 장비 "마나 소모" 능력치 합 (옛 수식어용, 지금 주는 장비 없음) (+0.1 = 10% 더 듦). 끼고 빼며 더하고 빼므로 곱하는 CostMultiplier와 따로 둔다.
        public float EquipCostBonus { get; set; }
        // 실제로 곱하는 마나 소모 배율 (장비로 0.4 아래로는 내려가지 않음).
        public float TotalCostMultiplier => CostMultiplier * Mathf.Max(0.4f, 1f + EquipCostBonus);
        public float WastedRefundRatio { get; set; }
        public float Current => current;
        public bool Infinite { get; set; } // 개발자 모드 치트
        // 마나가 모자랄 때 (쓰는 사람, 마법값 전체)를 다른 것으로 대신 냈으면 true를 돌려준다 (유물 피의 계약: 절반만큼 체력). 없으면 그냥 실패.
        // 대신 냈으면 마나는 그대로 둔다.
        public Func<ManaUser, float, bool> ShortfallCover { get; set; }
        // ShortfallCover가 이 값(비용 배율 적용 뒤)을 지금 대신 낼 수 있는지 미리 본다 (내지는 않음). 없으면 대신 내는 것이 없다고 본다.
        public Func<float, bool> CanCover { get; set; }
        // 마나로든 대신 내는 것으로든 이 값을 낼 수 있는지 (amount는 비용 배율 적용 뒤)
        public bool CanAfford(float amount) => HasEnough(amount) || (ShortfallCover != null && CanCover != null && CanCover(amount));
        public event Action<float, float> ManaChanged;

        // (누가, 얼마나, 헛되이 날렸는지) — 결과 창 A/B 날린 마나용.
        public event Action<ManaUser, float, bool> ManaSpent;

        public float SpentBy(ManaUser user) => spentByUser[(int)user];
        public float WastedBy(ManaUser user) => wastedByUser[(int)user];

        private void Awake()
        {
            current = maxMana;
        }

        public void ConfigureMax(float value)
        {
            maxMana = value;
            current = maxMana;
        }

        private void Update()
        {
            if (current < maxMana && Time.deltaTime > 0f) // 멈춘 동안(일시정지·창) 같은 값으로 매 프레임 ManaChanged를 내지 않게 (기력과 같이, 버그 점검 2026-11-29)
            {
                SetCurrent(current + regenPerSecond * (RegenMultiplier + ManaSpringRule.Bonus(Time.time, SpringUntil)) * Time.deltaTime);
            }
        }

        // 최대 마나를 늘린다 (늘어난 만큼 현재 마나도 채운다).
        public void AddMax(float amount, bool fillCurrent = true)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount)) return; // 기력과 같게
            maxMana = Mathf.Max(1f, maxMana + amount); // 최대치가 0 이하면 재생이 영영 멈추던 것 (버그 점검 2026-11-25)
            SetCurrent(fillCurrent ? current + Mathf.Max(amount, 0f) : current); // fillCurrent false: 장비처럼 끼고 빼기를 반복해도 회복되지 않게
        }

        // 회복 구슬 등에서 마나를 채운다 (사용/낭비 기록에는 넣지 않는다).
        public void Restore(float amount)
        {
            if (amount > 0f) SetCurrent(current + amount);
        }

        public bool HasEnough(float amount) => Infinite || current >= amount;

        public bool TryConsume(float amount) => TryConsume(amount, ManaUser.Other);

        // 바로 전 TryConsume이 마나 대신 다른 것(피의 계약 체력)으로 냈는지. 그때 마법진이 실패해도 마나를 날린 게 아니다 (MarkWasted 안 함).
        public bool LastPaidByCover { get; private set; }

        public bool TryConsume(float amount, ManaUser user)
        {
            LastPaidByCover = false;
            if (float.IsNaN(amount)) return false; // NaN이 피의 계약 대체로 넘어가 값 없이 "냈다"가 되던 것 (기력과 같게)
            if (amount <= 0f) return true;
            amount *= TotalCostMultiplier;
            if (!HasEnough(amount))
            {
                if (ShortfallCover == null || !ShortfallCover(user, amount)) return false;
                // 마법값 전체를 대신 냈다 (있던 마나는 그대로, 2026-11-24 피의 계약)
                LastPaidByCover = true;
            }
            else if (!Infinite)
            {
                SetCurrent(current - amount);
            }
            spentByUser[(int)user] += amount;
            ManaSpent?.Invoke(user, amount, false);
            return true;
        }

        // 이미 쓴 마나가 미니게임 실패로 헛되이 날아갔음을 기록한다 (마나는 TryConsume에서 이미 빠졌다).
        // amount는 마법의 원래 값(TryConsume에 넘긴 값). 실제로 낸 값(비용 배율 적용)으로 기록해 결과 창에서 날린 마나가 쓴 마나보다 커지지 않게 한다.
        public void MarkWasted(ManaUser user, float amount)
        {
            if (!(amount > 0f)) return; // NaN·음수면 마나가 NaN이 되거나 날린 기록이 줄던 것
            amount *= TotalCostMultiplier;
            wastedByUser[(int)user] += amount;
            ManaSpent?.Invoke(user, amount, true);
            if (WastedRefundRatio > 0f && !Infinite) SetCurrent(current + amount * WastedRefundRatio);
        }

        private void SetCurrent(float value)
        {
            current = Mathf.Clamp(value, 0f, maxMana);
            ManaChanged?.Invoke(current, maxMana);
        }
    }
}
