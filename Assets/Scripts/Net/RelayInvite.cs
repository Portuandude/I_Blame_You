using System;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;

namespace IBlameYou.Net
{
    // 초대 코드 받기·쓰기 (Unity Relay). 게임 서비스 시작 → 익명 로그인 → 호스트는 자리(allocation)와 코드, 친구는 코드로 자리 찾기.
    // 이 프로젝트가 Unity Cloud 프로젝트에 연결돼 있어야 한다 (사람 할 일: Docs/OnlinePlay.md "초대 코드 준비").
    public static class RelayInvite
    {
        private const string ConnectionType = "dtls"; // 암호화된 UDP (WebGL이 아니면 이것)
        private const int MaxRelayConnections = 4; // 친구 1 + 다시 붙기 시도 여유

        // 서비스 시작 + 익명 로그인을 한 번에 묶은 작업. 호스트 열기·코드 참가를 빠르게 이어 눌러도 로그인을 두 번 하지 않게
        // (두 번째 SignInAnonymouslyAsync가 "이미 로그인 중" 예외를 내 연결 실패로 보이던 것, 버그 점검 2026-12-05). 실패하면 다음에 다시.
        private static Task signingIn;

        public struct HostTicket
        {
            public RelayServerData Server;
            public string Code;
        }

        private static Task EnsureSignedIn()
        {
            if (signingIn == null || signingIn.IsFaulted || signingIn.IsCanceled
                || (signingIn.IsCompleted && !AuthenticationService.Instance.IsSignedIn)) // 로그인이 풀렸으면 다시
                signingIn = SignIn();
            return signingIn;
        }

        private static async Task SignIn()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                // 같은 컴퓨터에서 두 창으로 시험해도 서로 다른 익명 플레이어가 되게 창마다 다른 프로필
                var options = new InitializationOptions();
                options.SetProfile("p" + Guid.NewGuid().ToString("N").Substring(0, 12));
                await UnityServices.InitializeAsync(options);
            }
            else
            {
                // 다른 곳이 시작 중이면(Initializing) 끝날 때까지 기다린다 (두 번 시작하지 않게)
                while (UnityServices.State == ServicesInitializationState.Initializing) await Task.Yield();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        // 호스트: 자리를 잡고 초대 코드를 받는다. 친구는 한 명이지만 자리는 넉넉히: 끊긴 친구의 옛 자리가 중계 서버에서 풀리기 전에
        // 같은 코드로 몇 번 다시 붙어도(호스트가 옛 연결을 10초 뒤에야 비워 앞 시도는 거절된다) 자리가 모자라지 않게
        // (둘째 이후 접속은 RelayTransport가 받자마자 닫는다).
        public static async Task<HostTicket> CreateAsync()
        {
            await EnsureSignedIn();
            var allocation = await RelayService.Instance.CreateAllocationAsync(MaxRelayConnections);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            var endpoint = FindEndpoint(allocation.ServerEndpoints);
            var server = new RelayServerData(endpoint.Host, (ushort)endpoint.Port, allocation.AllocationIdBytes,
                allocation.ConnectionData, allocation.ConnectionData, allocation.Key, endpoint.Secure);
            return new HostTicket { Server = server, Code = code };
        }

        // 친구: 코드로 호스트 자리를 찾는다.
        public static async Task<RelayServerData> JoinAsync(string code)
        {
            await EnsureSignedIn();
            var join = await RelayService.Instance.JoinAllocationAsync(code);
            var endpoint = FindEndpoint(join.ServerEndpoints);
            return new RelayServerData(endpoint.Host, (ushort)endpoint.Port, join.AllocationIdBytes,
                join.ConnectionData, join.HostConnectionData, join.Key, endpoint.Secure);
        }

        private static Unity.Services.Relay.Models.RelayServerEndpoint FindEndpoint(
            System.Collections.Generic.IEnumerable<Unity.Services.Relay.Models.RelayServerEndpoint> endpoints)
        {
            if (endpoints != null)
                foreach (var e in endpoints)
                    if (e != null && e.ConnectionType == ConnectionType) return e;
            throw new InvalidOperationException("중계 서버 주소를 받지 못했어요.");
        }

        // 사람이 읽을 실패 이유 (자주 나는 것만 풀어 쓴다)
        public static string Explain(Exception ex)
        {
            var inner = ex is AggregateException agg && agg.InnerException != null ? agg.InnerException : ex;
            string text = inner.Message ?? "";
            if (inner is RelayServiceException)
            {
                if (text.IndexOf("join code", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "초대 코드를 찾을 수 없어요. 코드가 맞는지, 호스트가 방을 열어 두었는지 확인하세요.";
                if (text.IndexOf("rate", StringComparison.OrdinalIgnoreCase) >= 0) return "잠시 뒤 다시 해 주세요 (요청이 너무 잦아요).";
            }
            if (inner is RequestFailedException || inner is ServicesInitializationException)
            {
                if (text.IndexOf("project", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("cloud", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "게임이 Unity 온라인 서비스에 연결되지 않았어요 (만든 사람이 할 일). " + text;
                return "인터넷 연결을 확인하세요. " + text;
            }
            return text;
        }
    }
}
