using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;

namespace IBlameYou.Net
{
    // 중계 서버(Unity Relay) 위의 전송 (Docs/OnlinePlay.md "초대 코드"). 포트 열기·가상 LAN 없이 초대 코드만으로 붙는다.
    // TCP 전송(TcpTransport)과 같은 모양(ITransport)이라 나머지 온라인 코드는 그대로 쓴다:
    //   보내기: 메시지마다 [길이 4바이트][내용]을 붙여 한 줄 흐름으로 보고(ChunkSendQueue), 신뢰·순서 보장 길로 작은 조각씩 보낸다.
    //           신뢰 전송 창이 차면 그 조각은 그대로 두었다가 다음 Tick에 다시 보낸다 (조각을 버리면 흐름이 깨진다).
    //   받기:   조각을 차례로 FrameAssembler에 넣어 메시지를 되살린다.
    // Unity Transport는 메인 스레드에서 돌려야 해서 스레드 대신 Tick/Flush를 NetSession·NetHostStreamer가 부른다 (ITickTransport).
    // 호스트는 한 명만 받는다 (2인 게임). 셋째 접속은 받자마자 끊는다.
    public sealed class RelayTransport : ITransport, ITickTransport
    {
        // 한 조각 크기. 중계 머리·암호화(DTLS)·신뢰 전송 머리를 더해도 한 UDP 패킷(1400) 안에 든다.
        private const int ChunkBytes = 1000;
        // 한 번의 Tick에서 보내는 조각 수 상한 (신뢰 전송 창보다 크게, 한 프레임을 오래 잡지 않게)
        private const int MaxChunksPerTick = 256;

        private NetworkDriver driver;
        private NetworkPipeline pipeline;
        private NetworkConnection connection;
        private readonly bool isHost;
        private readonly Queue<TransportEvent> events = new Queue<TransportEvent>();
        private readonly ChunkSendQueue sendQueue = new ChunkSendQueue();
        private readonly byte[] chunk = new byte[ChunkBytes];
        private readonly List<byte[]> frames = new List<byte[]>();
        private FrameAssembler assembler;
        private NativeArray<byte> sendNative;
        private NativeArray<byte> receiveNative;
        private byte[] receiveManaged = new byte[2048];
        private bool connected;
        private bool disposed;
        private long bytesSent;
        private long bytesReceived;

        public bool IsConnected => connected;
        public long PendingSendBytes => sendQueue.PendingBytes;
        public long BytesSent => bytesSent;
        public long BytesReceived => bytesReceived;
        // 중계 길은 TCP보다 좁다 (조각 창 × 왕복 시간): 밀리면 몇 초씩 늦기 전에 화면을 건너뛴다
        public long BacklogLimit => 256 * 1024;

        private RelayTransport(RelayServerData relay, bool host)
        {
            isHost = host;
            assembler = new FrameAssembler(host ? FrameAssembler.HostMaxFrameBytes : FrameAssembler.MaxFrameBytes);
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref relay);
            driver = NetworkDriver.Create(settings);
            pipeline = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            sendNative = new NativeArray<byte>(ChunkBytes, Allocator.Persistent);
            receiveNative = new NativeArray<byte>(2048, Allocator.Persistent);
        }

