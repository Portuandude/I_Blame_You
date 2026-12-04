using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using IBlameYou.Net;
using IBlameYou.Systems;
using IBlameYou.UI;
using UnityEngine;
using GUI = IBlameYou.Net.NetGUI; // HUD를 온라인 친구 화면에도 (Net/NetGUI)

namespace IBlameYou.Core
{
    // 시작 화면의 "온라인 2인" 창 (Docs/OnlinePlay.md). 호스트 방식:
    //   호스트 하기 = 내 컴퓨터가 게임을 돌리고 P1(이동)을 맡는다. 방을 연 뒤 평소처럼 시작한다. 친구는 언제 들어와도 된다.
    //   참가하기   = 친구의 방에 P2(공격)로 들어간다. 호스트 IP를 넣는다.
    // 연결 방법 두 가지: ① 초대 코드(중계 서버 Unity Relay, 포트 열기 없음 — 추천) ② 직접 IP(TCP: 같은 집 네트워크·가상 LAN·포트 열기).
    // 스팀 출시 때 스팀 친구 초대로 바꾼다.
    public class OnlineWindow
    {
        // 창 글자 스타일 변형은 한 번만 만든다 (OnGUI마다 new GUIStyle 하지 않게)
        private readonly DerivedStyle headStyle = new DerivedStyle();
        private readonly DerivedStyle noteStyle = new DerivedStyle();
        private readonly DerivedStyle fieldStyle = new DerivedStyle();
        private const string AddressKey = "NetLastAddress";
        private const string PortKey = "NetLastPort";

        private string address;
        private string portText;
        private string codeText = "";
        private List<string> localAddresses;
        private string addressText; // 주소 목록 글 (주소를 다시 찾을 때만 새로 만든다)

        // 가상 어댑터(VirtualBox·Hyper-V·WSL·Docker)가 많은 PC에서 주소가 여러 줄이 되어 아래 방화벽 안내와 겹치던 것:
        // 앞(우선순위 높은, AddressRanking) 3개만 보이고 나머지는 "외 N개"
        private const int ShownAddresses = 3;

        private static string AddressText(List<string> addresses)
        {
            if (addresses.Count == 0) return "(찾지 못함)";
            var labels = new List<string>(ShownAddresses + 1);
            for (int i = 0; i < addresses.Count && i < ShownAddresses; i++)
                labels.Add(AddressRanking.IsVirtualLan(addresses[i]) ? addresses[i] + " (가상 LAN)" : addresses[i]);
            if (addresses.Count > ShownAddresses) labels.Add($"외 {addresses.Count - ShownAddresses}개");
            return string.Join("   ", labels);
        }

        private int openedFrame = -1;
        private float copiedAt = -10f;
        private string addressError;

        public bool IsOpen { get; private set; }

        public void Show()
        {
            IsOpen = true;
            openedFrame = Time.frameCount;
            address = PlayerPrefs.GetString(AddressKey, "127.0.0.1");
            portText = PlayerPrefs.GetInt(PortKey, NetProtocol.DefaultPort).ToString();
            localAddresses = null;
            addressError = null;
            // 친구가 메신저에서 초대 코드를 복사해 두고 창을 열면 코드 칸에 미리 넣는다 (코드 모양일 때만)
            if (string.IsNullOrEmpty(codeText))
            {
                string pasted = "";
                try { pasted = InviteCode.Normalize(GUIUtility.systemCopyBuffer); } catch (System.Exception) { }
                if (pasted.Length == 6 && InviteCode.IsValid(pasted)) codeText = pasted; // 6자리(중계 서버 코드 길이)만: 다른 복사 글을 화면에 띄우지 않게
            }
            GameAudio.PlaySfx("PauseOpen", 0.5f, 0.03f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameAudio.PlaySfx("PauseClose", 0.6f);
        }

        // 메뉴 버튼에 붙일 한 줄 (방을 열었거나 접속 중일 때)
        public static string ButtonLabel()
        {
            if (NetSession.Reconnecting)
                return $"온라인 2인 — 호스트에 다시 연결하는 중 ({NetSession.ReconnectAttempt}/{ReconnectPlan.MaxAttempts}) · F10 그만두기";
            switch (NetSession.CurrentMode)
            {
                case NetSession.Mode.Hosting:
                    if (NetSession.RelayPreparing) return "온라인 2인 — 초대 코드 받는 중...";
                    return NetSession.RemoteP2Active ? $"온라인 2인 — {NetSession.PeerName} 접속 (P2)" : $"온라인 2인 — 친구 기다리는 중 ({NetSession.WaitingWhere})";
                case NetSession.Mode.Joining:
                    return "온라인 2인 — 연결하는 중...";
                default:
                    return "온라인 2인 (호스트 하기 / 참가하기)";
            }
        }

        private int Port()
        {
            return int.TryParse(portText, out int p) && p > 0 && p < 65536 ? p : NetProtocol.DefaultPort;
        }

        public void Draw(GUIStyle panel, GUIStyle body, GUIStyle button)
        {
            if (!IsOpen) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && Time.frameCount != openedFrame)
            {
                e.Use();
                Close();
                return;
            }

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            // 낮거나 좁은 창(440px 미만)에서는 창을 통째로 줄여 아래 버튼이 잘리지 않게 한다 (GUI.matrix는 클릭 자리도 같이 바꾼다)
            float fit = Mathf.Clamp(Mathf.Min((Screen.width - 20f) / PanelWidth, (Screen.height - 20f) / PanelHeight), 0.3f, 1f);
            var screenMatrix = GUI.matrix;
            if (fit < 1f) GUIUtility.ScaleAroundPivot(new Vector2(fit, fit), new Vector2(Screen.width / 2f, Screen.height / 2f));
            try { DrawPanel(panel, body, button); }
            finally { GUI.matrix = screenMatrix; }
        }

