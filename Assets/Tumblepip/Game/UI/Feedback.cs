using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>A tick in a green circle, or a cross in a red one.</summary>
    internal sealed class Mark : VisualElement
    {
        private readonly bool _isRight;

        public Mark(bool isRight, float size)
        {
            _isRight = isRight;
            pickingMode = PickingMode.Ignore;
            AddToClassList("mark");
            style.width = style.height = size;
            generateVisualContent += context => Draw(context.painter2D, contentRect.center, contentRect.width / 2, _isRight);
        }

        public static void Draw(Painter2D painter, Vector2 centre, float radius, bool isRight)
        {
            painter.fillColor = isRight ? Palette.LeafShade : Palette.Face(1);
            painter.BeginPath();
            painter.Arc(centre, radius, 0, 360);
            painter.Fill();
            painter.strokeColor = Palette.DiePip;
            painter.lineWidth = radius * 0.28f;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            if (isRight)
            {
                painter.MoveTo(centre + (new Vector2(-0.45f, 0.05f) * radius));
                painter.LineTo(centre + (new Vector2(-0.1f, 0.4f) * radius));
                painter.LineTo(centre + (new Vector2(0.48f, -0.35f) * radius));
            }
            else
            {
                painter.MoveTo(centre + (new Vector2(-0.35f, -0.35f) * radius));
                painter.LineTo(centre + (new Vector2(0.35f, 0.35f) * radius));
                painter.MoveTo(centre + (new Vector2(0.35f, -0.35f) * radius));
                painter.LineTo(centre + (new Vector2(-0.35f, 0.35f) * radius));
            }
            painter.Stroke();
        }
    }

    /// <summary>One circle for each lesson. The ones that are done have a tick.</summary>
    internal sealed class Steps : VisualElement
    {
        private const float Size = 20;
        private const float Gap = 8;

        private readonly int _count;
        private int _done = -1;

        public Steps(int count)
        {
            _count = count;
            pickingMode = PickingMode.Ignore;
            style.height = Size;
            style.width = (count * (Size + Gap)) - Gap;
            generateVisualContent += Draw;
        }

        public int Done
        {
            get => _done;
            set
            {
                if (_done == value) return;
                _done = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            for (var i = 0; i < _count; i++)
            {
                var centre = new Vector2((Size / 2) + (i * (Size + Gap)), Size / 2);
                if (i < _done)
                {
                    Mark.Draw(painter, centre, Size / 2, true);
                    continue;
                }
                var colour = Palette.Ink;
                colour.a = i == _done ? 1 : 0.35f;
                painter.strokeColor = colour;
                painter.lineWidth = 2;
                painter.BeginPath();
                painter.Arc(centre, (Size / 2) - 1, 0, 360);
                painter.Stroke();
            }
        }
    }

    /// <summary>A big green sign and paper snippets that fly out behind it, for something that was right.</summary>
    internal sealed class Celebration : VisualElement
    {
        /// <summary>How long to wait before covering it with something else.</summary>
        public const float Seconds = 1.5f;

        private const float FadeSeconds = 0.3f;
        private const int Snippets = 70;

        private readonly float _startedAt = Time.unscaledTime;
        private readonly VisualElement _sign;
        private readonly Vector2 _centre;
        private readonly (Vector2 Speed, float Spin, Color Colour)[] _snippets = new (Vector2, float, Color)[Snippets];

        public Celebration(string text, Vector2 centre)
        {
            _centre = centre;
            name = "celebration";
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            for (var i = 0; i < Snippets; i++)
            {
                var angle = Random.Range(-Mathf.PI, 0);
                _snippets[i] = (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(140f, 420f),
                    Random.Range(4f, 12f) * (i % 2 == 0 ? 1 : -1), Palette.Face((i % 6) + 1));
            }
            generateVisualContent += Draw;
            _sign = Ui.Box("sign-right row", new Mark(true, 38), Ui.Text(text, "sign-text"));
            Paper.Make(_sign, Palette.Good);
            _sign.style.left = centre.x;
            _sign.style.top = centre.y;
            Add(_sign);
            schedule.Execute(Step).Every(16);
            Step();
        }

        private float Age => Time.unscaledTime - _startedAt;

        private void Step()
        {
            if (Age > Seconds + FadeSeconds)
            {
                RemoveFromHierarchy();
                return;
            }
            var size = Ui.Arrival(Age);
            _sign.style.scale = new Scale(new Vector2(size, size));
            style.opacity = Mathf.Clamp01((Seconds + FadeSeconds - Age) / FadeSeconds);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var age = Age;
            foreach (var (speed, spin, colour) in _snippets)
            {
                // Paper is quick at first and then sails down.
                var flown = speed * (1 - Mathf.Exp(-3 * age)) / 2;
                var at = _centre + flown + new Vector2(Mathf.Sin((age * 5) + spin) * 8, 110 * age * age);
                var turn = age * spin;
                var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 6;
                // Turning over, it looks narrower.
                var across = new Vector2(-along.y, along.x) * (0.15f + (0.6f * Mathf.Abs(Mathf.Cos(turn * 1.7f))));
                painter.fillColor = colour;
                painter.BeginPath();
                painter.MoveTo(at + along + across);
                painter.LineTo(at + along - across);
                painter.LineTo(at - along - across);
                painter.LineTo(at - along + across);
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
