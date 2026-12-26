using System;
using Tumblepip.Domain;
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
            var direction = Mathf.Abs(moved.x) > Mathf.Abs(moved.y)
                ? (moved.x > 0 ? Direction.East : Direction.West)
                : (moved.y > 0 ? Direction.South : Direction.North);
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

    /// <summary>Four arrow buttons. Sliding from one to another works too.</summary>
    internal sealed class ArrowPad : VisualElement
    {
        private readonly Action<Direction> _press;
        private readonly Action _release;
        private readonly VisualElement[] _arrows = new VisualElement[4];
        private int _pointer = -1;
        private Direction? _direction;

        public ArrowPad(Action<Direction> press, Action release)
        {
            _press = press;
            _release = release;
            name = "arrows";
            AddToClassList("pad");
            foreach (var d in Directions.All)
            {
                var arrow = Ui.Box($"arrow arrow-{d.ToString().ToLowerInvariant()}");
                arrow.generateVisualContent += context => DrawArrow(context, d);
                Add(arrow);
                _arrows[(int)d] = arrow;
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

        private void Aim(Vector2 position)
        {
            var p = position - (contentRect.size / 2);
            // The middle keeps the direction, so a thumb resting there doesn't flicker.
            if (p.magnitude < 16) return;
            var direction = Mathf.Abs(p.x) > Mathf.Abs(p.y)
                ? (p.x > 0 ? Direction.East : Direction.West)
                : (p.y > 0 ? Direction.South : Direction.North);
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

        private static void DrawArrow(MeshGenerationContext context, Direction d)
        {
            var centre = context.visualElement.contentRect.center;
            var ahead = new Vector2(d.Dx(), d.Dy());
            var side = new Vector2(-ahead.y, ahead.x);
            var painter = context.painter2D;
            painter.fillColor = Palette.Ink;
            painter.BeginPath();
            painter.MoveTo(centre + (ahead * 10));
            painter.LineTo(centre - (ahead * 7) + (side * 11));
            painter.LineTo(centre - (ahead * 7) - (side * 11));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