        private const float PanelWidth = 560f;
        private const float PanelHeight = 520f;

        private void DrawPanel(GUIStyle panel, GUIStyle body, GUIStyle button)
        {
            const float width = PanelWidth;
            const float height = PanelHeight;
            var rect = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            GUI.Box(rect, GUIContent.none, panel);
            GUI.Box(rect, GUIContent.none, panel);
            var head = headStyle.Get(body, s => { s.alignment = TextAnchor.MiddleCenter; s.fontSize = 22; s.fontStyle = FontStyle.Bold; });
            var note = noteStyle.Get(body, s => { s.fontSize = 13; s.wordWrap = true; s.richText = true; });
            var field = fieldStyle.Get(GUI.skin.textField, s => { s.fontSize = 18; s.alignment = TextAnchor.MiddleLeft; });
            GUI.Label(new Rect(rect.x, rect.y + 12f, rect.width, 30f), "온라인 2인 (컴퓨터 두 대)", head);

            float x = rect.x + 24f;
            float inner = rect.width - 48f;
            float y = rect.y + 52f;
            var mode = NetSession.CurrentMode;

            if (mode == NetSession.Mode.Hosting)
            {
                GUI.Label(new Rect(x, y, inner, 58f), $"<b>방을 열었어요.</b> 나는 <color=#73d9ff>P1</color> (키보드: 이동·순간이동). 친구는 <color=#ffa659>P2</color> (마우스: 공격). {CharacterLine()}", note);
                y += 62f;
                if (NetSession.RelayPreparing || NetSession.HostInviteCode != null)
                {
                    DrawInviteCode(x, y, inner, note, head, button);
                    if (CuteButton.Button(new Rect(x, rect.yMax - 64f, inner * 0.5f - 6f, 44f), "방 닫기", button)) NetSession.Stop();
                    if (CuteButton.Button(new Rect(x + inner * 0.5f + 6f, rect.yMax - 64f, inner * 0.5f - 6f, 44f), "닫고 게임 시작하기", button)) Close();
                    return;
                }
                GUI.Label(new Rect(x, y, inner, 22f), "친구에게 알려 줄 주소 (포트 " + NetSession.Port + "):", note);
                y += 24f;
                if (localAddresses == null) { localAddresses = LocalAddresses(); addressText = null; }
                if (addressText == null) addressText = AddressText(localAddresses);
                string list = addressText;
                bool canCopy = localAddresses.Count > 0;
                float labelWidth = canCopy ? inner - 150f : inner;
                GUI.Label(new Rect(x, y, labelWidth, 44f), "<b>" + list + "</b>", note);
                if (canCopy)
                {
                    // 메신저에 바로 붙여 넣게: 첫 주소:포트 (가상 LAN 주소가 있으면 그것이 맨 앞 — AddressRanking)
                    bool justCopied = Time.unscaledTime - copiedAt < 1.5f;
                    if (CuteButton.Button(new Rect(x + inner - 140f, y, 140f, 36f), justCopied ? "복사했어요!" : "주소 복사", button))
                    {
                        GUIUtility.systemCopyBuffer = localAddresses[0] + ":" + NetSession.Port;
                        copiedAt = Time.unscaledTime;
                        GameAudio.PlaySfx("PauseOpen", 0.4f, 0.05f);
                    }
                }
                y += 48f;
                GUI.Label(new Rect(x, y, inner, 70f),
                    "같은 집 네트워크가 아니면: 두 사람 모두 Radmin VPN 같은 가상 LAN에 들어가 그 주소를 쓰거나, 호스트 공유기에서 이 포트(TCP)를 열어 주세요. " +
                    "Windows 방화벽이 물으면 허용을 눌러 주세요.", note);
                y += 74f;
                GUI.Label(new Rect(x, y, inner, 40f), "<color=#fff3a0>" + NetSession.Status + "</color>", note);
                y += 46f;
                if (CuteButton.Button(new Rect(x, rect.yMax - 64f, inner * 0.5f - 6f, 44f), "방 닫기", button)) NetSession.Stop();
                if (CuteButton.Button(new Rect(x + inner * 0.5f + 6f, rect.yMax - 64f, inner * 0.5f - 6f, 44f), "닫고 게임 시작하기", button)) Close();
                return;
            }

            if (mode == NetSession.Mode.Joining)
            {
                GUI.Label(new Rect(x, y, inner, 60f), "<color=#fff3a0>" + NetSession.Status + "</color>", note);
                if (CuteButton.Button(new Rect(x, rect.yMax - 64f, inner, 44f), "취소", button)) NetSession.Stop();
                return;
            }

            // 꺼져 있음: 호스트 하기 / 참가하기
            GUI.Label(new Rect(x, y, inner, 58f),
                "한 사람이 방을 열고(호스트, <color=#73d9ff>P1</color> 이동), 다른 사람이 들어온다(<color=#ffa659>P2</color> 공격). 두 사람 모두 같은 빌드, 같은 캐릭터 코드여야 해요. " + CharacterLine(), note);
            y += 66f;

            // ① 초대 코드 (추천): 포트 열기·가상 LAN 없이
            if (CuteButton.Button(new Rect(x, y - 2f, inner, 40f), "초대 코드로 방 열기 (추천)", button))
            {
                NetSession.StartRelayHost();
                copiedAt = -10f;
            }
            y += 48f;
            GUI.Label(new Rect(x, y, 70f, 34f), "코드", body);
            codeText = GUI.TextField(new Rect(x + 70f, y, 260f, 34f), codeText ?? "", 24, field);
            if (CuteButton.Button(new Rect(x + 340f, y - 2f, inner - 340f, 40f), "코드로 참가", button))
            {
                string code = InviteCode.Normalize(codeText);
                if (InviteCode.IsValid(code))
                {
                    codeText = code;
                    NetSession.JoinWithCode(code);
                    addressError = null;
                }
                else addressError = "초대 코드는 호스트 창에 보이는 영문·숫자 6자리예요 (예: K7Q2MX).";
            }
            y += 46f;
            GUI.Label(new Rect(x, y, inner, 22f), "<color=#c8c8c8>또는 직접 주소로 (같은 집 네트워크·가상 LAN·포트 열기):</color>", note);
            y += 26f;

            GUI.Label(new Rect(x, y, 70f, 34f), "포트", body);
            portText = GUI.TextField(new Rect(x + 70f, y, 120f, 34f), portText ?? "", 5, field);
            if (CuteButton.Button(new Rect(x + 210f, y - 2f, inner - 210f, 40f), "호스트 하기 (방 열기)", button))
            {
                PlayerPrefs.SetInt(PortKey, Port());
                NetSession.StartHost(Port());
                localAddresses = null;
            }
            y += 60f;

            GUI.Label(new Rect(x, y, 70f, 34f), "주소", body);
            address = GUI.TextField(new Rect(x + 70f, y, 260f, 34f), address ?? "", 64, field);
            if (CuteButton.Button(new Rect(x + 340f, y - 2f, inner - 340f, 40f), "참가하기", button))
            {
                // "주소:포트"(호스트 창 "주소 복사")도 받는다
                if (NetAddress.TryParse(address, Port(), out string target, out int joinPort))
                {
                    PlayerPrefs.SetString(AddressKey, (address ?? "").Trim());
                    PlayerPrefs.SetInt(PortKey, joinPort);
                    portText = joinPort.ToString();
                    NetSession.Join(target, joinPort);
                    addressError = null;
                }
                else addressError = "주소를 읽을 수 없어요. 192.168.0.12 또는 192.168.0.12:27777처럼 넣어 주세요.";
            }
            y += 50f;
            GUI.Label(new Rect(x, y, inner, 40f), "주소: 호스트 창에 보이는 숫자 (예: 192.168.0.12 또는 가상 LAN 주소, 호스트가 \"주소 복사\"로 보낸 192.168.0.12:27777도 그대로). 같은 컴퓨터로 시험하면 127.0.0.1.", note);
            y += 44f;
            if (!string.IsNullOrEmpty(addressError))
                GUI.Label(new Rect(x, y, inner, 40f), "<color=#ff7b6b>" + addressError + "</color>", note);
            else if (!string.IsNullOrEmpty(NetSession.Status))
                GUI.Label(new Rect(x, y, inner, 40f), "<color=#fff3a0>" + NetSession.Status + "</color>", note);

            if (CuteButton.Button(new Rect(x, rect.yMax - 64f, inner, 44f), "닫기 (Esc)", button)) Close();
        }

