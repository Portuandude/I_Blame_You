using System;
using UnityEngine;

namespace IBlameYou.Net
{
    // 온라인 2인 연결 하나를 들고 있는다 (Docs/OnlinePlay.md).
    //   호스트: 게임 전체를 돌리고 P1(이동)을 맡는다. 친구가 들어오면 P2 입력은 친구 컴퓨터에서 받는다 (P2Input).
    //           매 프레임 그림·HUD·소리를 친구에게 보낸다 (NetHostStreamer).
    //   클라이언트(친구): 게임을 돌리지 않는다. P2 입력을 보내고, 받은 것을 그대로 그린다 (NetClientView).
    // 다른 스크립트보다 먼저 돌아서(실행 순서 -1000) 이번 프레임의 P2 입력을 먼저 맞춰 둔다.
    [DefaultExecutionOrder(-1000)]
    public class NetSession : MonoBehaviour
    {
        public enum Mode { Offline, Hosting, Joining, Client }

        private static NetSession instance;
        private static readonly P2InputTracker tracker = new P2InputTracker();
        private static readonly P2InputState scratchInput = new P2InputState();
        private readonly PingTracker ping = new PingTracker(); // 지연 재기·응답 없는 연결 끊기 (Net/Core/NetPing)
        private readonly TrafficMeter traffic = new TrafficMeter(); // 초당 보낸·받은 양 (Net/Core/TrafficMeter)
        private readonly ReconnectPlan reconnect = new ReconnectPlan(); // 친구: 판 도중 끊기면 같은 호스트에 다시 붙기 (Net/Core/ReconnectPlan)
        private string joinAddress = "";
        private int joinPort;
        private string joinCode; // 친구: 초대 코드로 참가 중이면 그 코드 (주소로 참가하면 null)
        private string hostCode; // 호스트: 중계 서버 초대 코드 (주소·포트로 열었으면 null)
        private bool relayPreparing; // 호스트: 초대 코드를 받는 중
        private int attemptGen; // 끊거나 새로 열 때마다 +1: 기다리던 중계 서버 응답이 늦게 와도 지난 시도는 버린다
        private GUIStyle reconnectStyle;

        private ITransport transport;
        private Mode mode;
        private bool peerReady; // 호스트: 친구가 Hello를 보내고 받아들여짐
        private int helloCharacter = -1; // 친구: 인사를 보낼 때 고른 캐릭터 (환영의 코드는 이 캐릭터에만 맞춘다)
        private string status = "";
        private string peerName = "";
        private bool previousRunInBackground;
        private bool holdingBackground; // runInBackground를 켜 둔 동안 (다시 붙기 사이에도 유지)
        private bool clientViewKept; // 친구: 끊긴 뒤 다시 붙는 동안 마지막 화면을 그대로 둔다 (시작 화면으로 나가지 않음)
        private float joinStartedAt;
        private const float JoinTimeout = 15f; // 연결 시작부터 호스트 대답(Welcome)까지 (TCP 연결 8초 포함)
        private const float RelayJoinTimeout = 25f; // 초대 코드: 서비스 로그인·코드 찾기·중계 연결까지 포함
        // 호스트: TCP로 붙고 이 안에 맞는 Hello가 없으면 내보낸다 (버전이 다르거나 엉뚱한 프로그램이 자리를 계속 차지하지 않게, 2026-11-22)
        private const float HelloTimeout = 10f;
        private float peerConnectedAt;

        public static Mode CurrentMode => instance != null ? instance.mode : Mode.Offline;
        public static bool IsHost => CurrentMode == Mode.Hosting;
        public static bool IsClient => CurrentMode == Mode.Client;
        public static bool IsJoining => CurrentMode == Mode.Joining;

        // 호스트이고 친구가 들어와 있다: P2 입력은 친구 것, 그림을 보낸다.
        public static bool RemoteP2Active => instance != null && instance.mode == Mode.Hosting && instance.peerReady && instance.transport != null && instance.transport.IsConnected;

