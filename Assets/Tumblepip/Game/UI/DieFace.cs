using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>A flat picture of one side of a die.</summary>
    internal sealed class DieFace : VisualElement
    {
        private readonly bool _isSolid;
        private readonly DiceSkin _skin;
        private int _number;

        /// <param name="isSolid">False for only the dots, on something that already has a colour.</param>
        /// <param name="skin">Null for the one in use.</param>
        public DieFace(int number, float size, bool isSolid = true, DiceSkin? skin = null)
        {
            pickingMode = PickingMode.Ignore;
            _isSolid = isSolid;
            _skin = skin ?? DieArt.Skin;
            style.width = style.height = size;
            style.flexShrink = 0;
            if (isSolid) style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = size * 0.08f;
            else generateVisualContent += Draw;
            Number = number;
        }

        public int Number
        {
            get => _number;
            set
            {
                if (_number == value) return;
                _number = value;
                if (_isSolid) style.backgroundImage = DieArt.SideOf(_skin, value);
                else MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = contentRect.width;
            var painter = context.painter2D;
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
