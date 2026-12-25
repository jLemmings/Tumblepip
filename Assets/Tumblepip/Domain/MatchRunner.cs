using System.Collections.Generic;

namespace Tumblepip.Domain
{
    /// <summary>
    /// Turns presses and releases into moves. A short press always gives
    /// exactly one move, even during another one. Holding repeats it.
    /// </summary>
    public sealed class MatchRunner
    {
        /// <summary>How long to hold before a move repeats.</summary>
        public const int RepeatDelay = 9;

        private readonly Dictionary<int, Control> _controls = new Dictionary<int, Control>();
        private readonly Dictionary<int, Direction> _inputs = new Dictionary<int, Direction>();

        public MatchRunner(Game game) => Game = game;

        public Game Game { get; }

        public void Press(int playerId, Direction direction)
        {
            var control = ControlOf(playerId);
            control.Queued = direction;
            control.Held = direction;
            control.HeldSince = Game.Tick;
        }

        public void Release(int playerId) => ControlOf(playerId).Held = null;

        public List<DiceMatched> Step()
        {
            _inputs.Clear();
            foreach (var p in Game.Players)
            {
                // A player with one busy tick left can move in the coming step.
                if (p.BusyTicks > 1) continue;
                var control = ControlOf(p.Id);
                var repeats = control.Held != null && Game.Tick - control.HeldSince >= RepeatDelay;
                var direction = control.Queued ?? (repeats ? control.Held : null);
                control.Queued = null;
                if (direction != null) _inputs[p.Id] = direction.Value;
            }
            return Game.Step(_inputs);
        }

        private Control ControlOf(int playerId)
        {
            if (!_controls.TryGetValue(playerId, out var control))
                _controls[playerId] = control = new Control();
            return control;
        }

        private sealed class Control
        {
            public Direction? Queued;
            public Direction? Held;
            public int HeldSince;
        }
    }
}