        // 호스트: 중계 서버에 자리를 잡고 친구를 기다린다. 실패하면 예외 (만든 것은 치운다).
        public static RelayTransport Host(RelayServerData relay)
        {
            var t = new RelayTransport(relay, true);
            try
            {
                if (t.driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new InvalidOperationException("중계 서버에 자리를 잡지 못했어요.");
                if (t.driver.Listen() != 0) throw new InvalidOperationException("중계 서버에서 기다리기를 시작하지 못했어요.");
            }
            catch
            {
                t.Dispose();
                throw;
            }
            return t;
        }

        // 친구: 호스트 자리로 연결을 시작한다. 붙으면 Connected 사건.
        public static RelayTransport Connect(RelayServerData relay)
        {
            var t = new RelayTransport(relay, false);
            try
            {
                if (t.driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new InvalidOperationException("중계 서버에 붙을 준비를 하지 못했어요.");
                t.connection = t.driver.Connect(relay.Endpoint);
            }
            catch
            {
                t.Dispose();
                throw;
            }
            return t;
        }

        public void Tick()
        {
            if (disposed || !driver.IsCreated) return;
            driver.ScheduleUpdate().Complete();

            if (isHost)
            {
                NetworkConnection incoming;
                while ((incoming = driver.Accept()) != default(NetworkConnection))
                {
                    if (connected)
                    {
                        driver.Disconnect(incoming); // 이미 친구가 있다: 셋째 사람은 바로 닫는다 (사건 없음)
                        continue;
                    }
                    Attach(incoming);
                }
            }

            NetworkEvent.Type type;
            while ((type = driver.PopEvent(out var from, out var reader)) != NetworkEvent.Type.Empty)
            {
                if (from != connection) continue; // 내보낸 옛 연결·거절한 셋째 연결의 늦은 사건
                switch (type)
                {
                    case NetworkEvent.Type.Connect:
                        if (!isHost) Attach(from);
                        break;
                    case NetworkEvent.Type.Data:
                        ReadData(ref reader);
                        if (disposed) return;
                        break;
                    case NetworkEvent.Type.Disconnect:
                        Lose(connected || isHost ? "상대가 연결을 끊었어요." : "중계 서버로 호스트에 연결하지 못했어요. 코드를 확인하세요.");
                        break;
                }
            }

            Pump();
        }

        public void Flush()
        {
            if (disposed || !driver.IsCreated) return;
            Pump();
        }

        private void Attach(NetworkConnection c)
        {
            connection = c;
            connected = true;
            sendQueue.Clear();
            assembler = new FrameAssembler(isHost ? FrameAssembler.HostMaxFrameBytes : FrameAssembler.MaxFrameBytes);
            events.Enqueue(new TransportEvent { Kind = TransportEventKind.Connected });
        }

        private void ReadData(ref DataStreamReader reader)
        {
            int length = reader.Length;
            if (length <= 0) return;
            if (receiveNative.Length < length)
            {
                receiveNative.Dispose();
                receiveNative = new NativeArray<byte>(length, Allocator.Persistent);
            }
            if (receiveManaged.Length < length) receiveManaged = new byte[length];
            var slice = receiveNative.GetSubArray(0, length);
            reader.ReadBytes(slice);
            NativeArray<byte>.Copy(slice, 0, receiveManaged, 0, length);
            bytesReceived += length;
            frames.Clear();
            try
            {
                assembler.Push(receiveManaged, 0, length, frames);
            }
            catch (FormatException ex)
            {
                DropPeer("받은 데이터가 이상해요: " + ex.Message);
                return;
            }
            foreach (var frame in frames)
                events.Enqueue(new TransportEvent { Kind = TransportEventKind.Data, Data = frame });
        }

        // 쌓인 흐름을 조각으로 보낸다. 창이 차서 실패하면 그 조각을 그대로 두고 다음에 다시.
        private void Pump()
        {
            if (!connected || sendQueue.IsEmpty) return;
            for (int i = 0; i < MaxChunksPerTick && !sendQueue.IsEmpty; i++)
            {
                int n = sendQueue.Peek(chunk, ChunkBytes);
                if (n <= 0) break;
                if (driver.BeginSend(pipeline, connection, out var writer) != 0) break;
                NativeArray<byte>.Copy(chunk, 0, sendNative, 0, n);
                if (!writer.WriteBytes(sendNative.GetSubArray(0, n)))
                {
                    driver.AbortSend(writer);
                    break;
                }
                if (driver.EndSend(writer) < 0) break; // 신뢰 전송 창이 찼다
                sendQueue.Advance(n);
                bytesSent += n;
            }
            driver.ScheduleFlushSend(default).Complete();
        }

        private void Lose(string reason)
        {
            bool had = connected || !isHost;
            connected = false;
            sendQueue.Clear();
            connection = default(NetworkConnection);
            if (had) events.Enqueue(new TransportEvent { Kind = TransportEventKind.Disconnected, Reason = reason });
        }

        public void Send(byte[] message)
        {
            if (disposed || !connected || message == null) return;
            sendQueue.EnqueueMessage(message);
        }

        public bool TryReceive(out TransportEvent e)
        {
            if (events.Count > 0)
            {
                e = events.Dequeue();
                return true;
            }
            e = default(TransportEvent);
            return false;
        }

        // 호스트: 지금 친구만 끊고 계속 기다린다. 친구: 연결을 끊는다. 둘 다 Disconnected 사건이 reason으로 온다.
        public void DropPeer(string reason)
        {
            if (disposed) return;
            if (!isHost && !connected && connection == default(NetworkConnection)) return; // 친구: 이미 끊겼다 (끊김 사건을 두 번 내지 않게)
            // 친구가 아직 붙는 중(connected=false)이어도 시작한 연결은 닫는다 (반쯤 열린 연결이 남지 않게)
            if ((connected || !isHost) && connection != default(NetworkConnection)) driver.Disconnect(connection);
            if (connected || !isHost) Lose(reason);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            connected = false;
            sendQueue.Clear();
            events.Clear();
            if (driver.IsCreated)
            {
                try
                {
                    if (connection != default(NetworkConnection)) driver.Disconnect(connection);
                    driver.ScheduleUpdate().Complete(); // 끊김을 보내고 돌던 일을 끝낸 뒤 치운다
                }
                catch (Exception) { }
                driver.Dispose();
            }
            if (sendNative.IsCreated) sendNative.Dispose();
            if (receiveNative.IsCreated) receiveNative.Dispose();
        }
    }
}