        public static P2InputTracker Tracker => tracker;
        public static ITransport Transport => instance != null ? instance.transport : null;
        public static string Status => instance != null ? instance.status : "";
        public static string PeerName => instance != null ? instance.peerName : "";
        public static int Port { get; private set; } = NetProtocol.DefaultPort;
        // 호스트가 중계 서버로 열었을 때 친구에게 알려 줄 초대 코드 (아니면 null)
        public static string HostInviteCode => instance != null && instance.mode == Mode.Hosting ? instance.hostCode : null;
        // 호스트: 초대 코드를 받는 중 (방은 열기 시작했지만 아직 친구가 들어올 수 없다)
        public static bool RelayPreparing => instance != null && instance.mode == Mode.Hosting && instance.relayPreparing;
        // 친구를 기다리는 곳 한 줄: "초대 코드 K7Q2MX" 또는 "포트 27777"
        public static string WaitingWhere => HostInviteCode != null ? $"초대 코드 {HostInviteCode}" : $"포트 {Port}";

        // 친구: 호스트와 끊겨 같은 주소에 다시 붙으려는 중 (기다리거나 시도 중)
        public static bool Reconnecting => instance != null && instance.reconnect.InProgress && instance.mode != Mode.Client;
        // 상태 줄용 " · ↑120KB/s ↓3KB/s" (연결돼 있을 때만, 아니면 빈 문자열)
        public static string TrafficText()
        {
            if (instance == null || instance.transport == null || !instance.transport.IsConnected) return "";
            var t = instance.traffic;
            return $" · ↑{TrafficMeter.Format(t.SentPerSecond)} ↓{TrafficMeter.Format(t.ReceivedPerSecond)}";
        }

        public static int ReconnectAttempt => instance != null ? instance.reconnect.Attempt : 0;

        // 왕복 지연 (밀리초, 아직 모르면 -1). 호스트는 직접 재고, 친구는 호스트가 잰 값을 받는다.
        public static int RttMs => instance != null && (instance.peerReady || instance.mode == Mode.Client) ? instance.ping.RttMs : -1;
        // 상대에게서 마지막으로 무엇이든 받은 뒤 지난 초
        public static float PeerSilentSeconds => instance != null && (instance.peerReady || instance.mode == Mode.Client) ? instance.ping.SilentFor(Time.unscaledTime) : 0f;

        // 클라이언트: 호스트가 받아 줌 / 연결이 끝남 (PlaytestBootstrap이 시작 화면을 감추고 되살린다)
        public static event Action ClientStarted;
        public static event Action<string> ClientEnded;
        // 호스트: 친구가 들어옴 (그림 표를 처음부터 다시 보낸다)
        public static event Action PeerJoined;
        public static event Action PeerLeft;

        private static NetSession Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("NetSession");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<NetSession>();
            go.AddComponent<NetHostStreamer>();
            go.AddComponent<NetPeerLossPause>(); // 판 도중 친구가 끊기면 호스트를 일시정지
            return instance;
        }

        public static void StartHost(int port)
        {
            var s = Ensure();
            s.reconnect.Forget();
            s.Shutdown(null);
            try
            {
                var tcp = TcpTransport.Host(port);
                s.transport = tcp;
                Port = tcp.ListenPort;
            }
            catch (Exception ex)
            {
                s.status = "호스트를 열지 못했어요: " + ex.Message;
                return;
            }
            s.mode = Mode.Hosting;
            s.KeepRunningInBackground();
            s.status = $"친구를 기다리는 중 (포트 {Port})";
        }

        // 호스트: 중계 서버(Unity Relay)에 방을 열고 초대 코드를 받는다. 포트 열기·가상 LAN이 필요 없다.
        public static void StartRelayHost()
        {
            var s = Ensure();
            s.reconnect.Forget();
            s.Shutdown(null);
            s.mode = Mode.Hosting;
            s.relayPreparing = true;
            s.KeepRunningInBackground(); // 코드를 메신저에 붙여 넣으러 창을 바꿔도 중계 서버 연결이 살아 있게 (먼저 켠다)
            s.status = "초대 코드를 받는 중...";
            s.RunRelayHost(s.attemptGen);
        }

