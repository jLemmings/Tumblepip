using System;
using System.Collections.Generic;
using Tumblepip.Domain;

namespace Tumblepip.Session
{
    /// <summary>A game that runs on this phone. By itself it is a solo game.</summary>
    public class LocalSession : MatchSession
    {
        private const float TickSeconds = 1f / GameConfig.TicksPerSecond;

        /// <summary>After a stall the game slows down instead of jumping ahead.</summary>
        private const int MaxStepsPerFrame = 4;

        private readonly Seat[] _solo;
        private MatchRunner _runner;
        private float _elapsed;

        public LocalSession(string name)
        {
            _solo = new[] { new Seat(0, name) };
            Phase = SessionPhase.Lobby;
        }

        public override IReadOnlyList<Seat> Seats => _solo;

        public virtual void StartGame(uint seed, GameConfig config = null)
        {
            var ids = new List<int>();
            foreach (var seat in Seats) ids.Add(seat.Id);
            Game = Game.Create(seed, ids, config ?? new GameConfig { Mode = Mode });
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
                var matches = _runner.Step();
                if (Game.IsOver) Phase = SessionPhase.Over;
                foreach (var match in matches) RaiseMatched(match);
                Stepped(matches);
            }
            Fraction = Phase == SessionPhase.Over ? 1 : _elapsed / TickSeconds;
        }

        public override void Dispose() => Phase = SessionPhase.Closed;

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
