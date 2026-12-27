using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    /// <summary>Runs the game on this phone for everyone who joined over Wi-Fi.</summary>
    public sealed class HostSession : LocalSession
    {
        private static readonly List<DiceMatched> NoMatches = new List<DiceMatched>();

        /// <summary>How long someone who lost the connection keeps their place.</summary>
        private const float KeepSeconds = 30;

        /// <summary>How long a new connection has to say hello.</summary>
        private const float HelloSeconds = 5;

        private readonly LanHost _host;
        private readonly string _name;
        private Look _look;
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

        public override void Wear(Look look)
        {
            _look = look;
            RosterChanged();
        }

        public void SetMode(GameMode mode)
        {
            Mode = mode;
            if (Phase == SessionPhase.Lobby) SendLobby();
        }

        /// <summary>Lets the computer play along.</summary>
        public void AddBot(BotLevel level)
        {
            if (Phase != SessionPhase.Lobby || _seats.Count >= Game.MaxPlayers) return;
            SetBot(FreeId(), level);
            RosterChanged();
        }

        /// <param name="level">Null removes it.</param>
        public void ChangeBot(int id, BotLevel? level)
        {
            if (Phase != SessionPhase.Lobby || !Bots.ContainsKey(id)) return;
            SetBot(id, level);
            RosterChanged();
        }

        public override void StartGame(uint seed, GameConfig config = null)
        {
            ForgetAway();
            if (!CanStart) return;
            base.StartGame(seed, config);
            _host.Advertise(null);
            Broadcast(NoMatches);
        }

        public void BackToLobby()
        {
            Phase = SessionPhase.Lobby;
            ForgetAway();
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
                if (guest.Link == null)
                {
                    // A long frame, for example after a pause, isn't their fault.
                    guest.Away += Math.Min(seconds, 0.25f);
                    if (guest.Away > KeepSeconds) Remove(guest);
                    continue;
                }
                guest.Link.Update(seconds, (type, r) => Read(guest, type, r));
                if (guest.Id == null) guest.Unknown += Math.Min(seconds, 0.25f);
                if (guest.IsGone || guest.Unknown > HelloSeconds) Remove(guest);
                else if (guest.Link.IsLost) Lost(guest);
            }
            base.Update(seconds);
        }

        public override void Dispose()
        {
            if (Phase == SessionPhase.Closed) return;
            foreach (var guest in _guests)
            {
                guest.Link?.Send(Messages.Refused(CloseReason.HostLeft));
                guest.Link?.Dispose();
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
                    if (r.ReadByte() != Lan.Version)
                    {
                        Refuse(guest, CloseReason.DifferentVersion);
                        break;
                    }
                    var name = PlayerName.Clean(r.ReadString());
                    var token = r.ReadUInt64();
                    var look = Look.FromByte(r.ReadByte());
                    var known = token == 0 ? null : _guests.Find(g => g.Id != null && g.Token == token);
                    if (known != null) Return(known, guest);
                    else if (Phase != SessionPhase.Lobby) Refuse(guest, CloseReason.AlreadyPlaying);
                    else if (_seats.Count >= Game.MaxPlayers) Refuse(guest, CloseReason.GameFull);
                    else
                    {
                        guest.Name = name;
                        guest.Token = NewToken();
                        guest.Look = look;
                        guest.Id = FreeId();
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
                case MessageType.Leave:
                    guest.IsGone = true;
                    break;
            }
        }

        private static void Refuse(Guest guest, CloseReason reason)
        {
            guest.Link.Send(Messages.Refused(reason));
            guest.IsGone = true;
        }

        private int FreeId() => Enumerable.Range(1, Game.MaxPlayers - 1).First(id => _seats.All(s => s.Id != id));

        /// <summary>Unpredictable, so that nobody can take another player's place.</summary>
        private static ulong NewToken()
        {
            var bytes = new byte[8];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return Math.Max(1, BitConverter.ToUInt64(bytes, 0));
        }

        /// <summary>During a game, the player stands still and may come back.</summary>
        private void Lost(Guest guest)
        {
            if (guest.Id == null || Phase == SessionPhase.Lobby)
            {
                Remove(guest);
                return;
            }
            guest.Link.Dispose();
            guest.Link = null;
            guest.Away = 0;
            Release(guest.Id.Value);
            RosterChanged();
        }

        /// <summary>
        /// Moves a new connection to the place it belongs to. That may still
        /// have its old one: we can notice a lost connection later than they do.
        /// </summary>
        private void Return(Guest place, Guest connected)
        {
            place.Link?.Dispose();
            place.Link = connected.Link;
            _guests.Remove(connected);
            RosterChanged();
            if (Phase != SessionPhase.Lobby) place.Link.Send(Messages.State(Game, IsPaused, _seats, NoMatches));
        }

        private void ForgetAway()
        {
            foreach (var guest in _guests.Where(g => g.Link == null).ToList()) Remove(guest);
        }

        private void Remove(Guest guest)
        {
            guest.Link?.Dispose();
            _guests.Remove(guest);
            if (guest.Id == null) return;
            if (Phase == SessionPhase.Playing) Game.RemovePlayer(guest.Id.Value);
            RosterChanged();
        }

        private void RosterChanged()
        {
            _seats = _guests.Where(g => g.Id != null).Select(g => new Seat(g.Id.Value, g.Name, g.Link == null, g.Look))
                .Concat(Bots.Keys.Select(id => new Seat(id, BotName(id))))
                .Prepend(new Seat(0, _name, false, _look)).OrderBy(s => s.Id).ToList();
            if (Phase != SessionPhase.Lobby) return;
            _host.Advertise(_seats.Count < Game.MaxPlayers ? new Advert(_name, _seats.Count) : null);
            SendLobby();
        }

        private void SendLobby()
        {
            foreach (var guest in _guests.Where(g => g.Id != null))
                guest.Link?.Send(Messages.Lobby(guest.Id.Value, guest.Token, Mode, _seats));
        }

        private void Broadcast(List<DiceMatched> matches)
        {
            var state = Messages.State(Game, IsPaused, _seats, matches);
            foreach (var guest in _guests.Where(g => g.Id != null)) guest.Link?.Send(state);
        }

        private sealed class Guest
        {
            public Guest(Connection connection) => Link = new Link(connection);

            /// <summary>Null while the connection is lost.</summary>
            public Link Link;
            public float Away;

            /// <summary>Seconds without a hello.</summary>
            public float Unknown;
            public ulong Token;

            /// <summary>Null until they said hello.</summary>
            public int? Id;
            public string Name;
            public Look Look;

            /// <summary>Left or was refused.</summary>
            public bool IsGone;
        }
    }
}
