using System;
using System.Collections.Generic;
using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>
    /// The start screen: signs along a path through the hills. The letters on
    /// the string play notes, and swiping moves the Pip on the hill.
    /// </summary>
    internal sealed class HomeScreen : Screen
    {
        private const string Name = "Tumblepip";
        private const float SwingSeconds = 1.4f;

        /// <summary>How far the string hangs down in the middle.</summary>
        private const float Sag = 24;

        /// <summary>Half tones of a major scale, one for each letter.</summary>
        private static readonly int[] Notes = { 0, 2, 4, 5, 7, 9, 11, 12, 14 };

        private readonly App _app;
        private readonly VisualElement[] _letters = new VisualElement[Name.Length];
        private readonly float[] _pushedAt = new float[Name.Length];
        private readonly List<VisualElement> _signs = new List<VisualElement>();
        private readonly VisualElement _path = Ui.Box("fill");
        private readonly float _openedAt = Time.unscaledTime;
        private bool _isArriving;

        /// <param name="isFirst">Lets everything drop in, once after the app starts.</param>
        public HomeScreen(App app, bool isFirst)
        {
            _app = app;
            _isArriving = isFirst;
            Add(new SwipeArea(app.SteerPip, () => { }));

            var title = Ui.Box("letters");
            title.generateVisualContent += DrawString;
            for (var i = 0; i < Name.Length; i++)
            {
                var index = i;
                var letter = Ui.Text(Name[i].ToString(), "letter");
                letter.name = $"letter-{i + 1}";
                letter.pickingMode = PickingMode.Position;
                letter.usageHints = UsageHints.DynamicTransform;
                Paper.Make(letter, Palette.Face((i % 6) + 1));
                letter.RegisterCallback<PointerDownEvent>(_ => Push(index));
                _pushedAt[i] = -10;
                _letters[i] = letter;
                title.Add(letter);
            }

            var best = app.Saved.BestScore == 0
                ? null
                : Ui.Text(Tr("Best score {0}  ·  Longest chain {1}", app.Saved.BestScore, app.Saved.BestChain), "best");
            var play = app.Saved.SoloGame == null
                ? Ui.Box("row centred", Sign("play", Tr("Play"), app.ChooseMode, "sign-main"))
                : Ui.Box("row",
                    Sign("continue", Tr("Continue"), app.ContinueSolo, "sign-main grow left"),
                    Sign("play", Tr("Play"), app.ChooseMode, "sign-play grow"));
            _path.generateVisualContent += DrawPath;
            var menu = Ui.Box("menu",
                _path,
                play,
                Ui.Box("row signs",
                    Sign("daily", Tr("Daily game"), app.ShowDaily, "sign-daily"),
                    Sign("puzzles", Tr("Puzzles"), app.ShowPuzzles, "sign-puzzles low")),
                Ui.Box("row signs",
                    Sign("computer", Tr("Computer"), app.ShowComputer, "sign-computer"),
                    Sign("together", Tr("Friends"), app.ShowTogether, "sign-friends low")),
                Ui.Box("row bottom",
                    Ui.Button("how", Tr("How to play"), app.ShowHelp, "quiet on-dark"),
                    Ui.Button("garden", Tr("Garden"), app.ShowGarden, app.HasNewInGarden ? "primary" : "quiet on-dark"),
                    Ui.Button("shop", Tr("Shop"), app.ShowShop, "quiet on-dark"),
                    Ui.Button("settings", Tr("Settings"), app.ShowSettings, "quiet on-dark")));
            menu.RegisterCallback<GeometryChangedEvent>(_ => _path.MarkDirtyRepaint());
            Add(Ui.Box("column safe home",
                Ui.Box("home-title",
                    title,
                    best,
                    app.Build.IsDev ? Ui.Text("DEV", "badge") : null),
                Ui.Box("grow"),
                menu));
            if (app.HasGift) Add(GiftPanel());
        }

        /// <summary>The gifts of a week, with today's to collect.</summary>
        private VisualElement GiftPanel()
        {
            var today = _app.Saved.Gifts % Shop.Gifts.Count;
            var days = Ui.Box("row gifts");
            for (var i = 0; i < Shop.Gifts.Count; i++)
            {
                days.Add(Ui.Box(i == today ? "card gift gift-today" : "card gift",
                    i < today ? (VisualElement)new Mark(true, 20) : new Coin(20), Ui.Text(Shop.Gifts[i].ToString(), "gift-coins")));
            }
            var coins = Shop.Gifts[today];
            var panel = Ui.Box("overlay gift-panel");
            panel.pickingMode = PickingMode.Position;
            panel.Add(Ui.Box("dialog",
                Ui.Text(Tr("Good to see you!"), "heading"),
                Ui.Text(Tr("Here is your gift for today. There is another one tomorrow."), "muted centre"),
                days,
                Ui.Button("collect", Tr("Collect {0} coins", coins), () =>
                {
                    _app.CollectGift();
                    panel.RemoveFromHierarchy();
                    Add(new Celebration(Tr("+{0} coins", coins), layout.size / 2));
                }, "primary")));
            return panel;
        }

        public override void Back() => Application.Quit();

        public override void Refresh()
        {
            var now = Time.unscaledTime;
            var age = now - _openedAt;
            for (var i = 0; i < _letters.Length; i++)
            {
                var since = now - _pushedAt[i];
                var swing = since > SwingSeconds ? 0
                    : Mathf.Sin(since / SwingSeconds * Mathf.PI * 5) * 55 * (1 - (since / SwingSeconds));
                var drop = _isArriving ? (1 - Ui.Arrival(age - (i * 0.05f))) * -160 : 0;
                _letters[i].style.translate = new Translate(0, Hang((i + 0.5f) / _letters.Length) + drop);
                _letters[i].style.rotate = new Rotate((i % 2 == 0 ? -3 : 3) + (Mathf.Sin((now * 1.6f) + (i * 0.8f)) * 3) + swing);
            }
            if (!_isArriving) return;
            for (var i = 0; i < _signs.Count; i++)
            {
                var size = Ui.Arrival(age - 0.3f - (i * 0.07f));
                _signs[i].style.scale = new Scale(new Vector2(size, size));
            }
            if (age < 1.5f) return;
            _isArriving = false;
            foreach (var sign in _signs) sign.style.scale = StyleKeyword.Null;
        }

        private void Push(int letter)
        {
            _pushedAt[letter] = Time.unscaledTime;
            _app.PlayNote(Notes[letter]);
        }

        private static float Hang(float share) => 4 * Sag * share * (1 - share);

        private Button Sign(string name, string text, Action clicked, string classes)
        {
            var sign = Ui.Button(name, text, () =>
            {
                _app.PlayKnock();
                clicked();
            }, "sign " + classes);
            _signs.Add(sign);
            return sign;
        }

        private static void DrawString(MeshGenerationContext context)
        {
            var width = context.visualElement.layout.width;
            var painter = context.painter2D;
            painter.strokeColor = Palette.OnSky;
            painter.lineWidth = 2.5f;
            painter.BeginPath();
            for (var i = -2; i <= 26; i++)
            {
                var share = i / 24f;
                var point = new Vector2(share * width, Hang(share) + 3);
                if (i == -2) painter.MoveTo(point);
                else painter.LineTo(point);
            }
            painter.Stroke();
        }

        /// <summary>Dots from sign to sign, starting at Play.</summary>
        private void DrawPath(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.fillColor = Palette.Sheet;
            for (var i = _signs.Count - 4; i < _signs.Count; i++)
            {
                Vector2 from = _path.WorldToLocal(_signs[i - 1].worldBound.center), to = _path.WorldToLocal(_signs[i].worldBound.center);
                if (float.IsNaN(from.x) || float.IsNaN(to.x)) return;
                var away = to - from;
                var bend = new Vector2(-away.y, away.x) * (i % 2 == 0 ? 0.18f : -0.18f);
                var dots = Mathf.RoundToInt(away.magnitude / 15);
                for (var d = 0; d < dots; d++)
                {
                    var share = d / (float)dots;
                    painter.BeginPath();
                    painter.Arc(from + (away * share) + (bend * Mathf.Sin(share * Mathf.PI)), 4, 0, 360);
                    painter.Fill();
                }
            }
        }
    }
}