        private async void RunRelayHost(int gen)
        {
            RelayInvite.HostTicket ticket;
            try
            {
                ticket = await RelayInvite.CreateAsync();
            }
            catch (Exception ex)
            {
                if (this == null || gen != attemptGen) return;
                Shutdown("초대 코드를 받지 못했어요: " + RelayInvite.Explain(ex));
                return;
            }
            if (this == null || gen != attemptGen) return; // 그사이 방을 닫았거나 다른 방을 열었다
            try
            {
                transport = RelayTransport.Host(ticket.Server);
            }
            catch (Exception ex)
            {
                Shutdown("중계 서버에 방을 열지 못했어요: " + ex.Message);
                return;
            }
            relayPreparing = false;
            hostCode = ticket.Code;
            status = $"친구를 기다리는 중 (초대 코드 {hostCode})";
        }

        // 친구: 초대 코드로 호스트 방에 들어간다.
        public static void JoinWithCode(string code)
        {
            var s = Ensure();
            s.reconnect.Forget();
            s.status = $"초대 코드 {code}로 연결하는 중...";
            s.ConnectRelay(code, false); // 상태 글을 먼저: 실패 이유가 덮이지 않게
        }

        private void ConnectRelay(string code, bool retry)
        {
            Shutdown(null, retry);
            joinStartedAt = Time.unscaledTime;
            joinCode = code;
            mode = Mode.Joining;
            KeepRunningInBackground();
            RunRelayJoin(attemptGen, code);
        }

        private async void RunRelayJoin(int gen, string code)
        {
            Unity.Networking.Transport.Relay.RelayServerData server;
            try
            {
                server = await RelayInvite.JoinAsync(code);
            }
            catch (Exception ex)
            {
                if (this == null || gen != attemptGen) return;
                // 받아 준 적 있는 호스트면 다시 붙기를 이어 가고(LoseConnection), 처음 참가면 거기서 멈춘다
                LoseConnection("초대 코드로 들어가지 못했어요: " + RelayInvite.Explain(ex));
                return;
            }
            if (this == null || gen != attemptGen) return;
            try
            {
                transport = RelayTransport.Connect(server);
            }
            catch (Exception ex)
            {
                LoseConnection("중계 서버에 연결하지 못했어요: " + ex.Message);
            }
        }

        public static void Join(string address, int port)
        {
            var s = Ensure();
            s.reconnect.Forget(); // 사람이 고른 새 참가: 예전 호스트로 다시 붙기는 그만
            s.Connect(address, port, false);
            s.status = $"{address}:{port}에 연결하는 중...";
        }

        private void Connect(string address, int port, bool retry)
        {
            Shutdown(null, retry);
            joinStartedAt = Time.unscaledTime;
            transport = TcpTransport.Connect(address, port);
            joinCode = null;
            Port = port;
            joinAddress = address;
            joinPort = port;
            mode = Mode.Joining;
            KeepRunningInBackground();
        }

        public static void Stop()
        {
            if (instance == null) return;
            instance.reconnect.Forget();
            instance.Shutdown("연결을 끊었어요.");
        }

        // 친구 쪽 연결이 사람 뜻과 상관없이 끊겼다 (호스트 응답 없음·TCP 끊김·다시 붙기 시도 실패).
        // 한 번 받아 준 호스트면 잠시 뒤 같은 주소로 다시 붙는다.
        private void LoseConnection(string reason)
        {
            bool wasRetrying = reconnect.InProgress;
            // 다음 시도를 먼저 잡는다: 잡혔으면 친구 화면을 그대로 두고(ClientEnded 없음) 위에 안내만 띄운다.
            bool retry = reconnect.Lost(Time.unscaledTime);
            Shutdown(reason, retry);
            if (retry)
                status = $"{reason}\n다시 연결하는 중 ({reconnect.Attempt}/{ReconnectPlan.MaxAttempts})...";
            else if (wasRetrying)
                status = $"호스트에 다시 연결하지 못했어요 ({ReconnectPlan.MaxAttempts}번 시도). {reason}";
        }

        public static void Send(byte[] message)
        {
            if (instance != null && instance.transport != null) instance.transport.Send(message);
        }

        private void KeepRunningInBackground()
        {
            // 두 창을 번갈아 보거나 친구 창이 뒤에 있어도 게임이 멈추면 안 된다.
            if (!holdingBackground)
            {
                previousRunInBackground = Application.runInBackground;
                holdingBackground = true;
            }
            Application.runInBackground = true;
        }

        private void ReleaseBackground()
        {
            if (!holdingBackground) return;
            Application.runInBackground = previousRunInBackground;
            holdingBackground = false;
        }

