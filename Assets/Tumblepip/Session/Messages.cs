using System;
using System.Collections.Generic;
using System.IO;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    internal enum MessageType : byte
    {
        // From a guest
        Hello,
        Press,
        Release,
        Leave,

        // From the host
        Refused,
        Lobby,
        State,

        // Both, so that each notices when the other is gone
        Ping,
    }

    /// <summary>Builds and reads the messages between host and guests.</summary>
    internal static class Messages
    {
        public static readonly byte[] Ping = Build(MessageType.Ping, w => { });
        public static readonly byte[] Release = Build(MessageType.Release, w => { });

        public static readonly byte[] Leave = Build(MessageType.Leave, w => { });

        /// <param name="token">From the lobby message, to get one's place back. 0 for someone new.</param>
        public static byte[] Hello(string name, ulong token, Look look) => Build(MessageType.Hello, w =>
        {
            w.Write(Lan.Version);
            w.Write(name);
            w.Write(token);
            w.Write(look.ToByte());
        });

        public static byte[] Press(Direction d) => Build(MessageType.Press, w => w.Write((byte)d));

        public static byte[] Refused(CloseReason reason) =>
            Build(MessageType.Refused, w => w.Write((byte)reason));

        public static byte[] Lobby(int yourId, ulong token, GameMode mode, IReadOnlyList<Seat> seats) =>
            Build(MessageType.Lobby, w =>
            {
                w.Write((byte)yourId);
                w.Write(token);
                w.Write((byte)mode);
                WriteSeats(w, seats);
            });

        public static byte[] State(Game game, bool paused, IReadOnlyList<Seat> seats,
            IReadOnlyList<DiceMatched> matches) => Build(MessageType.State, w =>
        {
            w.Write(paused);
            WriteSeats(w, seats);
            game.Write(w);
            w.Write((byte)matches.Count);
            foreach (var m in matches)
            {
                w.Write((byte)m.PlayerId);
                w.Write((byte)m.X);
                w.Write((byte)m.Y);
                w.Write((ushort)m.Chain);
                w.Write(m.Points);
                w.Write((byte)m.DieIds.Count);
                foreach (var id in m.DieIds) w.Write(id);
            }
        });

        public static List<DiceMatched> ReadMatches(BinaryReader r)
        {
            var matches = new List<DiceMatched>();
            for (var n = r.ReadByte(); n > 0; n--)
            {
                int player = r.ReadByte(), x = r.ReadByte(), y = r.ReadByte(), chain = r.ReadUInt16();
                var points = r.ReadInt32();
                var ids = new int[r.ReadByte()];
                for (var i = 0; i < ids.Length; i++) ids[i] = r.ReadInt32();
                matches.Add(new DiceMatched(player, x, y, ids, chain, points));
            }
            return matches;
        }

        public static List<Seat> ReadSeats(BinaryReader r)
        {
            var seats = new List<Seat>();
            for (var n = r.ReadByte(); n > 0; n--)
                seats.Add(new Seat(r.ReadByte(), PlayerName.Clean(r.ReadString()), r.ReadBoolean(), Look.FromByte(r.ReadByte())));
            return seats;
        }

        /// <summary>Returns false if the message is damaged.</summary>
        public static bool TryRead(byte[] message, Action<MessageType, BinaryReader> read)
        {
            try
            {
                var r = new BinaryReader(new MemoryStream(message));
                read((MessageType)r.ReadByte(), r);
                return true;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException)
            {
                return false;
            }
        }

        private static void WriteSeats(BinaryWriter w, IReadOnlyList<Seat> seats)
        {
            w.Write((byte)seats.Count);
            foreach (var seat in seats)
            {
                w.Write((byte)seat.Id);
                w.Write(seat.Name);
                w.Write(seat.IsAway);
                w.Write(seat.Look.ToByte());
            }
        }

        private static byte[] Build(MessageType type, Action<BinaryWriter> write)
        {
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write((byte)type);
            write(w);
            return stream.ToArray();
        }
    }

    /// <summary>A connection that pings and notices when the other side went silent.</summary>
    internal sealed class Link : IDisposable
    {
        private const float PingSeconds = 1;
        private const float SilenceSeconds = 8;

        /// <summary>Per frame, so that a flood can't stop the app. Usually there is one or two.</summary>
        private const int MaxMessages = 100;

        private readonly Connection _connection;
        private float _sincePing;
        private float _silence;

        public Link(Connection connection) => _connection = connection;

        public bool IsLost { get; private set; }

        public void Send(byte[] message) => _connection.Send(message);

        public void Update(float seconds, Action<MessageType, BinaryReader> read)
        {
            // A long frame, for example after a pause, says nothing about the other side.
            _silence += Math.Min(seconds, 0.25f);
            _sincePing += seconds;
            if (_sincePing >= PingSeconds)
            {
                _sincePing = 0;
                Send(Messages.Ping);
            }
            var isClosed = _connection.IsClosed;
            for (var i = 0; i < MaxMessages; i++)
            {
                if (!_connection.TryReceive(out var message))
                {
                    // Only now, because the last messages may say why it closed.
                    if (isClosed) IsLost = true;
                    break;
                }
                _silence = 0;
                if (Messages.TryRead(message, read)) continue;
                IsLost = true;
                break;
            }
            if (_silence > SilenceSeconds) IsLost = true;
        }

        public void Dispose() => _connection.Dispose();
    }
}
