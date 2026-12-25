using System.Collections.Generic;
using System.Linq;
using Tumblepip.Domain;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>
    /// Draws a game. Everything is worked out from the game's current state, so
    /// it doesn't matter whether that comes from this phone or over Wi-Fi.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private readonly Dictionary<int, MeshRenderer> _dice = new Dictionary<int, MeshRenderer>();
        private readonly Stack<MeshRenderer> _spare = new Stack<MeshRenderer>();
        private readonly Dictionary<int, PipView> _pips = new Dictionary<int, PipView>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private Transform _platform;
        private int _width;
        private int _height;

        public static Vector3 CellToWorld(GameConfig config, int x, int y) =>
            new Vector3(x - ((config.Width - 1) / 2f), 0, ((config.Height - 1) / 2f) - y);

        /// <summary>Forgets the players, whose colours or owner may differ next time.</summary>
        public void Clear()
        {
            foreach (var pip in _pips.Values) Destroy(pip.gameObject);
            _pips.Clear();
        }

        public void Show(Game game, int localPlayerId, float fraction)
        {
            BuildPlatform(game.Config);
            ShowDice(game, fraction);
            ShowPips(game, localPlayerId, fraction);
        }

        private static Vector3 ToWorld(Direction d) => new Vector3(d.Dx(), 0, -d.Dy());

        private void BuildPlatform(GameConfig config)
        {
            if (_width == config.Width && _height == config.Height) return;
            _width = config.Width;
            _height = config.Height;
            if (_platform != null) Destroy(_platform.gameObject);
            _platform = new GameObject("Platform").transform;
            _platform.SetParent(transform, false);
            // Thick enough to hide the dice that sink into it.
            var slab = Paint.Primitive(PrimitiveType.Cube, _platform, Palette.Platform);
            slab.localPosition = new Vector3(0, -0.62f, 0);
            slab.localScale = new Vector3(_width + 0.3f, 1.2f, _height + 0.3f);
            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var cell = Paint.Primitive(PrimitiveType.Cube, _platform, Palette.Cell);
                    cell.localPosition = CellToWorld(config, x, y) + (Vector3.down * 0.05f);
                    cell.localScale = new Vector3(0.94f, 0.1f, 0.94f);
                }
            }
        }

        private void ShowDice(Game game, float fraction)
        {
            _seen.Clear();
            foreach (var die in game.Dice)
            {
                _seen.Add(die.Id);
                if (!_dice.TryGetValue(die.Id, out var view)) _dice[die.Id] = view = NewDie();
                Place(view.transform, game, die, fraction);
                Colour(view, game, die, fraction);
            }
            foreach (var id in _dice.Keys.Where(id => !_seen.Contains(id)).ToList())
            {
                _dice[id].gameObject.SetActive(false);
                _spare.Push(_dice[id]);
                _dice.Remove(id);
            }
        }

        private MeshRenderer NewDie()
        {
            if (_spare.Count > 0)
            {
                var used = _spare.Pop();
                used.gameObject.SetActive(true);
                return used;
            }
            var item = new GameObject("Die");
            item.transform.SetParent(transform, false);
            item.AddComponent<MeshFilter>().sharedMesh = DieArt.Mesh;
            var view = item.AddComponent<MeshRenderer>();
            view.sharedMaterial = Paint.Die;
            return view;
        }

        private static void Place(Transform view, Game game, Die die, float fraction)
        {
            const float half = DieArt.Half;
            var cell = CellToWorld(game.Config, die.X, die.Y);
            var rotation = DieArt.RotationOf(die.Orientation);
            if (die.Phase != DiePhase.Moving)
            {
                var depth = (1 - HeightOf(game, die, fraction)) * half * 2.04f;
                view.SetLocalPositionAndRotation(cell + (Vector3.up * (half - depth)), rotation);
                return;
            }
            var t = Progress(die.TicksLeft, game.Config.MoveTicks, fraction);
            var ahead = ToWorld(die.Heading);
            var from = cell - ahead;
            if (!die.Rolled)
            {
                view.SetLocalPositionAndRotation(Vector3.Lerp(from, cell, t) + (Vector3.up * half), rotation);
                return;
            }
            // Tip over the front edge. Dice are a bit smaller than a cell, so
            // the edge also slides that little distance.
            t = t * t * (3 - (2 * t));
            var axis = Vector3.Cross(Vector3.up, ahead);
            var edge = from + (ahead * (half + (t * (1 - (2 * half)))));
            var centre = edge + (Quaternion.AngleAxis(90 * t, axis) * ((Vector3.up - ahead) * half));
            view.SetLocalPositionAndRotation(centre, Quaternion.AngleAxis(90 * (t - 1), axis) * rotation);
        }

        private static void Colour(Renderer view, Game game, Die die, float fraction)
        {
            switch (die.Phase)
            {
                case DiePhase.Sinking:
                    var pulse = 0.22f + (0.12f * Mathf.Sin(Time.time * 7)) + (0.25f * (1 - HeightOf(game, die, fraction)));
                    Paint.Glow(view, Color.white, Palette.Face(die.Top) * pulse + (Color.white * pulse * 0.5f));
                    break;
                case DiePhase.Rising:
                    Paint.Glow(view, Color.Lerp(new Color(0.45f, 0.45f, 0.5f), Color.white,
                        HeightOf(game, die, fraction) * 0.6f), Color.black);
                    break;
                default:
                    Paint.Glow(view, Color.white, Color.black);
                    break;
            }
        }

        private void ShowPips(Game game, int localPlayerId, float fraction)
        {
            _seen.Clear();
            foreach (var player in game.Players)
            {
                _seen.Add(player.Id);
                if (!_pips.TryGetValue(player.Id, out var pip))
                    _pips[player.Id] = pip = PipView.Create(transform, player.Id, player.Id == localPlayerId);

                var cell = CellToWorld(game.Config, player.X, player.Y);
                var under = game.DieAt(player.X, player.Y);
                var height = SurfaceOf(game, under, fraction);
                if (player.BusyTicks == 0)
                {
                    pip.Show(cell + (Vector3.up * height), player.Heading, -1);
                    continue;
                }
                var t = Progress(player.BusyTicks, game.Config.MoveTicks, fraction);
                var from = cell - ToWorld(player.Heading);
                var rolling = under != null && under.Phase == DiePhase.Moving && under.MovedBy == player.Id;
                if (rolling)
                {
                    // Balance on the die while it tips over its edge.
                    height += Mathf.Sin(t * Mathf.PI) * 0.2f;
                }
                else
                {
                    var before = game.DieAt(player.X - player.Heading.Dx(), player.Y - player.Heading.Dy());
                    height = Mathf.Lerp(SurfaceOf(game, before, fraction), height, t) + (Mathf.Sin(t * Mathf.PI) * 0.08f);
                }
                pip.Show(Vector3.Lerp(from, cell, t) + (Vector3.up * height), player.Heading, t);
            }
            foreach (var id in _pips.Keys.Where(id => !_seen.Contains(id)).ToList())
            {
                Destroy(_pips[id].gameObject);
                _pips.Remove(id);
            }
        }

        private static float SurfaceOf(Game game, Die die, float fraction) =>
            die == null ? 0 : HeightOf(game, die, fraction) * DieArt.Half * 2;

        /// <summary>0 to 1, smooth between ticks.</summary>
        private static float HeightOf(Game game, Die die, float fraction) => die.Phase switch
        {
            DiePhase.Sinking => Mathf.Clamp01((die.TicksLeft - fraction) / game.Config.SinkTicks),
            DiePhase.Rising => Progress(die.TicksLeft, game.Config.RiseTicks, fraction),
            _ => 1,
        };

        private static float Progress(int ticksLeft, int duration, float fraction) =>
            Mathf.Clamp01((duration - ticksLeft + fraction) / duration);
    }
}
