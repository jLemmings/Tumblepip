using System;
using Tumblepip.Domain;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tumblepip.UI
{
    /// <summary>Short ways to build the screens. The looks are in Style.uss.</summary>
    internal static class Ui
    {
        public static VisualElement Box(string classes, params VisualElement[] children)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            AddClasses(box, classes);
            foreach (var child in children)
                if (child != null) box.Add(child);
            return box;
        }

        public static Label Text(string text, string classes = "body")
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            AddClasses(label, classes);
            return label;
        }

        /// <param name="name">Tests find the button by it.</param>
        public static Button Button(string name, string text, Action clicked, string classes = "")
        {
            var button = new Button(clicked) { name = name, text = text };
            AddClasses(button, "button " + classes);
            return button;
        }

        public static Toggle Switch(string name, string text, bool value, Action<bool> changed)
        {
            var toggle = new Toggle(text) { name = name, value = value };
            toggle.AddToClassList("switch");
            toggle.RegisterValueChangedCallback(e => changed(e.newValue));
            return toggle;
        }

        public static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public static string Time(int ticks)
        {
            var seconds = (ticks + GameConfig.TicksPerSecond - 1) / GameConfig.TicksPerSecond;
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        /// <summary>A size that goes from 0 to 1, a bit too far, and back.</summary>
        public static float Arrival(float seconds)
        {
            var t = Mathf.Clamp01(seconds / 0.4f) - 1;
            return 1 + (2.7f * t * t * t) + (1.7f * t * t);
        }

        private static void AddClasses(VisualElement element, string classes)
        {
            foreach (var name in classes.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                element.AddToClassList(name);
                if (name == "button" || name == "card" || name == "dialog" || name == "sheet" || name == "arrow") Paper.Make(element);
            }
        }
    }
}
