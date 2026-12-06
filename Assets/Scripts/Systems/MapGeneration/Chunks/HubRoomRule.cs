namespace IBlameYou.Systems
{
    // 걷는 쉬는 방(도시 광장·쉼터)의 공통 규칙: 건물 가운데 x 목록에서 지금 서 있는 x 앞의 건물 번호를 찾는다.
    public static class HubRoomRule
    {
        // xs: 건물 가운데 x (방 왼쪽 끝에서 칸), halfWidth: 가운데에서 이만큼 안이면 앞에 선 것. 없으면 -1. 범위가 겹치면 앞 번호.
        public static int SpotAt(float localX, float[] xs, float halfWidth)
        {
            if (xs == null) return -1;
            for (int i = 0; i < xs.Length; i++)
            {
                float dx = localX - xs[i];
                if (dx >= -halfWidth && dx <= halfWidth) return i;
            }
            return -1;
        }
    }
}
