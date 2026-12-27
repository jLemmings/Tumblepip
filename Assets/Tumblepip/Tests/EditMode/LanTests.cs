using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using Tumblepip.Domain;
using Tumblepip.Net;
using Tumblepip.Session;

namespace Tumblepip.Tests
{
    /// <summary>Uses real sockets, but only within this computer.</summary>
    public class LanTests
    {
        private readonly List<IDisposable> _open = new List<IDisposable>();
        private LanHost _lan;
        private HostSession _host;

        [SetUp]
        public void SetUp()
        {
            _lan = new LanHost(0, 0);
            _host = new HostSession("Anna", _lan);
            _open.Add(_host);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _open) item.Dispose();
            _open.Clear();
        }

        [Test]
        public void EveryoneSeesWhatTheOthersWear()
        {
            Look anna = new Look(Hat.Crown, Leaves.Gold), ben = new Look(Hat.Straw, Leaves.Blossom);
            _host.Wear(anna);
            var guest = new GuestSession("Ben", Connect(), null, ben);
            _open.Add(guest);
            Until(() => guest.Phase == SessionPhase.Lobby && guest.Seats.Count == 2, "joining");
            foreach (var seats in new[] { _host.Seats, guest.Seats })
                Assert.That(seats.Select(s => s.Look), Is.EqualTo(new[] { anna, ben }));
            _host.StartGame(1);
            Until(() => guest.Phase == SessionPhase.Playing, "starting");
            Assert.That(guest.Seats.Select(s => s.Look), Is.EqualTo(new[] { anna, ben }));
        }

        private Connection Connect()
        {
            var connection = Lan.Connect(new IPEndPoint(IPAddress.Loopback, _lan.Port)).Result;
            Assert.That(connection, Is.Not.Null);
            return connection;
        }

        private GuestSession Join(string name)
        {
            var guest = new GuestSession(name, Connect());
            _open.Add(guest);
            return guest;
        }

        /// <summary>A guest that knows where to connect again, and the connection to cut.</summary>
        private (GuestSession Guest, Connection Line) JoinForGood(string name)
        {
            var line = Connect();
            var guest = new GuestSession(name, line, new IPEndPoint(IPAddress.Loopback, _lan.Port));
            _open.Add(guest);
            Until(() => guest.Phase == SessionPhase.Lobby, "joining");
            return (guest, line);
        }

        /// <summary>Runs all sessions until something is true.</summary>
        private void Until(Func<bool> condition, string what, float speed = 1)
        {
            var clock = Stopwatch.StartNew();
            while (!condition())
            {
                if (clock.ElapsedMilliseconds > 5000) Assert.Fail($"Timed out: {what}");
                foreach (var session in _open.OfType<MatchSession>()) session.Update(0.01f * speed);
                Thread.Sleep(2);
            }
        }

        private GuestSession JoinAndStart(GameMode mode = GameMode.Versus, GameConfig config = null)
        {
            var guest = Join("Ben");
            Until(() => guest.Phase == SessionPhase.Lobby, "joining");
            _host.SetMode(mode);
            _host.StartGame(5, config);
            Until(() => guest.Phase == SessionPhase.Playing, "starting");
            return guest;
        }

        [Test]
        public void GuestsAppearInEveryonesLobby()
        {
            var ben = Join("Ben");
            Until(() => ben.Phase == SessionPhase.Lobby, "Ben joining");
            var cem = Join("Cem");
            Until(() => ben.Seats.Count == 3 && cem.Seats.Count == 3, "seats");
            Assert.That(ben.Seats.Select(s => s.Name), Is.EqualTo(new[] { "Anna", "Ben", "Cem" }));
            Assert.That(ben.LocalPlayerId, Is.EqualTo(1));
            Assert.That(cem.LocalPlayerId, Is.EqualTo(2));
        }

        [Test]
        public void TheHostCannotStartAlone() => Assert.That(_host.CanStart, Is.False);

