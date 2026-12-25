using System;
using System.Collections.Generic;
using System.Linq;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    /// <summary>Runs the game on this phone for everyone who joined over Wi-Fi.</summary>
    public sealed class HostSession : LocalSession
    {
        private static readonly List<DiceMatched> NoMatches = new List<DiceMatched>();

        private readonly LanHost _host;
        private readonly string _name;
        private readonly List<Guest> _guests = new List<Guest>();
        private List<Seat> _seats = new List<Seat>();

        public HostSession(string name, LanHost host) : base(name)
        {
            _name = PlayerName.Clean(name);
            _host = host;
            Mode = GameMode.Versus;
            RosterChanged();
        }

        public override IReadOnlyList<Seat> Seats => _seats;
        public int Port => _host.Port;
        public bool CanStart => _seats.Count >= 2 && Phase != SessionPhase.Playing;

        public void SetMode(GameMode mode)
        {
            Mode = mode;
            if (Phase == SessionPhase.Lobby) SendLobby();
        }

        public override void StartGame(uint seed, GameConfig config = null)
        {
            if (!CanStart) return;
            base.StartGame(seed, config);
            _host.Advertise(null);
            Broadcast(NoMatches);
        }

        public void BackToLobby()
        {
            Phase = SessionPhase.Lobby;
            RosterChanged();
        }

        public override void SetPaused(bool paused)
        {
            base.SetPaused(paused);
            if (Phase == SessionPhase.Playing) Broadcast(NoMatches);
        }

        public override void Update(float seconds)
        {
            if (Phase == SessionPhase.Closed) return;
            while (_host.TryAccept(out var connection)) _guests.Add(new Guest(connection));
            foreach (var guest in _guests.ToList())
            {
                guest.Link.Update(seconds, (type, r) => Read(guest, type, r));
                if (guest.Link.IsLost || guest.IsRefused) Remove(guest);
            }
            base.Update(seconds);
        }

        public override void Dispose()
        {
            if (Phase == SessionPhase.Closed) return;
            foreach (var guest in _guests)
            {
                guest.Link.Send(Messages.Refused(CloseReason.HostLeft));
                guest.Link.Dispose();
            }
            _guests.Clear();
            _host.Dispose();
            base.Dispose();
        }

        protected override void Stepped(List<DiceMatched> matches) => Broadcast(matches);

        private void Read(Guest guest, MessageType type, System.IO.BinaryReader r)
        {
            switch (type)
            {
                case MessageType.Hello when guest.Id == null:
                    // Read the version first: the rest may differ between versions.
                    if (r.ReadByte() != Lan.Version) Refuse(guest, CloseReason.DifferentVersion);
                    else if (Phase != SessionPhase.Lobby) Refuse(guest, CloseReason.AlreadyPlaying);
                    else if (_seats.Count >= Game.MaxPlayers) Refuse(guest, CloseReason.GameFull);
                    else
                    {
                        guest.Name = PlayerName.Clean(r.ReadString());
                        guest.Id = Enumerable.Range(1, Game.MaxPlayers - 1).First(id => _seats.All(s => s.Id != id));
                        RosterChanged();
                    }
                    break;
                case MessageType.Press when guest.Id != null:
                    var direction = r.ReadByte();
                    if (direction < Directions.All.Length) Press(guest.Id.Value, (Direction)direction);
                    break;
                case MessageType.Release when guest.Id != null:
                    Release(guest.Id.Value);
                    break;
            }
        }

        private static void Refuse(Guest guest, CloseReason reason)
        {
            guest.Link.Send(Messages.Refused(reason));
            guest.IsRefused = true;
        }

        private void Remove(Guest guest)
        {
            guest.Link.Dispose();
            _guests.Remove(guest);
            if (guest.Id == null) return;
            if (Phase == SessionPhase.Playing) Game.RemovePlayer(guest.Id.Value);
            RosterChanged();
        }

        private void RosterChanged()
        {
            _seats = _guests.Where(g => g.Id != null).Select(g => new Seat(g.Id.Value, g.Name))
                .Prepend(new Seat(0, _name)).OrderBy(s => s.Id).ToList();
            if (Phase != SessionPhase.Lobby) return;
            _host.Advertise(_seats.Count < Game.MaxPlayers ? new Advert(_name, _seats.Count) : null);
            SendLobby();
        }

        private void SendLobby()
        {
            foreach (var guest in _guests.Where(g => g.Id != null))
                guest.Link.Send(Messages.Lobby(guest.Id.Value, Mode, _seats));
        }

        private void Broadcast(List<DiceMatched> matches)
        {
            var state = Messages.State(Game, IsPaused, _seats, matches);
            foreach (var guest in _guests.Where(g => g.Id != null)) guest.Link.Send(state);
        }

        private sealed class Guest
        {
            public Guest(Connection connection) => Link = new Link(connection);

            public Link Link { get; }

            /// <summary>Null until they said hello.</summary>
            public int? Id;
            public string Name;
            public bool IsRefused;
        }
    }
}
