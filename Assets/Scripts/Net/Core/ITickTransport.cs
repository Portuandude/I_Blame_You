namespace IBlameYou.Net
{
    // 스레드 없이 메인 스레드에서 돌려 줘야 하는 전송 (중계 서버 RelayTransport). NetSession이 매 프레임 TryReceive 전에 Tick을 부르고,
    // 호스트 화면 보내기(NetHostStreamer)가 보낸 뒤 Flush를 불러 같은 프레임에 내보낸다.
    public interface ITickTransport
    {
        // 받기·연결 사건을 처리하고 쌓인 조각을 보낸다
        void Tick();
        // 쌓인 조각만 보낸다 (받기는 하지 않음)
        void Flush();
        // 호스트 화면 보내기가 이만큼 밀리면 다음 화면을 건너뛴다 (TCP보다 느린 길은 작게)
        long BacklogLimit { get; }
    }
}