        // keepClientView: 친구가 다시 붙으려는 중이라 화면·runInBackground를 그대로 둔다
        private void Shutdown(string reason, bool keepClientView = false)
        {
            var oldMode = mode;
            bool hadPeer = peerReady;
            attemptGen++;
            relayPreparing = false;
            hostCode = null;
            transport?.Dispose();
            transport = null;
            traffic.Reset();
            peerReady = false;
            peerName = "";
            tracker.Reset();
            if (!keepClientView) ReleaseBackground();
            mode = Mode.Offline;
            if (reason != null) status = reason;
            if (oldMode == Mode.Hosting && hadPeer) PeerLeft?.Invoke();
            if (oldMode == Mode.Client || clientViewKept)
            {
                if (keepClientView) clientViewKept = true;
                else
                {
                    clientViewKept = false;
                    NetClientView.End();
                    ClientEnded?.Invoke(reason ?? "");
                }
            }
        }

        private void OnDestroy()
        {
            ReleaseBackground(); // 연결 중에 사라져도 창이 백그라운드에서 계속 도는 설정이 남지 않게
            attemptGen++;
            transport?.Dispose();
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (reconnect.InProgress && mode != Mode.Client && Input.GetKeyDown(KeyCode.F10))
            {
                Stop(); // 다시 붙기 그만두기 (연결 중 시도도 닫는다)
                status = "다시 연결을 그만뒀어요.";
                return;
            }
            if (mode == Mode.Offline && reconnect.Due(Time.unscaledTime))
            {
                if (reconnect.IsInviteCode) ConnectRelay(reconnect.Address, true);
                else Connect(reconnect.Address, reconnect.Port, true);
                status = $"호스트에 다시 연결하는 중 ({reconnect.Attempt}/{ReconnectPlan.MaxAttempts})...";
            }
            float joinTimeout = joinCode != null ? RelayJoinTimeout : JoinTimeout;
            if (mode == Mode.Joining && Time.unscaledTime - joinStartedAt > joinTimeout)
            {
                // TCP는 붙었는데 호스트 게임이 대답하지 않는다 (멈췄거나 다른 프로그램)
                LoseConnection($"호스트가 {joinTimeout:0}초 동안 대답하지 않아요.");
                return;
            }
            if (transport == null) return;
            (transport as ITickTransport)?.Tick(); // 중계 서버 전송은 메인 스레드에서 돌린다 (친구가 없어도: 중계 서버와의 연결 유지)
            int handled = 0;
            while (transport != null && transport.TryReceive(out var e))
            {
                Handle(e);
                if (++handled > 500) break; // 한 프레임에 너무 오래 붙잡지 않는다
            }
            if (mode == Mode.Hosting) tracker.Step();
            if (transport != null) traffic.Sample(Time.unscaledTime, transport.BytesSent, transport.BytesReceived);
            KeepAlive(Time.unscaledTime);
        }

        // 이번 프레임 Update에서 쌓인 것(친구의 P2 입력·핑 답)을 같은 프레임에 내보낸다 (중계 서버 전송만, TCP는 스레드가 보낸다)
        private void LateUpdate()
        {
            (transport as ITickTransport)?.Flush();
        }

        private void KeepAlive(float now)
        {
            if (transport == null) return;
            // 아직 아무도 없으면 시계를 계속 맞춰 둔다 (Connected 알림이 이 프레임 뒤에 와도 옛 시각으로 바로 내보내지 않게)
            if (mode == Mode.Hosting && !transport.IsConnected) peerConnectedAt = now;
            else if (mode == Mode.Hosting && !peerReady && now - peerConnectedAt > HelloTimeout)
            {
                transport.DropPeer("들어오는 인사가 없어요");
                return;
            }
            if (mode == Mode.Hosting && peerReady)
            {
                if (ping.TimedOut(now))
                {
                    // 친구 컴퓨터가 꺼졌거나 인터넷이 끊겼다: 자리를 비워 친구가 다시 들어올 수 있게 한다
                    transport.DropPeer($"친구 응답이 {PingTracker.Timeout:0}초 없어요");
                    return;
                }
                if (ping.ShouldSendPing(now)) transport.Send(PingMessage.Write(now, ping.RttMs));
            }
            else if (mode == Mode.Client && ping.TimedOut(now))
            {
                LoseConnection($"호스트 응답이 {PingTracker.Timeout:0}초 없어 연결을 끊었어요.");
            }
        }

