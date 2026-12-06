namespace IBlameYou.Systems
{
    // 걸어 다니는 도시 광장 (Docs/CityDesign.md 2절, 2026-11-24 사람 결정 D1 "걸어 다니는 광장은 출시 전에 넣어 테스트", A2 순서 숲 → 광장).
    // 한 화면 반쯤 되는 평평한 방: 왼쪽 아카데미 · 가운데 수정 탑 · 업적 비석 · 오른쪽 끝 성문. 적·함정 없음.
    // 업적 비석 (2026-12-06): 앞에서 W → 도시 메뉴의 업적 창 (Core/Achievements). 번호는 왼쪽부터 순서라 성문이 3이 됐다 (저장하지 않는 값).
    // 건물 앞에서 W(↑) 톡 → 그 건물 창(CityMenu의 수정 탑·아카데미), 성문 앞 → 출발. 이 파일은 자리·범위만 정하는 순수 규칙 (Unity 없이 테스트).
    public enum CityPlazaSpot { None = -1, Academy = 0, Tower = 1, Monument = 2, Gate = 3 }

    public static class CityPlazaRule
    {
        public const int Cols = 48;          // 방 너비 (칸). 카메라(가로 약 21칸)로 두 화면 남짓
        public const int FloorTop = 4;       // 바닥 위 서는 칸의 y (0~3 줄이 땅)
        public const int WallWidth = 2;      // 양쪽 벽 두께 (칸)
        public const float ViewHeight = 14f; // 카메라 경계 높이 (유닛). 바닥이 화면 아래쪽에 오게
        public const float InteractHalfWidth = 1.4f; // 건물 가운데에서 이만큼 안이면 앞에 선 것 (마을 건물 2.4폭보다 조금 넓게)
        public const int SpotCount = 4;

        // 광장 왼쪽 아래 월드 자리. 스테이지 방 격자(0 이상)와 겹치지 않게 멀리 둔다 (출발 프레임에 새 판 플레이어가 광장 물체와 닿지 않게)
        public const float OriginX = -600f;
        public const float OriginY = -200f;

        // 건물 가운데 x (방 왼쪽 끝에서 칸)
        public static float SpotX(CityPlazaSpot spot)
        {
            switch (spot)
            {
                case CityPlazaSpot.Academy: return 10f;
                case CityPlazaSpot.Tower: return 24f;
                case CityPlazaSpot.Monument: return 35.5f;
                case CityPlazaSpot.Gate: return Cols - WallWidth - 3f;
                default: return -100f;
            }
        }

        public static string Name(CityPlazaSpot spot)
        {
            switch (spot)
            {
                case CityPlazaSpot.Academy: return "아카데미";
                case CityPlazaSpot.Tower: return "수정 탑";
                case CityPlazaSpot.Monument: return "업적 비석";
                case CityPlazaSpot.Gate: return "성문";
                default: return "";
            }
        }

        // 앞에 서면 머리 위에 뜨는 안내 (W 키 표시와 함께)
        public static string Prompt(CityPlazaSpot spot)
        {
            switch (spot)
            {
                case CityPlazaSpot.Academy: return "[W] 아카데미";
                case CityPlazaSpot.Tower: return "[W] 수정 탑";
                case CityPlazaSpot.Monument: return "[W] 업적";
                case CityPlazaSpot.Gate: return "[W] 출발";
                default: return "";
            }
        }

        // 서 있는 x(방 왼쪽 끝에서 칸)에서 앞에 있는 건물. 범위가 겹치지 않으므로 하나뿐이다.
        public static CityPlazaSpot SpotAt(float localX) => (CityPlazaSpot)HubRoomRule.SpotAt(localX, SpotXs(), InteractHalfWidth);

        // 건물 가운데 x 목록 (CityPlazaSpot 순서)
        public static float[] SpotXs()
        {
            var xs = new float[SpotCount];
            for (int i = 0; i < SpotCount; i++) xs[i] = SpotX((CityPlazaSpot)i);
            return xs;
        }

        // 들어올 때 서는 x: 판을 마치고 오면 수정 탑 옆에서 깨어나고(CityDesign 2절 "광장에서 깨어남"), 시작 화면·첫 방문은 왼쪽 벽 가까이에서 걸어 들어온다.
        // 어느 쪽이든 건물 범위 밖이라 들어오자마자 창이 열리지 않는다.
        public static float StartX(CityArrival arrival)
        {
            return arrival == CityArrival.AfterRun
                ? SpotX(CityPlazaSpot.Tower) - InteractHalfWidth - 1.6f
                : WallWidth + 2.5f;
        }

        // 화면 위 한 줄 안내
        public const string Hint = "A: 걸어서 건물 앞 W — 수정 탑·아카데미·업적 비석 · 오른쪽 성문에서 출발 · Esc 메뉴";
    }
}