        [Test]
        public void AGuestCanMoveAndBothSeeIt()
        {
            var guest = JoinAndStart();
            var before = _host.Game.PlayerById(1);
            var (x, y) = (before.X, before.Y);
            // Player 1 starts in the top right corner.
            guest.Press(Direction.West);
            guest.Release();
            Until(() => guest.Game.PlayerById(1).X == x - 1, "moving");
            Assert.That(_host.Game.PlayerById(1).X, Is.EqualTo(x - 1));
            Assert.That(guest.Game.PlayerById(1).Y, Is.EqualTo(y));
        }

        [Test]
        public void GuestsSeeMatchesAndScores()
        {
            // On this board, player 1 rolls next to the other die. Look for a
            // start where both then show a 2.
            var config = new GameConfig { Mode = GameMode.Versus, Width = 2, Height = 2, InitialDice = 2, SpawnTicks = 0 };
            bool Matches(uint candidate)
            {
                var game = Game.Create(candidate, new[] { 0, 1 }, config);
                return game.DieAt(0, 1).Orientation.Top == 2 && game.DieAt(1, 0).Orientation.Roll(Direction.West).Top == 2;
            }
            var seed = (uint)Enumerable.Range(1, 10000).First(i => Matches((uint)i));

            var guest = Join("Ben");
            Until(() => guest.Phase == SessionPhase.Lobby, "joining");
            _host.StartGame(seed, config);
            Until(() => guest.Phase == SessionPhase.Playing, "starting");
            var seen = new List<DiceMatched>();
            guest.Matched += seen.Add;
            guest.Press(Direction.West);
            guest.Release();
            Until(() => seen.Count > 0, "matching");

            Assert.That(seen, Has.Count.EqualTo(1));
            Assert.That((seen[0].PlayerId, seen[0].X, seen[0].Y), Is.EqualTo((1, 0, 0)));
            Assert.That(seen[0].DieIds, Is.EquivalentTo(_host.Game.Dice.Select(d => d.Id)));
            Assert.That(seen[0].Points, Is.GreaterThan(0));
            Assert.That(guest.Game.PlayerById(1).Score, Is.EqualTo(seen[0].Points));
        }

        [Test]
        public void PausingStopsTheGameForEveryone()
        {
            var guest = JoinAndStart();
            _host.SetPaused(true);
            Until(() => guest.IsPaused, "pausing");
            var tick = _host.Game.Tick;
            for (var i = 0; i < 20; i++) _host.Update(0.05f);
            Assert.That(_host.Game.Tick, Is.EqualTo(tick));
            _host.SetPaused(false);
            Until(() => !guest.IsPaused, "resuming");
        }

        [Test]
        public void EveryoneSeesTheEndAndCanPlayAgain()
        {
            var guest = JoinAndStart(config: new GameConfig { Mode = GameMode.Versus, VersusTicks = 20 });
            Until(() => guest.Phase == SessionPhase.Over, "the end");
            _host.BackToLobby();
            Until(() => guest.Phase == SessionPhase.Lobby, "the lobby");
            _host.StartGame(6);
            Until(() => guest.Phase == SessionPhase.Playing, "another game");
        }

        [Test]
        public void SomeoneWhoLeavesIsRemovedFromTheGame()
        {
            var guest = JoinAndStart();
            guest.Dispose();
            Until(() => _host.Game.Players.Count == 1, "leaving");
            Assert.That(_host.Seats, Has.Count.EqualTo(1));
        }

        [Test]
        public void SomeoneWhoLostTheConnectionGetsTheirPlaceBack()
        {
            var (ben, line) = JoinForGood("Ben");
            _host.StartGame(5);
            Until(() => ben.Phase == SessionPhase.Playing, "starting");
            line.Dispose();
            Until(() => ben.IsReconnecting, "noticing");
            Assert.That(ben.Phase, Is.EqualTo(SessionPhase.Playing));
            Until(() => !ben.IsReconnecting && _host.Seats.All(s => !s.IsAway), "coming back");
            Assert.That((ben.LocalPlayerId, _host.Seats.Count, _host.Game.Players.Count), Is.EqualTo((1, 2, 2)));
            var x = _host.Game.PlayerById(1).X;
            ben.Press(Direction.West);
            ben.Release();
            Until(() => ben.Game.PlayerById(1).X == x - 1, "moving again");
        }

