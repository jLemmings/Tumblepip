using System;
using Tumblepip.Domain;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>How the player moves Pip. The numbers are saved.</summary>
    public enum ControlStyle
    {
        Arrows,
        PreviewPad,
        Stick,
        Tap,
        Swipe,
    }

    /// <summary>Controls that show something about the game. Called every frame.</summary>
    internal interface IFollowsGame
    {
        /// <param name="me">Null when the player isn't in the game.</param>
        void Follow(Game game, Player me);
    }

    internal static class ControlStyles
    {
        public static readonly ControlStyle[] All = (ControlStyle[])Enum.GetValues(typeof(ControlStyle));

        public static string NameOf(ControlStyle style) => style switch
        {
            ControlStyle.Arrows => Tr("Arrows"),
            ControlStyle.PreviewPad => Tr("Preview pad"),
            ControlStyle.Stick => Tr("Floating stick"),
            ControlStyle.Tap => Tr("Tap the board"),
            _ => Tr("Only swiping"),
        };

        public static string AboutOf(ControlStyle style) => style switch
        {
            ControlStyle.Arrows => Tr("Four buttons. Swiping works too."),
            ControlStyle.PreviewPad => Tr("The buttons show which number comes up. Swiping works too."),
            ControlStyle.Stick => Tr("It appears wherever your thumb lands."),
            ControlStyle.Tap => Tr("Tap a cell beside Pip. Keep your finger down to go further."),
            _ => Tr("No buttons. Swipe anywhere."),
        };

        /// <summary>One sentence for the explanations.</summary>
        public static string HowTo(ControlStyle style) => style switch
        {
            ControlStyle.Stick => Tr("Put your thumb down anywhere and push the stick."),
            ControlStyle.Tap => Tr("Tap a cell beside Pip."),
            ControlStyle.Swipe => Tr("Swipe in any direction."),
            _ => Tr("Swipe or use the arrows."),
        };

        /// <summary>The main direction of a way on the screen, where down is positive.</summary>
        public static Direction DirectionOf(Vector2 way) => Mathf.Abs(way.x) > Mathf.Abs(way.y)
            ? (way.x > 0 ? Direction.East : Direction.West)
            : (way.y > 0 ? Direction.South : Direction.North);

        public static Vector2 Ahead(Direction d) => new Vector2(d.Dx(), d.Dy());

        public static void DrawArrow(Painter2D painter, Vector2 centre, Direction d, float size, Color colour)
        {
            var ahead = Ahead(d);
            var side = new Vector2(-ahead.y, ahead.x);
            painter.fillColor = colour;
            painter.BeginPath();
            painter.MoveTo(centre + (ahead * size));
            painter.LineTo(centre - (ahead * (size * 0.7f)) + (side * (size * 1.1f)));
            painter.LineTo(centre - (ahead * (size * 0.7f)) - (side * (size * 1.1f)));
            painter.ClosePath();
            painter.Fill();
        }

        public static void DrawDisc(Painter2D painter, Vector2 centre, float radius, Color colour)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            painter.Arc(centre, radius, 0, 360);
            painter.Fill();
        }

        public static void DrawStick(Painter2D painter, Vector2 centre, Vector2 knob, Direction? direction)
        {
            const float radius = FloatingStick.Radius;
            DrawDisc(painter, centre + new Vector2(3, 5), radius, new Color(0.16f, 0.08f, 0.2f, 0.35f));
            DrawDisc(painter, centre, radius, Palette.Sheet);
            if (direction is Direction d)
            {
                var middle = Mathf.Atan2(d.Dy(), d.Dx()) * Mathf.Rad2Deg;
                painter.fillColor = Palette.Banner(0);
                painter.BeginPath();
                painter.MoveTo(centre);
                painter.Arc(centre, radius, middle - 45, middle + 45);
                painter.ClosePath();
                painter.Fill();
            }
            foreach (var side in Directions.All)
                DrawArrow(painter, centre + (Ahead(side) * (radius - 13)), side, 7, side == direction ? Palette.Ink : Palette.Straw);
            DrawDisc(painter, knob + new Vector2(2, 3), 25, new Color(0.16f, 0.08f, 0.2f, 0.3f));
            DrawDisc(painter, knob, 25, Palette.Face(1));
        }
    }

    /// <summary>A stick that appears under the thumb and follows it when it goes too far.</summary>
    internal sealed class FloatingStick : VisualElement
    {
        public const float Radius = 66;
        private const float Reach = 44;
        private const float DeadZone = 16;

        private readonly Action<Direction> _press;
        private readonly Action _release;
        private readonly VisualElement _resting = Ui.Box("stick");
        private int _pointer = -1;
        private Vector2 _centre;
        private Vector2 _thumb;
        private Direction? _direction;

        public FloatingStick(Action<Direction> press, Action release)
        {
            _press = press;
            _release = release;
            name = "stick";
            AddToClassList("fill");
            generateVisualContent += context =>
            {
                if (_pointer != -1) ControlStyles.DrawStick(context.painter2D, _centre, _thumb, _direction);
            };
            _resting.generateVisualContent += context =>
            {
                var middle = context.visualElement.contentRect.center;
                ControlStyles.DrawStick(context.painter2D, middle, middle, null);
            };
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (_pointer != -1) return;
                _pointer = e.pointerId;
                _centre = _thumb = e.localPosition;
                this.CapturePointer(_pointer);
                Changed();
            });
            RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId == _pointer) Aim(e.localPosition);
            });
            RegisterCallback<PointerUpEvent>(e => End(e.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId));
        }

        /// <summary>Shows where the stick can be used while nobody touches it.</summary>
        public VisualElement Resting => _resting;

        private void Aim(Vector2 position)
        {
            _thumb = position;
            var way = _thumb - _centre;
            // Coming along keeps the way back short.
            if (way.magnitude > Reach) _centre = _thumb - (way.normalized * Reach);
            Steer(DirectionOf(_thumb - _centre));
            Changed();
        }

        private Direction? DirectionOf(Vector2 way)
        {
            if (way.magnitude < DeadZone) return null;
            // Near a diagonal, stay with the direction so that it doesn't flicker.
            if (_direction is Direction now)
            {
                var ahead = ControlStyles.Ahead(now);
                var along = Vector2.Dot(way, ahead);
                if (along > 0 && Mathf.Abs((way.x * ahead.y) - (way.y * ahead.x)) < along * 1.25f) return now;
            }
            return ControlStyles.DirectionOf(way);
        }

        private void Steer(Direction? direction)
        {
            if (direction == _direction) return;
            _direction = direction;
            if (direction is Direction d) _press(d);
            else _release();
        }

        private void End(int pointer)
        {
            if (pointer != _pointer) return;
            _pointer = -1;
            this.ReleasePointer(pointer);
            Steer(null);
            Changed();
        }

        private void Changed()
        {
            _resting.style.opacity = _pointer == -1 ? 0.55f : 0;
            MarkDirtyRepaint();
        }
    }

    /// <summary>
    /// Pip goes towards the cell under the finger: one step for a tap, more
    /// while the finger stays down. Marks beside Pip show what is possible.
    /// </summary>
    internal sealed class BoardTaps : VisualElement, IFollowsGame
    {
        /// <summary>From here on it is no longer a tap.</summary>
        private const float HoldSeconds = 0.35f;

        private readonly App _app;
        private readonly MoveMark[] _marks = new MoveMark[4];
        private Game _game;
        private Player _me;
        private int _pointer = -1;
        private float _since;
        private Vector2 _finger;
        private (int X, int Y)? _target;
        private Direction? _direction;

        public BoardTaps(App app)
        {
            _app = app;
            name = "taps";
            AddToClassList("fill");
            foreach (var d in Directions.All) Add(_marks[(int)d] = new MoveMark(d));
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (_pointer != -1) return;
                _pointer = e.pointerId;
                _since = Time.unscaledTime;
                this.CapturePointer(_pointer);
                Aim(e.position);
            });
            RegisterCallback<PointerMoveEvent>(e =>
            {
                // A finger is never quite still, and the marks move away under it.
                if (e.pointerId == _pointer && ((Vector2)e.position - _finger).magnitude > 14) Aim(e.position);
            });
            RegisterCallback<PointerUpEvent>(e => End(e.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId));
        }

        public void Follow(Game game, Player me)
        {
            _game = game;
            _me = me;
            foreach (var mark in _marks) Place(mark);
            if (_pointer == -1) return;
            var direction = Way();
            // A tap on a cell further away is a single step, however short or long it takes.
            if (direction == null || Time.unscaledTime - _since > HoldSeconds) Steer(direction);
        }

        private void Place(MoveMark mark)
        {
            var (kind, number) = _me == null || _game.IsOver ? (MoveKind.None, 0) : _game.Preview(_me, mark.Direction);
            Ui.Show(mark, kind != MoveKind.None);
            if (kind == MoveKind.None) return;
            var pip = BoardView.CellToWorld(_game.Config, _me.X, _me.Y);
            var ahead = new Vector3(mark.Direction.Dx(), 0, -mark.Direction.Dy());
            // On a die there are dots to read, so the mark stays at its edge.
            var isFree = kind == MoveKind.Roll || number == 0;
            var under = _game.DieAt(_me.X, _me.Y);
            var target = _game.DieAt(_me.X + mark.Direction.Dx(), _me.Y + mark.Direction.Dy());
            var height = isFree ? (under == null ? 0 : 0.6f) : _game.HeightOf(target) / (float)Game.FullHeight;
            var centre = _app.PanelPointOf(pip + (ahead * (isFree ? 1 : 0.62f)) + (Vector3.up * height));
            var cell = Mathf.Abs(_app.PanelPointOf(pip + Vector3.right).x - _app.PanelPointOf(pip).x);
            if (float.IsNaN(cell) || float.IsNaN(centre.x)) return;
            mark.Show(this.WorldToLocal(centre), centre, cell, kind == MoveKind.Roll ? number : 0);
        }

        private void Aim(Vector2 position)
        {
            _finger = position;
            if (_me == null) return;
            _target = MarkedCell(position) ?? BoardView.CellAt(_game, _app.RayThrough(position));
            Steer(Way());
        }

        private (int X, int Y)? MarkedCell(Vector2 position)
        {
            MoveMark nearest = null;
            foreach (var mark in _marks)
            {
                if (mark.resolvedStyle.display == DisplayStyle.None || mark.DistanceTo(position) > mark.Reach) continue;
                if (nearest == null || mark.DistanceTo(position) < nearest.DistanceTo(position)) nearest = mark;
            }
            if (nearest == null) return null;
            return (_me.X + nearest.Direction.Dx(), _me.Y + nearest.Direction.Dy());
        }

        /// <summary>The longer way first, unless something blocks it.</summary>
        private Direction? Way()
        {
            if (_me == null || !(_target is var (x, y))) return null;
            var way = new Vector2(x - _me.X, y - _me.Y);
            if (way == Vector2.zero) return null;
            var first = ControlStyles.DirectionOf(way);
            var rest = first.Dx() != 0 ? new Vector2(0, way.y) : new Vector2(way.x, 0);
            if (rest == Vector2.zero || _game.Preview(_me, first).Kind != MoveKind.None) return first;
            return ControlStyles.DirectionOf(rest);
        }

        private void Steer(Direction? direction)
        {
            if (direction == _direction) return;
            _direction = direction;
            if (direction is Direction d) _app.Press(d);
            else _app.Release();
        }

        private void End(int pointer)
        {
            if (pointer != _pointer) return;
            _pointer = -1;
            _target = null;
            this.ReleasePointer(pointer);
            Steer(null);
        }
    }

    /// <summary>A round piece of paper on the board with an arrow, and the number that a roll brings up.</summary>
    internal sealed class MoveMark : VisualElement
    {
        private readonly DieFace _face = new DieFace(1, 20);
        private Vector2 _centre;
        private bool _hasNumber;

        public MoveMark(Direction direction)
        {
            Direction = direction;
            name = $"mark-{direction.ToString().ToLowerInvariant()}";
            pickingMode = PickingMode.Ignore;
            AddToClassList("move-mark");
            Add(_face);
            generateVisualContent += context =>
            {
                var painter = context.painter2D;
                var radius = contentRect.width / 2;
                var centre = contentRect.center;
                ControlStyles.DrawDisc(painter, centre + new Vector2(1, 2), radius, new Color(0.16f, 0.08f, 0.2f, 0.3f));
                ControlStyles.DrawDisc(painter, centre, radius, Palette.Sheet);
                if (_hasNumber) ControlStyles.DrawArrow(painter, centre + (ControlStyles.Ahead(Direction) * (radius * 0.79f)), Direction, radius * 0.15f, Palette.Ink);
                else ControlStyles.DrawArrow(painter, centre, Direction, radius * 0.5f, Palette.Ink);
            };
        }

        public Direction Direction { get; }

        /// <summary>How near a finger has to be.</summary>
        public float Reach { get; private set; }

        public float DistanceTo(Vector2 position) => (position - _centre).magnitude;

        /// <param name="number">0 for only an arrow.</param>
        public void Show(Vector2 place, Vector2 centre, float cell, int number)
        {
            _centre = centre;
            Reach = cell * 0.42f;
            var size = Mathf.Round(cell * (number > 0 ? 0.74f : 0.4f));
            style.left = place.x - (size / 2);
            style.top = place.y - (size / 2);
            if (_hasNumber == number > 0 && Mathf.Approximately(style.width.value.value, size) && (number == 0 || _face.Number == number)) return;
            _hasNumber = number > 0;
            style.width = style.height = size;
            Ui.Show(_face, _hasNumber);
            if (_hasNumber)
            {
                _face.Number = number;
                _face.style.width = _face.style.height = size * 0.52f;
            }
            MarkDirtyRepaint();
        }
    }

    /// <summary>A small drawing of a control style for the settings.</summary>
    internal sealed class ControlPicture : VisualElement
    {
        public ControlPicture(ControlStyle control)
        {
            pickingMode = PickingMode.Ignore;
            style.width = style.height = 48;
            style.flexShrink = 0;
            generateVisualContent += context => Draw(context.painter2D, control);
        }

        private static void Draw(Painter2D painter, ControlStyle control)
        {
            var middle = new Vector2(24, 24);
            void Square(Vector2 centre, float half, Color colour)
            {
                painter.fillColor = colour;
                painter.BeginPath();
                painter.MoveTo(centre + new Vector2(-half, -half));
                painter.LineTo(centre + new Vector2(half, -half));
                painter.LineTo(centre + new Vector2(half, half));
                painter.LineTo(centre + new Vector2(-half, half));
                painter.ClosePath();
                painter.Fill();
            }
            switch (control)
            {
                case ControlStyle.Arrows:
                case ControlStyle.PreviewPad:
                    foreach (var d in Directions.All)
                    {
                        var place = middle + (ControlStyles.Ahead(d) * 16);
                        if (control == ControlStyle.Arrows)
                        {
                            Square(place, 7.5f, Palette.Sheet);
                            ControlStyles.DrawArrow(painter, place, d, 4, Palette.Ink);
                            continue;
                        }
                        var number = new[] { 2, 1, 5, 3 }[(int)d];
                        Square(place, 7.5f, Palette.Face(number));
                        foreach (var dot in DieArt.Dots(number))
                            ControlStyles.DrawDisc(painter, place + ((dot - (Vector2.one / 2)) * 15), number == 1 ? 2.2f : 1.5f, Palette.DiePip);
                    }
                    break;
                case ControlStyle.Stick:
                    ControlStyles.DrawDisc(painter, middle, 22, Palette.Sheet);
                    ControlStyles.DrawDisc(painter, middle + new Vector2(7, -3), 9, Palette.Face(1));
                    break;
                case ControlStyle.Tap:
                    for (var i = 0; i < 9; i++)
                        Square(new Vector2(9 + (i % 3 * 15), 9 + (i / 3 * 15)), 6.5f, i == 5 ? Palette.Face(1) : Palette.Sheet);
                    painter.strokeColor = Palette.Ink;
                    painter.lineWidth = 2;
                    painter.BeginPath();
                    painter.Arc(new Vector2(39, 24), 8, 0, 360);
                    painter.Stroke();
                    break;
                default:
                    painter.strokeColor = Palette.Ink;
                    painter.lineWidth = 4;
                    painter.lineCap = LineCap.Round;
                    painter.BeginPath();
                    painter.MoveTo(new Vector2(6, 32));
                    painter.BezierCurveTo(new Vector2(12, 16), new Vector2(24, 18), new Vector2(34, 22));
                    painter.Stroke();
                    ControlStyles.DrawArrow(painter, new Vector2(38, 23), Direction.East, 8, Palette.Ink);
                    break;
            }
        }
    }
}
