using System.Collections.Generic;
using System.Linq;
using Tumblepip.Domain;
using Tumblepip.Session;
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
        private Renderer[] _cells;
        private int[] _shownOwners;
        private readonly List<Renderer> _goals = new List<Renderer>();
        private Game _goalsOf;
        private Transform _next;
        private Transform _nextFill;
        private int _width;
        private int _height;
        private IReadOnlyList<Seat> _seats;

        public static Vector3 CellToWorld(GameConfig config, int x, int y) =>
            new Vector3(x - ((config.Width - 1) / 2f), 0, ((config.Height - 1) / 2f) - y);

        /// <summary>The cell whose die or floor is seen along this ray, or null beside the board.</summary>
        public static (int X, int Y)? CellAt(Game game, Ray ray)
        {
            (int X, int Y)? found = null;
            var nearest = float.PositiveInfinity;
            foreach (var die in game.Dice)
            {
                var height = game.HeightOf(die) / (float)Game.FullHeight;
                var box = new Bounds(CellToWorld(game.Config, die.X, die.Y) + (Vector3.up * (height / 2)), new Vector3(1, height, 1));
                if (!box.IntersectRay(ray, out var distance) || distance >= nearest) continue;
                nearest = distance;
                found = (die.X, die.Y);
            }
            if (found != null || !new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var floor)) return found;
            var point = ray.GetPoint(floor);
            var x = Mathf.RoundToInt(point.x + ((game.Config.Width - 1) / 2f));
            var y = Mathf.RoundToInt(((game.Config.Height - 1) / 2f) - point.z);
            return x >= 0 && y >= 0 && x < game.Config.Width && y < game.Config.Height ? (x, y) : ((int, int)?)null;
        }

        /// <summary>Forgets the players, whose colours or owner may differ next time.</summary>
        public void Clear()
        {
            foreach (var pip in _pips.Values) Destroy(pip.gameObject);
            _pips.Clear();
        }

        /// <summary>After the colours of the landscape changed.</summary>
        public void Rebuild()
        {
            _width = 0;
            if (_next != null) Destroy(_next.gameObject);
            _next = null;
        }

        /// <param name="seats">Who wears what. Without them, everyone looks plain.</param>
        public void Show(Game game, int localPlayerId, float fraction, IReadOnlyList<Seat> seats = null)
        {
            _seats = seats;
            BuildPlatform(game.Config);
            ShowOwners(game);
            ShowGoals(game);
            ShowNextDie(game, fraction);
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
            var sheet = Paint.Primitive(PrimitiveType.Cube, _platform, Palette.Platform);
            sheet.localPosition = new Vector3(0, -0.12f, 0);
            sheet.localScale = new Vector3(_width + 0.3f, 0.2f, _height + 0.3f);
            var slab = Paint.Primitive(PrimitiveType.Cube, _platform, Palette.PlatformEdge);
            slab.localPosition = new Vector3(0, -0.7f, 0);
            slab.localScale = new Vector3(_width + 0.1f, 1, _height + 0.1f);
            _cells = new Renderer[_width * _height];
            _shownOwners = Enumerable.Repeat(-1, _cells.Length).ToArray();
            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var cell = Paint.Primitive(PrimitiveType.Cube, _platform, Palette.Cell(x, y));
                    cell.localPosition = CellToWorld(config, x, y) + (Vector3.down * 0.05f);
                    cell.localScale = CellSize;
                    _cells[(y * _width) + x] = cell.GetComponent<Renderer>();
                }
            }
        }

        private static Vector3 CellSize => new Vector3(0.94f, 0.1f, 0.94f);

        /// <summary>In Territory, cells have the colour of their owner, and are larger so that it shows around dice.</summary>
        private void ShowOwners(Game game)
        {
            for (var i = 0; i < _cells.Length; i++)
            {
                var owner = game.OwnerOf(i % _width, i / _width);
                if (owner == _shownOwners[i]) continue;
                _shownOwners[i] = owner;
                _cells[i].transform.localScale = owner < 0 ? CellSize : new Vector3(1, 0.13f, 1);
                var paper = Palette.Cell(i % _width, i / _width);
                Paint.Glow(_cells[i], owner < 0 ? paper : Color.Lerp(paper, Palette.Banner(owner), 0.85f), Color.black);
            }
        }

        /// <summary>Marked cells of a blueprint: the number, with a rim in its colour that glows once it's reached.</summary>
        private void ShowGoals(Game game)
        {
            if (_goalsOf != game && (_goals.Count > 0 || game.Goals.Count > 0))
            {
                foreach (var goal in _goals) Destroy(goal.transform.parent.gameObject);
                _goals.Clear();
                foreach (var goal in game.Goals) _goals.Add(BuildGoal(game.Config, goal));
            }
            _goalsOf = game;
            for (var i = 0; i < _goals.Count; i++)
            {
                var color = DieArt.ColourOf(game.Goals[i].Number);
                var glow = game.IsSolved ? 0.9f + (0.3f * Mathf.Sin(Time.time * 6)) : 0;
                Paint.Glow(_goals[i], color, color * glow);
            }
        }

        private Renderer BuildGoal(GameConfig config, Goal goal)
        {
            var place = new GameObject("Goal").transform;
            place.SetParent(transform, false);
            place.localPosition = CellToWorld(config, goal.X, goal.Y);
            var rim = Paint.Primitive(PrimitiveType.Cube, place, Color.white);
            rim.localScale = new Vector3(1.1f, 0.14f, 1.1f);
            // A very flat die shows its number on the floor.
            var flat = new GameObject("Number").transform;
            flat.SetParent(place, false);
            flat.localPosition = new Vector3(0, 0.07f, 0);
            flat.localScale = new Vector3(0.95f, 0.02f, 0.95f);
            var face = new GameObject("Face");
            face.transform.SetParent(flat, false);
            face.transform.localRotation = DieArt.RotationOf(Domain.Orientation.All.First(o => o.Top == goal.Number));
            face.AddComponent<MeshFilter>().sharedMesh = DieArt.Mesh;
            var view = face.AddComponent<MeshRenderer>();
            view.sharedMaterial = Paint.Die;
            Paint.Glow(view, new Color(0.5f, 0.5f, 0.5f), Color.black);
            return rim.GetComponent<Renderer>();
        }

        /// <summary>
        /// The outline of a die, whose floor fills up until the next one rises
        /// there. As tall as a die, so the dice in front can't hide it.
        /// </summary>
        private void ShowNextDie(Game game, float fraction)
        {
            if (_next == null) BuildNextDie();
            _next.gameObject.SetActive(game.NextDie != null);
            if (game.NextDie == null) return;
            var (x, y) = game.NextDie.Value;
            _next.localPosition = CellToWorld(game.Config, x, y);
            var size = 0.8f * Progress(game.TicksToNextDie, Game.WarningTicks, fraction);
            _nextFill.localScale = new Vector3(size, 0.02f, size);
        }

        private void BuildNextDie()
        {
            _next = new GameObject("Next die").transform;
            _next.SetParent(transform, false);
            const float half = DieArt.Half, thin = 0.045f;
            Transform Part(Color colour)
            {
                var part = Paint.Primitive(PrimitiveType.Cube, _next, colour);
                part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return part;
            }
            void AddEdge(Vector3 position, Vector3 scale)
            {
                var edge = Part(Palette.NextDie);
                edge.localPosition = position;
                edge.localScale = scale;
            }
            foreach (var a in new[] { -half, half })
            {
                foreach (var b in new[] { -half, half })
                {
                    AddEdge(new Vector3(0, half + a, b), new Vector3((half * 2) + thin, thin, thin));
                    AddEdge(new Vector3(a, half, b), new Vector3(thin, half * 2, thin));
                    AddEdge(new Vector3(a, half + b, 0), new Vector3(thin, thin, half * 2));
                }
            }
            _nextFill = Part(Color.Lerp(Palette.Cell(0, 0), Palette.NextDie, 0.5f));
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
                    Paint.Glow(view, Color.white, DieArt.ColourOf(die.Top) * pulse + (Color.white * pulse * 0.5f));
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
                    _pips[player.Id] = pip = PipView.Create(transform, player.Id, player.Id == localPlayerId, LookOf(player.Id));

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

        private Look LookOf(int playerId)
        {
            foreach (var seat in _seats ?? System.Array.Empty<Seat>())
                if (seat.Id == playerId) return seat.Look;
            return default;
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
