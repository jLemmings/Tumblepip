using System;
using System.Collections.Generic;
using System.IO;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    /// <summary>Shows a game that runs on the host's phone.</summary>
    public sealed class GuestSession : MatchSession
    {
        private readonly Link _link;
        private List<Seat> _seats = new List<Seat>();
        private float _sinceState;

        public GuestSession(string name, Connection connection)
        {
            _link = new Link(connection);
            _link.Send(Messages.Hello(PlayerName.Clean(name)));
            Phase = SessionPhase.Joining;
        }

        public override IReadOnlyList<Seat> Seats => _seats;

        public override void Press(Direction direction)
        {
            if (Phase == SessionPhase.Playing) _link.Send(Messages.Press(direction));
        }

        public override void Release()
        {
            if (Phase == SessionPhase.Playing) _link.Send(Messages.Release);
        }

        public override void Update(float seconds)
        {
            if (Phase == SessionPhase.Closed) return;
            _sinceState += seconds;
            _link.Update(seconds, Read);
            if (_link.IsLost && Phase != SessionPhase.Closed) Close(CloseReason.ConnectionLost);
            Fraction = Phase == SessionPhase.Playing
                ? Math.Min(1, _sinceState * GameConfig.TicksPerSecond)
                : 1;
        }

        public override void Dispose() => Close(CloseReason.None);

        private void Close(CloseReason reason)
        {
            if (Phase == SessionPhase.Closed) return;
            ClosedBecause = reason;
            Phase = SessionPhase.Closed;
            _link.Dispose();
        }

        private void Read(MessageType type, BinaryReader r)
        {
            if (Phase == SessionPhase.Closed) return;
            switch (type)
            {
                case MessageType.Refused:
                    Close((CloseReason)r.ReadByte());
                    break;
                case MessageType.Lobby:
                    LocalPlayerId = r.ReadByte();
                    Mode = (GameMode)r.ReadByte();
                    _seats = Messages.ReadSeats(r);
                    IsPaused = false;
                    Phase = SessionPhase.Lobby;
                    break;
                case MessageType.State:
                    IsPaused = r.ReadBoolean();
                    _seats = Messages.ReadSeats(r);
                    Game = Game.Read(r);
                    Mode = Game.Config.Mode;
                    Phase = Game.IsOver ? SessionPhase.Over : SessionPhase.Playing;
                    _sinceState = 0;
                    foreach (var match in Messages.ReadMatches(r)) RaiseMatched(match);
                    break;
            }
        }
    }
}
