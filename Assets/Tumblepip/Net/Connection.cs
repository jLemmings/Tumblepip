using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;

namespace Tumblepip.Net
{
    /// <summary>
    /// Sends and receives whole messages over TCP. The socket is used on
    /// background threads; everything public is for the main thread.
    /// </summary>
    public sealed class Connection : IDisposable
    {
        /// <summary>A snapshot is about 1.5 kB. More than this isn't ours.</summary>
        private const int MaxMessage = 16 * 1024;

        /// <summary>About four seconds of a game for someone who stopped reading.</summary>
        private const int MaxWaiting = 120;

        /// <summary>
        /// Bytes that may wait for the main thread: about 20 seconds of a game.
        /// Whoever sends more fills the memory of this phone.
        /// </summary>
        private const int MaxUnread = 1024 * 1024;

        /// <summary>What a message costs in addition to its content.</summary>
        private const int MessageCost = 64;

        private readonly TcpClient _client;
        private readonly ConcurrentQueue<byte[]> _received = new ConcurrentQueue<byte[]>();
        private readonly BlockingCollection<byte[]> _toSend = new BlockingCollection<byte[]>(MaxWaiting);
        private int _closed;
        private int _unread;

        public Connection(TcpClient client)
        {
            _client = client;
            _client.NoDelay = true;
            _client.SendTimeout = 5000;
            Start(ReadLoop);
            Start(WriteLoop);
        }

        /// <summary>Messages may still be waiting after it closed.</summary>
        public bool IsClosed => Volatile.Read(ref _closed) != 0;

        public bool TryReceive(out byte[] message)
        {
            if (!_received.TryDequeue(out message)) return false;
            Interlocked.Add(ref _unread, -(message.Length + MessageCost));
            return true;
        }

        public void Send(byte[] message)
        {
            if (IsClosed) return;
            try
            {
                if (!_toSend.TryAdd(message)) Close();
            }
            catch (InvalidOperationException)
            {
                // It is closing.
            }
        }

        /// <summary>Sends what is waiting and then closes.</summary>
        public void Dispose() => _toSend.CompleteAdding();

        private static void Start(ThreadStart loop) => new Thread(loop) { IsBackground = true }.Start();

        private void ReadLoop()
        {
            try
            {
                var reader = new BinaryReader(_client.GetStream());
                while (true)
                {
                    var length = reader.ReadInt32();
                    if (length <= 0 || length > MaxMessage) break;
                    var message = reader.ReadBytes(length);
                    if (message.Length < length) break;
                    if (Interlocked.Add(ref _unread, length + MessageCost) > MaxUnread) break;
                    _received.Enqueue(message);
                }
            }
            catch (Exception e) when (IsDisconnect(e))
            {
            }
            Close();
        }

        private void WriteLoop()
        {
            try
            {
                var stream = _client.GetStream();
                foreach (var message in _toSend.GetConsumingEnumerable())
                {
                    // One write, so that it isn't split into two packets.
                    var frame = new byte[message.Length + 4];
                    BitConverter.GetBytes(message.Length).CopyTo(frame, 0);
                    message.CopyTo(frame, 4);
                    stream.Write(frame, 0, frame.Length);
                }
            }
            catch (Exception e) when (IsDisconnect(e))
            {
            }
            Close();
        }

        private void Close()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            _toSend.CompleteAdding();
            _client.Close();
        }

        private static bool IsDisconnect(Exception e) =>
            e is IOException || e is SocketException || e is ObjectDisposedException
            || e is InvalidOperationException;
    }
}
