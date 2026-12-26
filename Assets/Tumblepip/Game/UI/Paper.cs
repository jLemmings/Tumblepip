using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>
    /// Draws an element as a piece of cut paper with a shadow. The style sheet
    /// sets the colour with --paper and how far it floats with --lift.
    /// </summary>
    internal sealed class Paper
    {
        private static readonly CustomStyleProperty<Color> ColourStyle = new CustomStyleProperty<Color>("--paper");
        private static readonly CustomStyleProperty<float> LiftStyle = new CustomStyleProperty<float>("--lift");

        private readonly VisualElement _element;
        private readonly bool _isFixed;
        private Color _colour;
        private float _lift = 4;

        private Paper(VisualElement element, Color? colour)
        {
            _element = element;
            _isFixed = colour != null;
            _colour = colour ?? Color.clear;
            element.RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                if (!_isFixed) _colour = e.customStyle.TryGetValue(ColourStyle, out var found) ? found : Color.clear;
                _lift = e.customStyle.TryGetValue(LiftStyle, out var lift) ? lift : 4;
                element.MarkDirtyRepaint();
            });
            // Before anything that is already there, which includes a button's text.
            element.generateVisualContent = Draw + element.generateVisualContent;
        }

        public Color Colour
        {
            set
            {
                if (_colour == value) return;
                _colour = value;
                _element.MarkDirtyRepaint();
            }
        }

        /// <param name="colour">Only if the style sheet can't know it, such as a player's.</param>
        public static Paper Make(VisualElement element, Color? colour = null) => new Paper(element, colour);

        private void Draw(MeshGenerationContext context)
        {
            if (_colour.a <= 0) return;
            float width = _element.layout.width, height = _element.layout.height;
            if (!(width > 0 && height > 0)) return;
            var painter = context.painter2D;
            // Cut by hand: no corner is quite where it should be, but always the same.
            var cut = Mathf.Min(2.5f, height * 0.05f);
            var odd = Mathf.RoundToInt(width) % 2 == 0;
            var corners = new[]
            {
                new Vector2(odd ? cut : 0, 0), new Vector2(width, odd ? 0 : cut),
                new Vector2(width - (odd ? cut : 0), height), new Vector2(0, height - (odd ? 0 : cut)),
            };
            if (_lift > 0)
            {
                var shade = Palette.Ink;
                shade.a = 0.32f * _colour.a;
                Fill(painter, corners, new Vector2(_lift * 0.7f, _lift), shade);
            }
            Fill(painter, corners, Vector2.zero, _colour);
            painter.strokeColor = new Color(1, 1, 1, 0.35f * _colour.a);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(corners[0] + (Vector2.up * 0.75f));
            painter.LineTo(corners[1] + (Vector2.up * 0.75f));
            painter.Stroke();
        }

        private static void Fill(Painter2D painter, Vector2[] corners, Vector2 offset, Color colour)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            painter.MoveTo(corners[0] + offset);
            for (var i = 1; i < corners.Length; i++) painter.LineTo(corners[i] + offset);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