        private void Handle(TransportEvent e)
        {
            switch (e.Kind)
            {
                case TransportEventKind.Connected:
                    if (mode == Mode.Joining)
                    {
                        status = "연결됨, 호스트 대답을 기다리는 중...";
                        helloCharacter = IBlameYou.Core.GameSession.Character; // 인사 뒤 환영 전에 캐릭터를 바꾸면 받은 코드를 엉뚱한 캐릭터에 쓰지 않게
                        transport.Send(HelloMessage.Write(SystemInfo.deviceName, IBlameYou.Core.SaveData.CharacterCode())); // 고른 캐릭터 코드 (없으면 빈 문자열)
                    }
                    else if (mode == Mode.Hosting)
                    {
                        status = "누군가 들어오는 중...";
                        peerConnectedAt = Time.unscaledTime;
                    }
                    break;

                case TransportEventKind.Disconnected:
                    if (mode == Mode.Hosting)
                    {
                        bool had = peerReady;
                        peerReady = false;
                        peerName = "";
                        tracker.Reset();
                        status = string.IsNullOrEmpty(e.Reason)
                            ? $"친구가 나갔어요. 다시 기다리는 중 ({WaitingWhere})"
                            : $"친구가 나갔어요 ({e.Reason}). 다시 기다리는 중 ({WaitingWhere})";
                        if (had) PeerLeft?.Invoke();
                    }
                    else LoseConnection(e.Reason ?? "연결이 끊겼어요.");
                    break;

                case TransportEventKind.Data:
                    if (e.Data == null || e.Data.Length == 0) return;
                    // 호스트: 인사(Hello) 전에는 다른 메시지를 풀지도 않는다 (낯선 접속이 압축 폭탄으로 멈추게 하지 못하게)
                    if (mode == Mode.Hosting && !peerReady && e.Data[0] != (byte)MsgType.Hello) return;
                    if (mode == Mode.Client || (mode == Mode.Hosting && peerReady)) ping.Heard(Time.unscaledTime);
                    try
                    {
                        HandleMessage(NetCompression.Unwrap(e.Data));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[NetSession] 메시지를 읽다가 실패: " + ex);
                    }
                    break;
            }
        }

