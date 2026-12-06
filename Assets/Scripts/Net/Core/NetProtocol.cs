namespace IBlameYou.Net
{
    // 호스트 방식 온라인 2인 (Docs/OnlinePlay.md): 호스트 컴퓨터가 게임 전체를 돌리고 P1(이동)을 맡는다.
    // 친구 컴퓨터(클라이언트)는 P2(공격) 입력을 보내고, 호스트가 보낸 그림·HUD·소리를 그대로 보여 준다.
    public static class NetProtocol
    {
        // 메시지 모양이 바뀌면 올린다. 다르면 접속을 거절한다 (두 사람이 같은 빌드를 써야 한다).
        public const ushort Version = 3; // 2: Ping/Pong (지연 표시·끊김 감지), 3: 친구 W/A/S/D·방향키 (벨 마법 패턴, 2026-12-02)
        public const int DefaultPort = 27777;
    }

    // 메시지 첫 바이트
    public enum MsgType : byte
    {
        Hello = 1,      // 클라이언트 → 호스트: 버전, 이름
        Welcome = 2,    // 호스트 → 클라이언트: 받아 줌/거절 + 이유
        P2Input = 3,    // 클라이언트 → 호스트: P2 마우스·키 상태
        Ping = 4,       // 호스트 → 클라이언트: 보낸 시각 + 잰 왕복 지연 (NetPing)
        Pong = 5,       // 클라이언트 → 호스트: 받은 Ping 시각 그대로
        Texture = 10,   // 호스트 → 클라이언트: 그림 한 장 (PNG)
        Sprite = 11,    // 호스트 → 클라이언트: 그림 안의 스프라이트 영역
        World = 12,     // 호스트 → 클라이언트: 카메라 + 바뀐 그림 조각들
        Hud = 13,       // 호스트 → 클라이언트: 한 프레임의 HUD 그리기 명령
        Audio = 14,     // 호스트 → 클라이언트: 효과음·배경음 사건
        ResetView = 15, // 호스트 → 클라이언트: 그림 표를 비우고 처음부터 (새 접속)
        Compressed = 20, // 안에 다른 메시지 하나가 deflate로 줄어 들어 있다 (NetCompression)
    }

    // 캐릭터 코드(2026-12-03)는 맨 끝에 붙인다: 코드를 안 보내는 예전 빌드의 인사도 읽히고 빈 코드로 본다
    public static class HelloMessage
    {
        public static byte[] Write(string name, string characterCode = "")
        {
            var w = new NetWriter(32);
            w.WriteByte((byte)MsgType.Hello);
            w.WriteUInt16(NetProtocol.Version);
            w.WriteString(name);
            w.WriteString(characterCode ?? "");
            return w.ToArray();
        }

        public static void Read(NetReader r, out ushort version, out string name) => Read(r, out version, out name, out _);

        public static void Read(NetReader r, out ushort version, out string name, out string characterCode)
        {
            version = r.ReadUInt16();
            name = r.ReadString();
            characterCode = r.AtEnd ? "" : r.ReadString() ?? "";
        }
    }

    // 받아 줄 때 두 사람이 쓸 캐릭터 코드를 맨 끝에 붙인다 (친구 캐릭터에 코드가 없으면 이 코드로 맞춘다)
    public static class WelcomeMessage
    {
        public static byte[] Write(bool accepted, string reason, string characterCode = "")
        {
            var w = new NetWriter(32);
            w.WriteByte((byte)MsgType.Welcome);
            w.WriteUInt16(NetProtocol.Version);
            w.WriteBool(accepted);
            w.WriteString(reason);
            w.WriteString(characterCode ?? "");
            return w.ToArray();
        }

        public static void Read(NetReader r, out ushort version, out bool accepted, out string reason) => Read(r, out version, out accepted, out reason, out _);

        public static void Read(NetReader r, out ushort version, out bool accepted, out string reason, out string characterCode)
        {
            version = r.ReadUInt16();
            accepted = r.ReadBool();
            reason = r.ReadString();
            characterCode = r.AtEnd ? "" : r.ReadString() ?? "";
        }
    }
}