        [Test]
        public void APlaceIsKeptForAWhileOnly()
        {
            var (ben, line) = JoinForGood("Ben");
            var cem = Join("Cem");
            Until(() => cem.Phase == SessionPhase.Lobby, "Cem joining");
            _host.StartGame(5);
            Until(() => ben.Phase == SessionPhase.Playing && cem.Phase == SessionPhase.Playing, "starting");
            // Ben's phone is off, so it doesn't come back.
            _open.Remove(ben);
            line.Dispose();
            Until(() => cem.Seats.Any(s => s.Name == "Ben" && s.IsAway), "everyone seeing it");
            Assert.That(_host.Game.Players, Has.Count.EqualTo(3));
            Until(() => _host.Game.Players.Count == 2, "giving up", 25);
            Assert.That(_host.Seats.Select(s => s.Name), Is.EqualTo(new[] { "Anna", "Cem" }));
        }

        [Test]
        public void AStrangerCannotTakeAPlace()
        {
            var (ben, line) = JoinForGood("Ben");
            _host.StartGame(5);
            Until(() => ben.Phase == SessionPhase.Playing, "starting");
            _open.Remove(ben);
            line.Dispose();
            Until(() => _host.Seats.Any(s => s.IsAway), "noticing");
            var stranger = Join("Ben");
            Until(() => stranger.Phase == SessionPhase.Closed, "refusing");
            Assert.That(stranger.ClosedBecause, Is.EqualTo(CloseReason.AlreadyPlaying));
            Assert.That(_host.Seats.Any(s => s.IsAway), Is.True);
        }

        [Test]
        public void GuestsGiveUpWhenTheHostIsGoneForGood()
        {
            var (ben, line) = JoinForGood("Ben");
            _host.StartGame(5);
            Until(() => ben.Phase == SessionPhase.Playing, "starting");
            _open.Remove(_host);
            _lan.Dispose();
            line.Dispose();
            Until(() => ben.Phase == SessionPhase.Closed, "giving up", 25);
            Assert.That(ben.ClosedBecause, Is.EqualTo(CloseReason.ConnectionLost));
        }

        [Test]
        public void TheComputerFillsEmptyPlaces()
        {
            _host.AddBot(BotLevel.Hard);
            var ben = Join("Ben");
            Until(() => ben.Seats.Count == 3, "joining");
            Assert.That(ben.Seats.Select(s => s.Name), Is.EqualTo(new[] { "Anna", "Bot 1", "Ben" }));
            _host.ChangeBot(1, BotLevel.Easy);
            Assert.That(_host.Bots[1], Is.EqualTo(BotLevel.Easy));
            _host.AddBot(BotLevel.Easy);
            _host.AddBot(BotLevel.Easy);
            Assert.That(_host.Seats, Has.Count.EqualTo(4));
            _host.ChangeBot(3, null);
            _host.StartGame(5);
            Until(() => ben.Phase == SessionPhase.Playing && ben.Game.PlayerById(1).Moves > 0, "the bot moving");
            Assert.That(ben.Game.Players, Has.Count.EqualTo(3));
        }

        [Test]
        public void GuestsLearnThatTheHostLeft()
        {
            var guest = JoinAndStart();
            _host.Dispose();
            Until(() => guest.Phase == SessionPhase.Closed, "closing");
            Assert.That(guest.ClosedBecause, Is.EqualTo(CloseReason.HostLeft));
        }

        [Test]
        public void NobodyCanJoinDuringAGame()
        {
            JoinAndStart();
            var late = Join("Dee");
            Until(() => late.Phase == SessionPhase.Closed, "refusing");
            Assert.That(late.ClosedBecause, Is.EqualTo(CloseReason.AlreadyPlaying));
        }

        [Test]
        public void AFifthPlayerIsRefused()
        {
            for (var i = 0; i < 3; i++) Join("Guest");
            Until(() => _host.Seats.Count == 4, "filling up");
            var fifth = Join("Eve");
            Until(() => fifth.Phase == SessionPhase.Closed, "refusing");
            Assert.That(fifth.ClosedBecause, Is.EqualTo(CloseReason.GameFull));
        }

