using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    /// <summary>Shows a game that runs on the host's phone.</summary>
    public sealed class GuestSession : MatchSession
    {
        /// <summary>A bit longer than the host keeps the place.</summary>
        private const float GiveUpSeconds = 35;
        private const float RetrySeconds = 1;

        private readonly string _name;
        private readonly IPEndPoint _host;
        private readonly Look _look;
        private Link _link;
        private Task<Connection> _connecting;
        private ulong _token;
        private float _away;
        private float _retryIn;
        private List<Seat> _seats = new List<Seat>();
        private float _sinceState;

        /// <param name="host">Where to connect again after losing the connection. Null gives up at once.</param>
        public GuestSession(string name, Connection connection, IPEndPoint host = null, Look look = default)
        {
            _name = PlayerName.Clean(name);
            _host = host;
            _look = look;
            _link = new Link(connection);
            _link.Send(Messages.Hello(_name, 0, _look));
            Phase = SessionPhase.Joining;
        }

        public override IReadOnlyList<Seat> Seats => _seats;

        public override void Press(Direction direction)
        {
            if (Phase == SessionPhase.Playing) _link?.Send(Messages.Press(direction));
        }

        public override void Release()
        {
            if (Phase == SessionPhase.Playing) _link?.Send(Messages.Release);
        }

        public override void Update(float seconds)
        {
            if (Phase == SessionPhase.Closed) return;
            _sinceState += seconds;
            _link?.Update(seconds, Read);
            if (Phase == SessionPhase.Closed) return;
            if (_link != null && _link.IsLost)
            {
                _link.Dispose();
                _link = null;
                if (_host == null || _token == 0)
                {
                    Close(CloseReason.ConnectionLost);
                    return;
                }
                IsReconnecting = true;
            }
            if (IsReconnecting) Reconnect(seconds);
            Fraction = Phase == SessionPhase.Playing
                ? Math.Min(1, _sinceState * GameConfig.TicksPerSecond)
                : 1;
        }

        public override void Dispose()
        {
            // So that the host doesn't wait for us.
            _link?.Send(Messages.Leave);
            Close(CloseReason.None);
        }

        private void Reconnect(float seconds)
        {
            // The app may have been in the background, which doesn't count.
            _away += Math.Min(seconds, 0.25f);
            if (_away > GiveUpSeconds)
            {
                Close(CloseReason.ConnectionLost);
                return;
            }
            // Connected again, but the host hasn't answered yet.
            if (_link != null) return;
            _retryIn -= seconds;
            if (_connecting == null)
            {
                if (_retryIn > 0) return;
                _retryIn = RetrySeconds;
                _connecting = Lan.Connect(_host, 3000);
            }
            if (!_connecting.IsCompleted) return;
            var connection = _connecting.Status == TaskStatus.RanToCompletion ? _connecting.Result : null;
            _connecting = null;
            if (connection == null) return;
            _link = new Link(connection);
            _link.Send(Messages.Hello(_name, _token, _look));
        }

        private void Reconnected()
        {
            IsReconnecting = false;
            _away = 0;
        }

        private void Close(CloseReason reason)
        {
            if (Phase == SessionPhase.Closed) return;
            ClosedBecause = reason;
            Phase = SessionPhase.Closed;
            IsReconnecting = false;
            _link?.Dispose();
            // An attempt that still succeeds must not stay open.
            _connecting?.ContinueWith(t => t.Result?.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
        }

        private void Read(MessageType type, BinaryReader r)
        {
            if (Phase == SessionPhase.Closed) return;
            switch (type)
            {
                case MessageType.Refused:
                    var reason = (CloseReason)r.ReadByte();
                    // The host didn't keep our place.
                    Close(IsReconnecting && reason == CloseReason.AlreadyPlaying ? CloseReason.ConnectionLost : reason);
                    break;
                case MessageType.Lobby:
                    LocalPlayerId = r.ReadByte();
                    _token = r.ReadUInt64();
                    Mode = (GameMode)r.ReadByte();
                    _seats = Messages.ReadSeats(r);
                    IsPaused = false;
                    Phase = SessionPhase.Lobby;
                    Reconnected();
                    break;
                case MessageType.State:
                    IsPaused = r.ReadBoolean();
                    _seats = Messages.ReadSeats(r);
                    var game = Game.Read(r);
                    var matches = Messages.ReadMatches(r);
                    // Nothing is shown unless all of it could be read.
                    Game = game;
                    Mode = Game.Config.Mode;
                    Phase = Game.IsOver ? SessionPhase.Over : SessionPhase.Playing;
                    _sinceState = 0;
                    Reconnected();
                    foreach (var match in matches) RaiseMatched(match);
                    break;
            }
        }
    }
}
