using System;
using Tumblepip.Domain;
using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>
    /// Swiping anywhere. Keep the finger down to keep moving, and change
    /// direction without lifting it.
    /// </summary>
    internal sealed class SwipeArea : VisualElement
    {
        private const float Threshold = 22;

        private readonly Action<Direction> _press;
        private readonly Action _release;
        private int _pointer = -1;
        private Vector2 _anchor;
        private Direction? _direction;

        public SwipeArea(Action<Direction> press, Action release)
        {
            _press = press;
            _release = release;
            name = "swipe";
            AddToClassList("fill");
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(e => End(e.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId));
        }

        private void OnDown(PointerDownEvent e)
        {
            if (_pointer != -1) return;
            _pointer = e.pointerId;
            _anchor = e.position;
            _direction = null;
            this.CapturePointer(_pointer);
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (e.pointerId != _pointer) return;
            var moved = (Vector2)e.position - _anchor;
            if (moved.magnitude < Threshold) return;
            _anchor = e.position;
            var direction = ControlStyles.DirectionOf(moved);
            if (direction == _direction) return;
            _direction = direction;
            _press(direction);
        }

        private void End(int pointer)
        {
            if (pointer != _pointer) return;
            _pointer = -1;
            this.ReleasePointer(pointer);
            if (_direction != null) _release();
            _direction = null;
        }
    }

    /// <summary>
    /// Four arrow buttons. Sliding from one to another works too. As a preview
    /// pad it is an unfolded die: each side is what comes up in that direction.
    /// </summary>
    internal sealed class ArrowPad : VisualElement, IFollowsGame
    {
        private const float Side = 62;

        private readonly Action<Direction> _press;
        private readonly Action _release;
        private readonly VisualElement[] _arrows = new VisualElement[4];
        private readonly PadSide[] _sides;
        private readonly DieFace _middle;
        private int _pointer = -1;
        private Direction? _direction;

        /// <param name="look">Of the player, for a preview pad. Null for plain arrows.</param>
        public ArrowPad(Action<Direction> press, Action release, Look? look = null)
        {
            _press = press;
            _release = release;
            name = "arrows";
            AddToClassList("pad");
            foreach (var d in Directions.All)
            {
                var arrow = Ui.Box($"arrow arrow-{d.ToString().ToLowerInvariant()}");
                Add(arrow);
                _arrows[(int)d] = arrow;
                if (look == null)
                    arrow.generateVisualContent += context =>
                        ControlStyles.DrawArrow(context.painter2D, context.visualElement.contentRect.center, d, 10, Palette.Ink);
            }
            if (look is Look own)
            {
                _sides = new PadSide[4];
                foreach (var d in Directions.All) _arrows[(int)d].Add(_sides[(int)d] = new PadSide(d, own));
                _middle = new DieFace(1, 46) { name = "pad-middle" };
                _middle.AddToClassList("pad-middle");
                Add(_middle);
            }
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (_pointer != -1) return;
                _pointer = e.pointerId;
                this.CapturePointer(_pointer);
                Aim(e.localPosition);
            });
            RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId == _pointer) Aim(e.localPosition);
            });
            RegisterCallback<PointerUpEvent>(e => End(e.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId));
        }

        public void Follow(Game game, Player me)
        {
            if (_sides == null) return;
            var under = me == null ? null : game.DieAt(me.X, me.Y);
            _middle.style.visibility = under == null ? Visibility.Hidden : Visibility.Visible;
            if (under != null) _middle.Number = under.Top;
            foreach (var d in Directions.All)
            {
                var (kind, number) = me == null ? (MoveKind.None, 0) : game.Preview(me, d);
                _sides[(int)d].Show(kind, number, me?.Id ?? 0);
                _arrows[(int)d].EnableInClassList("arrow-blocked", kind == MoveKind.None);
            }
        }

        private void Aim(Vector2 position)
        {
            var p = position - (contentRect.size / 2);
            // The middle keeps the direction, so a thumb resting there doesn't flicker.
            if (p.magnitude < 16) return;
            var direction = ControlStyles.DirectionOf(p);
            if (direction == _direction) return;
            _direction = direction;
            Highlight();
            _press(direction);
        }

        private void End(int pointer)
        {
            if (pointer != _pointer) return;
            _pointer = -1;
            this.ReleasePointer(pointer);
            if (_direction != null) _release();
            _direction = null;
            Highlight();
        }

        private void Highlight()
        {
            for (var i = 0; i < _arrows.Length; i++)
                _arrows[i].EnableInClassList("arrow-pressed", _direction != null && (int)_direction.Value == i);
        }

        /// <summary>
        /// The number that comes up when rolling, Pip when it only walks, or
        /// the die that it pushes.
        /// </summary>
        private sealed class PadSide : VisualElement
        {
            private readonly Look _look;
            private readonly DieFace _face = new DieFace(1, Side);
            private VisualElement _pip;
            private int _playerId = -1;
            private (MoveKind, int)? _shown;

            public PadSide(Direction direction, Look look)
            {
                _look = look;
                pickingMode = PickingMode.Ignore;
                AddToClassList("pad-side");
                Add(_face);
                var tip = Ui.Box("fill");
                tip.generateVisualContent += context =>
                {
                    var place = context.visualElement.contentRect.center + (ControlStyles.Ahead(direction) * ((Side / 2) - 6));
                    // Light around dark is visible on all dice.
                    ControlStyles.DrawArrow(context.painter2D, place, direction, 7.5f, Palette.Sheet);
                    ControlStyles.DrawArrow(context.painter2D, place, direction, 4.5f, Palette.Ink);
                };
                Add(tip);
            }

            public void Show(MoveKind kind, int number, int playerId)
            {
                if (_playerId != playerId)
                {
                    _pip?.RemoveFromHierarchy();
                    Insert(0, _pip = new PipFace(_look, playerId, 46));
                    _playerId = playerId;
                    _shown = null;
                }
                if (_shown == (kind, number)) return;
                _shown = (kind, number);
                var hasDie = kind == MoveKind.Roll || kind == MoveKind.Push;
                Ui.Show(_face, hasDie);
                Ui.Show(_pip, kind == MoveKind.Walk);
                if (!hasDie) return;
                _face.Number = number;
                _face.style.width = _face.style.height = kind == MoveKind.Roll ? Side : Side * 0.55f;
            }
        }
    }
}
