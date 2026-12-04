using System;
using System.Collections.Generic;

namespace IBlameYou.Net
{
    // 메시지(길이 머리 붙인 것)들을 한 줄의 바이트 흐름으로 보고, 앞에서부터 조각을 잘라 보낸다. 순수 C#.
    // 중계(Relay) 전송은 한 번에 작은 패킷만 보낼 수 있고, 신뢰 전송 창이 차면 "나중에"가 된다:
    //   Peek로 다음 조각을 보고 → 보내기에 성공하면 Advance, 실패하면 그대로 두었다가 다음 프레임에 같은 조각을 다시 보낸다.
    // 받는 쪽은 조각을 차례로 FrameAssembler에 넣으면 메시지 경계가 되살아난다 (TCP와 같은 모양).
    public sealed class ChunkSendQueue
    {
        private readonly Queue<byte[]> queue = new Queue<byte[]>();
        private int headOffset; // 맨 앞 메시지에서 이미 보낸 바이트
        private long pending;

        public long PendingBytes => pending;
        public bool IsEmpty => queue.Count == 0;

        // 길이 머리를 붙여 넣는다 (FrameAssembler.Frame).
        public void EnqueueMessage(byte[] message) => EnqueueFramed(FrameAssembler.Frame(message));

        public void EnqueueFramed(byte[] framed)
        {
            if (framed == null || framed.Length == 0) return;
            queue.Enqueue(framed);
            pending += framed.Length;
        }

        // 다음 조각을 dest에 maxBytes까지 복사하고 그 길이를 돌려준다 (없으면 0). 아직 빼지 않는다.
        // 한 조각에 여러 메시지의 끝과 시작이 함께 들어갈 수 있다 (작은 입력·핑을 한 패킷에 모은다).
        public int Peek(byte[] dest, int maxBytes)
        {
            if (dest == null) throw new ArgumentNullException(nameof(dest));
            int limit = Math.Min(maxBytes, dest.Length);
            int written = 0;
            int skip = headOffset;
            foreach (var framed in queue)
            {
                if (written >= limit) break;
                int take = Math.Min(framed.Length - skip, limit - written);
                Buffer.BlockCopy(framed, skip, dest, written, take);
                written += take;
                skip = 0;
            }
            return written;
        }

        // 앞에서 count바이트를 보냈다.
        public void Advance(int count)
        {
            if (count < 0 || count > pending) throw new ArgumentOutOfRangeException(nameof(count));
            pending -= count;
            while (count > 0)
            {
                var head = queue.Peek();
                int left = head.Length - headOffset;
                if (count < left)
                {
                    headOffset += count;
                    return;
                }
                count -= left;
                queue.Dequeue();
                headOffset = 0;
            }
        }

        public void Clear()
        {
            queue.Clear();
            headOffset = 0;
            pending = 0;
        }
    }
}
