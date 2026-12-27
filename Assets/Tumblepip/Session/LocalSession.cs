using System;
using System.Collections.Generic;
using Tumblepip.Domain;

namespace Tumblepip.Session
{
    /// <summary>A game that runs on this phone, alone or against the computer.</summary>
    public class LocalSession : MatchSession
    {
        private const float TickSeconds = 1f / GameConfig.TicksPerSecond;

        /// <summary>After a stall the game slows down instead of jumping ahead.</summary>
        private const int MaxStepsPerFrame = 4;

        private readonly List<Seat> _seatsHere;
        private readonly Dictionary<int, BotLevel> _bots = new Dictionary<int, BotLevel>();
        private readonly Dictionary<int, Bot> _thinking = new Dictionary<int, Bot>();
        private MatchRunner _runner;
        private float _elapsed;

        public LocalSession(string name, params BotLevel[] bots)
        {
            _seatsHere = new List<Seat> { new Seat(0, name) };
            foreach (var level in bots)
            {
                var id = _seatsHere.Count;
                _bots[id] = level;
                _seatsHere.Add(new Seat(id, BotName(id)));
            }
            if (bots.Length > 0) Mode = GameMode.Versus;
            Phase = SessionPhase.Lobby;
        }

        public override IReadOnlyList<Seat> Seats => _seatsHere;

        /// <summary>The players that the computer moves.</summary>
        public IReadOnlyDictionary<int, BotLevel> Bots => _bots;

        /// <summary>How the player on this phone looks.</summary>
        public virtual void Wear(Look look) => _seatsHere[0] = new Seat(0, _seatsHere[0].Name, false, look);

        public virtual void StartGame(uint seed, GameConfig config = null)
        {
            var ids = new List<int>();
            foreach (var seat in Seats) ids.Add(seat.Id);
            StartGame(Game.Create(seed, ids, config ?? GameConfig.For(Mode)));
            foreach (var bot in _bots)
                _thinking[bot.Key] = new Bot(bot.Key, bot.Value, seed + ((uint)bot.Key * 7919));
        }

        /// <summary>Continues a game or starts one from a prepared board.</summary>
        public void StartGame(Game game)
        {
            Game = game;
            Mode = game.Config.Mode;
            _thinking.Clear();
            _runner = new MatchRunner(Game);
            _elapsed = 0;
            Fraction = 0;
            IsPaused = false;
            Phase = SessionPhase.Playing;
        }

        public virtual void SetPaused(bool paused)
        {
            if (Phase == SessionPhase.Playing) IsPaused = paused;
        }

        public override void Press(Direction direction) => Press(LocalPlayerId, direction);
        public override void Release() => Release(LocalPlayerId);

        public override void Update(float seconds)
        {
            if (Phase != SessionPhase.Playing || IsPaused) return;
            _elapsed = Math.Min(_elapsed + seconds, TickSeconds * MaxStepsPerFrame);
            while (_elapsed >= TickSeconds && Phase == SessionPhase.Playing)
            {
                _elapsed -= TickSeconds;
                foreach (var bot in _thinking)
                {
                    var direction = bot.Value.Think(Game);
                    if (direction == null) continue;
                    _runner.Press(bot.Key, direction.Value);
                    _runner.Release(bot.Key);
                }
                var matches = _runner.Step();
                if (Game.IsOver) Phase = SessionPhase.Over;
                foreach (var match in matches) RaiseMatched(match);
                Stepped(matches);
            }
            Fraction = Game.IsWaiting ? 0 : Phase == SessionPhase.Over ? 1 : _elapsed / TickSeconds;
        }

        public override void Dispose() => Phase = SessionPhase.Closed;

        protected static string BotName(int id) => $"Bot {id}";

        protected void SetBot(int id, BotLevel? level)
        {
            if (level == null) _bots.Remove(id);
            else _bots[id] = level.Value;
        }

        protected void Press(int playerId, Direction direction)
        {
            if (Phase == SessionPhase.Playing && !IsPaused) _runner.Press(playerId, direction);
        }

        protected void Release(int playerId) => _runner?.Release(playerId);

        /// <summary>Called after every tick.</summary>
        protected virtual void Stepped(List<DiceMatched> matches)
        {
        }
    }
}
