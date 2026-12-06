namespace IBlameYou.Player
{
    // 장비 도감 (2026-12-06 자동 개발, 가안): 한 번이라도 낀 장비를 비트 마스크(long)로 기억한다 (SaveData, 모드별, 캐릭터·슬롯 공용 — 유물 도감과 같다).
    // 장비 번호는 EquipmentId 순서 (0부터, 저장이 번호라 늘 뒤에 붙인다). 62종까지 담는다 — 넘으면 Has/With가 무시한다.
    // 사람 결정 C6 "수식어 대신 장비 종류를 늘린다"로 장비가 부위마다 10종이 되어, 모은 것을 도시 업적 창 "장비 도감" 쪽에서 본다.
    public static class GearCodex
    {
        public const int MaxGear = 62;

        public static bool Has(long mask, int id) => id >= 0 && id < MaxGear && (mask & (1L << id)) != 0;

        public static long With(long mask, int id) => id >= 0 && id < MaxGear ? mask | (1L << id) : mask;

        // 지금 장비 목록(EquipmentBook.All) 중 도감에 오른 수
        public static int Count(long mask)
        {
            int count = 0;
            foreach (var def in EquipmentBook.All) if (Has(mask, (int)def.Id)) count++;
            return count;
        }

        public static int Total => EquipmentBook.All.Count;

        public static int CountOfSlot(long mask, EquipSlot slot)
        {
            int count = 0;
            foreach (var def in EquipmentBook.All) if (def.Slot == slot && Has(mask, (int)def.Id)) count++;
            return count;
        }

        public static string SlotName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Robe: return "로브";
                case EquipSlot.Staff: return "지팡이";
                default: return "신발";
            }
        }

        // 도감 한 줄: 낀 적 있으면 "견습생 로브 · 방어력 +4", 없으면 "???" (능력치도 숨김 — 직접 찾아 끼는 재미)
        public const string UnseenLine = "???";

        public static string Line(long mask, EquipmentDef def)
        {
            if (def == null || !Has(mask, (int)def.Id)) return UnseenLine;
            var parts = new System.Collections.Generic.List<string>();
            foreach (var stat in def.Stats) parts.Add(EquipmentBook.Describe(stat));
            return parts.Count == 0 ? def.Name : $"{def.Name} · {string.Join(", ", parts)}";
        }

        // 부위 머리줄: "로브 3/8"
        public static string SlotHeader(long mask, EquipSlot slot) => $"{SlotName(slot)} {CountOfSlot(mask, slot)}/{EquipmentBook.OfSlot(slot).Count}";

        // 탭 글: "장비 도감 5/24"
        public static string Summary(long mask) => $"장비 도감 {Count(mask)}/{Total}";
    }
}