        // 호스트: 초대 코드를 크게 보이고 복사 버튼. 받는 중이면 안내만.
        private void DrawInviteCode(float x, float y, float inner, GUIStyle note, GUIStyle head, GUIStyle button)
        {
            string code = NetSession.HostInviteCode;
            if (code == null)
            {
                GUI.Label(new Rect(x, y, inner, 40f), "<color=#fff3a0>" + NetSession.Status + "</color>", note);
                return;
            }
            GUI.Label(new Rect(x, y, inner, 22f), "친구에게 알려 줄 초대 코드:", note);
            y += 26f;
            GUI.Label(new Rect(x, y, inner - 150f, 40f), code, head);
            bool justCopied = Time.unscaledTime - copiedAt < 1.5f;
            if (CuteButton.Button(new Rect(x + inner - 140f, y, 140f, 36f), justCopied ? "복사했어요!" : "코드 복사", button))
            {
                GUIUtility.systemCopyBuffer = code;
                copiedAt = Time.unscaledTime;
                GameAudio.PlaySfx("PauseOpen", 0.4f, 0.05f);
            }
            y += 50f;
            GUI.Label(new Rect(x, y, inner, 50f),
                "친구는 \"온라인 2인\" 창의 코드 칸에 이 코드를 넣고 \"코드로 참가\"를 눌러요. 포트 열기·가상 LAN은 필요 없어요. 방을 닫으면 코드도 사라져요.", note);
            y += 56f;
            GUI.Label(new Rect(x, y, inner, 40f), "<color=#fff3a0>" + NetSession.Status + "</color>", note);
        }

