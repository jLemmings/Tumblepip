using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>A flat picture of a Pip with a hat and leaves.</summary>
    internal sealed class PipFace : VisualElement
    {
        private readonly Look _look;
        private readonly int _playerId;

        public PipFace(Look look, int playerId, float size)
        {
            _look = look;
            _playerId = playerId;
            pickingMode = PickingMode.Ignore;
            style.width = style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = contentRect.width;
            var painter = context.painter2D;
            var hasHat = _look.Hat != Hat.None;
            void Oval(Color colour, float x, float y, float width, float height, float degrees = 0)
            {
                painter.fillColor = colour;
                painter.BeginPath();
                var turn = degrees * Mathf.Deg2Rad;
                for (var i = 0; i < 28; i++)
                {
                    var angle = i * 2 * Mathf.PI / 28;
                    float px = Mathf.Cos(angle) * width, py = Mathf.Sin(angle) * height;
                    var point = new Vector2(x + (px * Mathf.Cos(turn)) - (py * Mathf.Sin(turn)), y + (px * Mathf.Sin(turn)) + (py * Mathf.Cos(turn))) * size;
                    if (i == 0) painter.MoveTo(point);
                    else painter.LineTo(point);
                }
                painter.ClosePath();
                painter.Fill();
            }
            void Area(Color colour, params float[] points)
            {
                painter.fillColor = colour;
                painter.BeginPath();
                painter.MoveTo(new Vector2(points[0], points[1]) * size);
                for (var i = 2; i < points.Length; i += 2) painter.LineTo(new Vector2(points[i], points[i + 1]) * size);
                painter.ClosePath();
                painter.Fill();
            }

            var (light, shade) = Palette.LeavesOf(_look.Leaves);
            var y = hasHat ? 0.42f : 0.26f;
            var x = hasHat ? 0.33f : 0.17f;
            Oval(light, 0.5f - x, y, 0.17f, 0.075f, 25);
            Oval(shade, 0.5f + x, y, 0.17f, 0.075f, -25);
            var body = Palette.Player(_playerId);
            Oval(Color.Lerp(body, Palette.Ink, 0.25f), 0.5f, 0.655f, 0.275f, 0.305f);
            Oval(body, 0.5f, 0.65f, 0.25f, 0.28f);
            Oval(Palette.Ink, 0.41f, 0.62f, 0.04f, 0.06f);
            Oval(Palette.Ink, 0.59f, 0.62f, 0.04f, 0.06f);
            Oval(Palette.Cheek, 0.34f, 0.72f, 0.045f, 0.03f);
            Oval(Palette.Cheek, 0.66f, 0.72f, 0.045f, 0.03f);
            switch (_look.Hat)
            {
                case Hat.Acorn:
                    Area(Palette.Ink, 0.48f, 0.2f, 0.52f, 0.2f, 0.52f, 0.32f, 0.48f, 0.32f);
                    Oval(Palette.Acorn, 0.5f, 0.38f, 0.23f, 0.1f);
                    break;
                case Hat.Party:
                    Area(Palette.Face(5), 0.36f, 0.43f, 0.5f, 0.08f, 0.64f, 0.43f);
                    Area(Palette.Face(3), 0.36f, 0.43f, 0.38f, 0.38f, 0.62f, 0.38f, 0.64f, 0.43f);
                    Oval(Palette.Cheek, 0.5f, 0.09f, 0.05f, 0.05f);
                    break;
                case Hat.Straw:
                    Oval(Palette.Straw, 0.5f, 0.41f, 0.34f, 0.06f);
                    Area(Palette.Straw, 0.34f, 0.41f, 0.38f, 0.22f, 0.62f, 0.22f, 0.66f, 0.41f);
                    Area(Palette.Face(1), 0.345f, 0.39f, 0.355f, 0.33f, 0.645f, 0.33f, 0.655f, 0.39f);
                    break;
                case Hat.TopHat:
                    Area(Palette.Ink, 0.26f, 0.38f, 0.74f, 0.38f, 0.74f, 0.43f, 0.26f, 0.43f);
                    Area(Palette.Ink, 0.36f, 0.4f, 0.34f, 0.1f, 0.66f, 0.1f, 0.64f, 0.4f);
                    Area(Palette.Face(1), 0.358f, 0.38f, 0.352f, 0.31f, 0.648f, 0.31f, 0.642f, 0.38f);
                    break;
                case Hat.Crown:
                    Area(Palette.Gold, 0.32f, 0.44f, 0.28f, 0.17f, 0.39f, 0.29f, 0.5f, 0.12f, 0.61f, 0.29f, 0.72f, 0.17f, 0.68f, 0.44f);
                    Oval(Palette.Face(1), 0.5f, 0.36f, 0.035f, 0.035f);
                    break;
            }
        }
    }
}
