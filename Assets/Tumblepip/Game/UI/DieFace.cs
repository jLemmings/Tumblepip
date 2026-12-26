using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>A flat picture of one side of a die.</summary>
    internal sealed class DieFace : VisualElement
    {
        private readonly bool _isSolid;
        private int _number;

        /// <param name="isSolid">False for only the dots, on something that already has a colour.</param>
        public DieFace(int number, float size, bool isSolid = true)
        {
            pickingMode = PickingMode.Ignore;
            _isSolid = isSolid;
            style.width = style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
            Number = number;
        }

        public int Number
        {
            get => _number;
            set
            {
                if (_number == value) return;
                _number = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = contentRect.width;
            var painter = context.painter2D;
            if (_isSolid)
            {
                // A line with round corners around a smaller square gives a rounded one.
                var corner = size * 0.08f;
                painter.fillColor = painter.strokeColor = Palette.Face(_number);
                painter.lineWidth = corner;
                painter.lineJoin = LineJoin.Round;
                float low = corner / 2, high = size - low;
                painter.BeginPath();
                painter.MoveTo(new Vector2(low, low));
                painter.LineTo(new Vector2(high, low));
                painter.LineTo(new Vector2(high, high));
                painter.LineTo(new Vector2(low, high));
                painter.ClosePath();
                painter.Fill();
                painter.Stroke();
            }
            painter.fillColor = Palette.DiePip;
            foreach (var dot in DieArt.Dots(_number))
            {
                painter.BeginPath();
                painter.Arc(dot * size, size * (_number == 1 ? 0.15f : 0.105f), 0, 360);
                painter.Fill();
            }
        }
    }
}