        // "캐릭터 2 · 코드 ABC-DEF" (코드가 없으면 처음 같이 접속할 때 정해진다, CharacterSlotRule.Match)
        private static string CharacterLine()
        {
            string code = SaveData.CharacterCode();
            return $"<color=#fff3a0>{CharacterSlotRule.Label(GameSession.Character)} · 코드 {CharacterSlotRule.Format(code)}{(code.Length == 0 ? " (접속하면 맞춰져요)" : "")}</color>";
        }

        private static List<string> LocalAddresses()
        {
            var result = new List<string>();
            // 네트워크 어댑터에서 바로 읽는다 (호스트 이름 DNS 조회는 VPN·가상 LAN이 있는 PC에서 몇 초씩 멈춰,
            // 그 사이 친구 연결이 10초 끊김에 걸릴 수 있다 — 버그 점검 2026-11-23). 못 읽으면 예전처럼 DNS로.
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
                        AddAddress(result, unicast.Address);
                }
            }
            catch (System.Exception) { }
            if (result.Count == 0)
            {
                try
                {
                    foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName())) AddAddress(result, ip);
                }
                catch (System.Exception) { }
            }
            return AddressRanking.Sort(result); // 가상 LAN → 집 네트워크 → 나머지
        }

        private static void AddAddress(List<string> result, IPAddress ip)
        {
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) return;
            string text = ip.ToString();
            if (text.StartsWith("169.254.")) return; // 주소를 못 받은 어댑터의 임시 주소 — 친구가 이걸로는 못 들어온다
            if (!result.Contains(text)) result.Add(text);
        }
    }
}