        [Test]
        public void DamagedMessagesOnlyDisconnectTheSender()
        {
            var guest = JoinAndStart();
            var stranger = Connect();
            _open.Add(stranger);
            stranger.Send(new byte[] { 0 });
            Until(() => stranger.IsClosed, "disconnecting");
            Assert.That(guest.Phase, Is.EqualTo(SessionPhase.Playing));
        }

        [Test]
        public void AFloodOnlyDisconnectsTheSender()
        {
            var guest = JoinAndStart();
            using var line = new TcpClient();
            line.Connect(IPAddress.Loopback, _lan.Port);
            line.SendTimeout = 2000;
            // One long ping after another, while the host's screen doesn't get to read them.
            var ping = new byte[4 + 16384];
            BitConverter.GetBytes(16384).CopyTo(ping, 0);
            ping[4] = 7;
            Assert.Throws<IOException>(() =>
            {
                for (var i = 0; i < 6400; i++) line.GetStream().Write(ping, 0, ping.Length);
            }, "100 MB were accepted");
            for (var i = 0; i < 20; i++) _host.Update(0.01f);
            Assert.That(guest.Phase, Is.EqualTo(SessionPhase.Playing));
            Assert.That(_host.Seats, Has.Count.EqualTo(2));
        }

        [Test]
        public void SilentConnectionsAreLimitedAndMakeRoomAgain()
        {
            var silent = Enumerable.Range(0, 40).Select(_ => Connect()).ToList();
            _open.AddRange(silent);
            Until(() => silent.Count(c => c.IsClosed) == 24, "refusing most of them");
            // They ping, but never say who they are.
            var clock = Stopwatch.StartNew();
            while (silent.Any(c => !c.IsClosed) && clock.ElapsedMilliseconds < 5000)
            {
                foreach (var c in silent) c.Send(new byte[] { 7 });
                _host.Update(0.05f);
                Thread.Sleep(2);
            }
            Assert.That(silent.All(c => c.IsClosed), Is.True);
            var ben = Join("Ben");
            Until(() => ben.Phase == SessionPhase.Lobby, "joining afterwards");
        }

        [Test]
        public void SearchingFindsTheGameUntilItStarts()
        {
            Assert.That(_lan.SearchPort, Is.GreaterThan(0));
            using var search = new LanSearch(new[] { new IPEndPoint(IPAddress.Loopback, _lan.SearchPort) });
            Until(() => search.Games.Count == 1, "finding");
            var game = search.Games[0];
            Assert.That(game.Advert.HostName, Is.EqualTo("Anna"));
            Assert.That(game.EndPoint.Port, Is.EqualTo(_lan.Port));
        }

        [TestCase("192.168.1.20", true)]
        [TestCase("10.0.2.16", true)]
        [TestCase("172.16.0.1", true)]
        [TestCase("172.32.0.1", false)]
        [TestCase("8.8.8.8", false)]
        [TestCase("::1", false)]
        public void OnlyLocalAddressesArePrivate(string address, bool expected) =>
            Assert.That(Lan.IsPrivate(IPAddress.Parse(address)), Is.EqualTo(expected));

        [Test]
        public void OnlyPrivateAddressesAreShown() =>
            Assert.That(Lan.OwnAddresses().All(Lan.IsPrivate), Is.True);

        [TestCase("192.168.1.20", true, 47872)]
        [TestCase(" 192.168.1.20:5000 ", true, 5000)]
        [TestCase("192.168.1", false, 0)]
        [TestCase("192.168.1.20:99999", false, 0)]
        [TestCase("hello", false, 0)]
        [TestCase("", false, 0)]
        public void AddressesAreChecked(string text, bool valid, int port)
        {
            Assert.That(Lan.TryParseAddress(text, out var endPoint), Is.EqualTo(valid));
            if (valid) Assert.That(endPoint.Port, Is.EqualTo(port));
        }

        [TestCase("  Zoë ", "Zoë")]
        [TestCase("<size=900>Hi", "size900Hi")]
        [TestCase("A very long name indeed", "A very long")]
        [TestCase("\n", "Player")]
        [TestCase(null, "Player")]
        public void NamesAreCleaned(string name, string expected) =>
            Assert.That(PlayerName.Clean(name), Is.EqualTo(expected));
    }
}
