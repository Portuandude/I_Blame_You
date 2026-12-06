using System;
using System.Collections.Generic;
using IBlameYou.Net;
using NUnit.Framework;

namespace IBlameYou.Tests
{
    // 중계 서버(초대 코드) 전송의 순수 부분: 메시지를 작은 조각으로 잘라 보내기(ChunkSendQueue), 초대 코드 정리(InviteCode).
    public class NetRelayCoreTests
    {
        // 조각을 chunk 크기로 잘라 FrameAssembler에 넣으면 원래 메시지가 그대로 나온다.
        private static List<byte[]> SendAll(ChunkSendQueue queue, int chunk, Func<int, bool> sendSucceeds = null)
        {
            var assembler = new FrameAssembler();
            var outMessages = new List<byte[]>();
            var buffer = new byte[chunk];
            int attempt = 0;
            int guard = 0;
            while (!queue.IsEmpty)
            {
                Assert.Less(++guard, 100000, "끝나지 않는다");
                int n = queue.Peek(buffer, chunk);
                Assert.Greater(n, 0);
                if (sendSucceeds != null && !sendSucceeds(attempt++)) continue; // 창이 차서 실패: 같은 조각을 다시
                assembler.Push(buffer, 0, n, outMessages);
                queue.Advance(n);
            }
            return outMessages;
        }

        private static byte[] Bytes(int length, int seed)
        {
            var b = new byte[length];
            for (int i = 0; i < length; i++) b[i] = (byte)(i * 31 + seed);
            return b;
        }

        [Test]
        public void ChunkQueue_RebuildsMessagesAcrossChunkBoundaries()
        {
            var queue = new ChunkSendQueue();
            var sent = new[] { Bytes(1, 1), Bytes(5000, 2), Bytes(3, 3), Bytes(999, 4), Bytes(1000, 5) };
            foreach (var m in sent) queue.EnqueueMessage(m);
            long expected = 0;
            foreach (var m in sent) expected += m.Length + 4;
            Assert.AreEqual(expected, queue.PendingBytes);

            var got = SendAll(queue, 1000);
            Assert.AreEqual(sent.Length, got.Count);
            for (int i = 0; i < sent.Length; i++) CollectionAssert.AreEqual(sent[i], got[i]);
            Assert.AreEqual(0, queue.PendingBytes);
        }

        [Test]
        public void ChunkQueue_SmallMessagesShareOneChunk()
        {
            var queue = new ChunkSendQueue();
            queue.EnqueueMessage(Bytes(10, 1));
            queue.EnqueueMessage(Bytes(10, 2));
            var buffer = new byte[1000];
            Assert.AreEqual(28, queue.Peek(buffer, 1000)); // (4 + 10) × 2
        }

        [Test]
        public void ChunkQueue_FailedSendRetriesSameChunk()
        {
            var queue = new ChunkSendQueue();
            var sent = new[] { Bytes(2500, 7), Bytes(40, 8) };
            foreach (var m in sent) queue.EnqueueMessage(m);
            var got = SendAll(queue, 700, attempt => attempt % 3 != 1); // 세 번에 한 번 실패
            Assert.AreEqual(2, got.Count);
            CollectionAssert.AreEqual(sent[0], got[0]);
            CollectionAssert.AreEqual(sent[1], got[1]);
        }

        [Test]
        public void ChunkQueue_PeekDoesNotConsumeAndClearEmpties()
        {
            var queue = new ChunkSendQueue();
            queue.EnqueueMessage(Bytes(50, 1));
            var a = new byte[20];
            var b = new byte[20];
            queue.Peek(a, 20);
            queue.Peek(b, 20);
            CollectionAssert.AreEqual(a, b);
            queue.Advance(20);
            Assert.AreEqual(34, queue.PendingBytes);
            queue.Clear();
            Assert.IsTrue(queue.IsEmpty);
            Assert.AreEqual(0, queue.PendingBytes);
            Assert.AreEqual(0, queue.Peek(a, 20));
        }

        [Test]
        public void ChunkQueue_AdvanceMoreThanPendingThrows()
        {
            var queue = new ChunkSendQueue();
            queue.EnqueueMessage(Bytes(3, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Advance(8));
        }

        [Test]
        public void InviteCode_NormalizesPastedText()
        {
            Assert.AreEqual("K7Q2MX", InviteCode.Normalize("  k7q-2mx\n"));
            Assert.IsTrue(InviteCode.IsValid(InviteCode.Normalize("k7 q2 mx")));
            Assert.AreEqual("", InviteCode.Normalize(null));
        }

        [Test]
        public void InviteCode_RejectsWrongShape()
        {
            Assert.IsFalse(InviteCode.IsValid(""));
            Assert.IsFalse(InviteCode.IsValid("ABC12"));          // 짧다
            Assert.IsFalse(InviteCode.IsValid("ABCDEFGHIJKLM"));  // 길다
            Assert.IsFalse(InviteCode.IsValid(InviteCode.Normalize("코드ABCD"))); // 한글
            Assert.IsFalse(InviteCode.IsValid("ABC.12"));
            Assert.IsTrue(InviteCode.IsValid("ABC123"));
        }
    }
}