        // 친구 화면: 다시 붙는 동안 위에 안내 (호스트 HUD가 아니라 이 컴퓨터에만 그린다)
        private void OnGUI()
        {
            if (!Reconnecting || Event.current.type != EventType.Repaint) return;
            GUI.depth = -100; // 남겨 둔 친구 화면 HUD 위에
            if (reconnectStyle == null)
                reconnectStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true };
            float wait = reconnect.SecondsLeft(Time.unscaledTime);
            string line = reconnect.Waiting
                ? $"호스트와 연결이 끊겼어요. {wait:0}초 뒤 다시 연결 ({reconnect.Attempt}/{ReconnectPlan.MaxAttempts})"
                : $"호스트에 다시 연결하는 중... ({reconnect.Attempt}/{ReconnectPlan.MaxAttempts})";
            float w = Mathf.Min(620f, Screen.width - 20f);
            GUI.Box(new Rect((Screen.width - w) / 2f, 14f, w, 56f), line + "\n<size=13>F10: 그만두기</size>", reconnectStyle);
        }

        // 호스트: 친구 캐릭터 코드와 내 캐릭터 코드를 맞춘다 (IBlameYou.Systems.CharacterSlotRule.Match).
        // 받아 주면 true와 두 사람이 쓸 코드, 거절하면 false와 이유.
        private static bool AgreeCharacterCode(string friendCode, out string sharedCode, out string refuse)
        {
            string hostCode = IBlameYou.Core.SaveData.CharacterCode();
            refuse = null;
            sharedCode = hostCode;
            switch (IBlameYou.Systems.CharacterSlotRule.Match(hostCode, friendCode))
            {
                case IBlameYou.Systems.CharacterSlotRule.MatchResult.Mismatch:
                    refuse = IBlameYou.Systems.CharacterSlotRule.MismatchReason(hostCode, friendCode);
                    return false;
                case IBlameYou.Systems.CharacterSlotRule.MatchResult.HostAdopts:
                    sharedCode = IBlameYou.Systems.CharacterSlotRule.Normalize(friendCode);
                    IBlameYou.Core.SaveData.SetCharacterCode(sharedCode);
                    return true;
                case IBlameYou.Systems.CharacterSlotRule.MatchResult.BothNew:
                    sharedCode = IBlameYou.Core.SaveData.EnsureCharacterCode();
                    return true;
                default: // Same, ClientAdopts
                    return true;
            }
        }

        private void HandleMessage(byte[] data)
        {
            var type = (MsgType)data[0];
            var r = new NetReader(data, 1, data.Length - 1);
            if (mode == Mode.Hosting)
            {
                switch (type)
                {
                    case MsgType.Hello:
                        if (peerReady) return; // 이미 받은 접속의 두 번째 인사는 무시 (다시 받으면 친구 화면 전체 재전송·효과음이 또 났다)
                        HelloMessage.Read(r, out ushort version, out string name, out string friendCode);
                        if (version != NetProtocol.Version)
                        {
                            transport.Send(WelcomeMessage.Write(false, $"게임 버전이 달라요 (호스트 {NetProtocol.Version}, 친구 {version}). 같은 빌드로 해 주세요."));
                            return;
                        }
                        // 캐릭터 코드 (2026-12-03): 두 사람 코드가 같아야 진행. 코드 없는(처음 같이 하는) 쪽은 상대 코드로 맞춘다
                        if (!AgreeCharacterCode(friendCode, out string sharedCode, out string refuse))
                        {
                            transport.Send(WelcomeMessage.Write(false, refuse));
                            status = "친구를 받지 않았어요: " + refuse;
                            return;
                        }
                        peerReady = true;
                        peerName = string.IsNullOrEmpty(name) ? "친구" : name;
                        tracker.Reset();
                        transport.Send(WelcomeMessage.Write(true, null, sharedCode));
                        ping.Reset(Time.unscaledTime);
                        status = $"{peerName} 접속! P2(공격)는 친구 마우스로 해요.";
                        PeerJoined?.Invoke();
                        // 들어옴·다시 들어옴 "도미솔" (그림 표를 다시 보낸 뒤라 친구 컴퓨터에도 들린다 — NetAudio)
                        IBlameYou.Systems.GameAudio.PlaySfx("NetJoin", 0.6f, 0f);
                        break;
                    case MsgType.Pong:
                        if (!peerReady) return;
                        ping.PongReceived(PongMessage.Read(r), Time.unscaledTime);
                        break;
                    case MsgType.P2Input:
                        if (!peerReady) return;
                        scratchInput.Read(r);
                        tracker.Receive(scratchInput);
                        break;
                }
                return;
            }

            if (mode == Mode.Joining && type == MsgType.Welcome)
            {
                WelcomeMessage.Read(r, out _, out bool accepted, out string reason, out string sharedCode);
                if (!accepted)
                {
                    reconnect.Forget(); // 버전·캐릭터 코드가 다르면 다시 해 봐야 같다
                    Shutdown(reason ?? "호스트가 거절했어요.");
                    return;
                }
                // 내 캐릭터에 코드가 없었으면 호스트 코드로 맞춘다 (다음부터 이 캐릭터로 같이 할 수 있게)
                if (IBlameYou.Core.GameSession.Character == helloCharacter && IBlameYou.Core.SaveData.CharacterCode().Length == 0) IBlameYou.Core.SaveData.SetCharacterCode(sharedCode);
                bool again = reconnect.InProgress;
                if (joinCode != null) reconnect.RememberInviteCode(joinCode);
                else reconnect.Remember(joinAddress, joinPort);
                clientViewKept = false;
                mode = Mode.Client;
                ping.Reset(Time.unscaledTime);
                status = again ? "다시 접속했어요! 나는 P2(공격)" : "접속했어요! 나는 P2(공격): 마우스로 조준·공격";
                NetClientView.Begin();
                ClientStarted?.Invoke();
                return;
            }

            if (mode != Mode.Client) return;
            if (type == MsgType.Ping)
            {
                PingMessage.Read(r, out float sentAt, out int rttMs);
                ping.SetRemoteRtt(rttMs);
                transport.Send(PongMessage.Write(sentAt));
                return;
            }
            NetClientView.Receive(type, r);
        }
    }
}
