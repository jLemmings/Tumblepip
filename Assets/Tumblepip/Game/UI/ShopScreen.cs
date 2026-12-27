using System;
using System.Collections.Generic;
using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>Other dice and landscapes for coins. A tap shows how it would look, before buying.</summary>
    internal sealed class ShopScreen : Screen
    {
        private readonly App _app;
        private readonly Label _coins = Ui.Text("", "card-title");
        private readonly VisualElement _preview = Ui.Box("shop-preview");
        private readonly VisualElement _dice = Ui.Box("row shelf");
        private readonly VisualElement _worlds = Ui.Box("row shelf");
        private readonly Label _hint = Ui.Text("", "muted centre shop-hint");
        private readonly Button _action;
        private DiceSkin _skin;
        private World _world;
        private bool _isWorld;

        public ShopScreen(App app)
        {
            _app = app;
            _skin = app.Saved.DiceSkin;
            _world = app.Saved.World;
            _action = Ui.Button("action", "", Act, "primary");
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Box("row", Ui.Text(Tr("Shop"), "heading grow"), new Coin(20), _coins),
                    _preview,
                    Ui.Text(Tr("Dice"), "card-title"),
                    _dice,
                    Ui.Text(Tr("Landscapes"), "card-title"),
                    _worlds,
                    Ui.Text(Tr("Earn coins by playing, solving puzzles and coming back every day. They never cost real money."), "muted centre")),
                _hint,
                Ui.Box("shop-footer", _action, Ui.Button("back", Tr("Back"), Back))));
            Build();
        }

        public override void Back() => _app.ShowHome();

        private static string NameOf(DiceSkin skin) => skin switch
        {
            DiceSkin.Paper => Tr("Paper"),
            DiceSkin.Pastel => Tr("Pastel"),
            DiceSkin.Stripes => Tr("Stripes"),
            DiceSkin.Confetti => Tr("Confetti"),
            DiceSkin.Midnight => Tr("Midnight"),
            _ => Tr("Royal"),
        };

        private static string NameOf(World world) => world switch
        {
            World.Sunset => Tr("Sunset"),
            World.Meadow => Tr("Meadow"),
            World.Winter => Tr("Winter"),
            World.Island => Tr("Island"),
            _ => Tr("Night"),
        };

        private void Build()
        {
            var saved = _app.Saved;
            _coins.text = saved.Coins.ToString();
            _preview.Clear();
            _preview.Add(new WorldPicture(_world));
            var row = Ui.Box("row centred fill");
            for (var number = 1; number <= 6; number++)
            {
                var face = new DieFace(number, 40, true, _skin);
                face.AddToClassList("shop-die");
                row.Add(face);
            }
            _preview.Add(row);

            _dice.Clear();
            foreach (DiceSkin skin in Enum.GetValues(typeof(DiceSkin)))
            {
                _dice.Add(Tile($"dice-{(int)skin}", new DieFace(((int)skin % 6) + 1, 36, true, skin), Shop.PriceOf(skin),
                    saved.Owns(skin), !_isWorld && skin == _skin, skin == saved.DiceSkin, () =>
                    {
                        _skin = skin;
                        _isWorld = false;
                    }));
            }
            _worlds.Clear();
            foreach (World world in Enum.GetValues(typeof(World)))
            {
                var picture = Ui.Box("shop-world", new WorldPicture(world));
                _worlds.Add(Tile($"world-{(int)world}", picture, Shop.PriceOf(world), saved.Owns(world),
                    _isWorld && world == _world, world == saved.World, () =>
                    {
                        _world = world;
                        _isWorld = true;
                    }));
            }

            var isOwned = _isWorld ? saved.Owns(_world) : saved.Owns(_skin);
            var isUsed = _isWorld ? _world == saved.World : _skin == saved.DiceSkin;
            var price = _isWorld ? Shop.PriceOf(_world) : Shop.PriceOf(_skin);
            var missing = isOwned ? 0 : Mathf.Max(0, price - saved.Coins);
            _hint.text = (_isWorld ? NameOf(_world) : NameOf(_skin)) + (missing > 0 ? "  ·  " + Tr("{0} coins missing", missing) : "");
            _action.text = isUsed ? Tr("In use") : isOwned ? Tr("Use") : Tr("Buy for {0} coins", price);
            _action.SetEnabled(!isUsed && missing == 0);
        }

        private VisualElement Tile(string name, VisualElement picture, int price, bool isOwned, bool isChosen, bool isUsed, Action choose)
        {
            var tile = Ui.Button(name, "", () =>
            {
                choose();
                Build();
            }, isChosen ? "shop-tile chosen" : "shop-tile");
            tile.Add(picture);
            if (isUsed) tile.Add(new Mark(true, 15));
            else tile.Add(Ui.Text(isOwned ? "" : price.ToString(), "shop-price"));
            return tile;
        }

        private void Act()
        {
            var isNew = _isWorld ? _app.Saved.Buy(_world) : _app.Saved.Buy(_skin);
            if (_isWorld) _app.Saved.World = _world;
            else _app.Saved.DiceSkin = _skin;
            _app.UseSkins();
            if (isNew) _app.PlaySuccess();
            else _app.PlayKnock();
            Build();
        }
    }

    /// <summary>A round piece of golden paper.</summary>
    internal sealed class Coin : VisualElement
    {
        public Coin(float size)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("coin");
            style.width = style.height = size;
            generateVisualContent += context =>
            {
                var painter = context.painter2D;
                var centre = contentRect.center;
                void Disc(Color colour, float radius)
                {
                    painter.fillColor = colour;
                    painter.BeginPath();
                    painter.Arc(centre, radius * contentRect.width, 0, 360);
                    painter.Fill();
                }
                Disc(Palette.Acorn, 0.5f);
                Disc(Palette.Gold, 0.43f);
                Disc(Palette.Acorn, 0.14f);
            };
        }
    }

    /// <summary>A small picture of a landscape that fills its parent.</summary>
    internal sealed class WorldPicture : VisualElement
    {
        public WorldPicture(World world)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            var look = WorldLook.Of(world);
            generateVisualContent += context =>
            {
                float width = contentRect.width, height = contentRect.height;
                var painter = context.painter2D;
                void Area(Color colour, IEnumerable<Vector2> points)
                {
                    painter.fillColor = colour;
                    painter.BeginPath();
                    var isFirst = true;
                    foreach (var point in points)
                    {
                        if (isFirst) painter.MoveTo(point);
                        else painter.LineTo(point);
                        isFirst = false;
                    }
                    painter.ClosePath();
                    painter.Fill();
                }
                Area(look.Sky, new[] { Vector2.zero, new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) });
                painter.fillColor = look.Sun;
                painter.BeginPath();
                painter.Arc(new Vector2(width * 0.76f, height * 0.27f), height * 0.16f, 0, 360);
                painter.Fill();
                for (var hill = 0; hill < 4; hill++)
                {
                    var points = new List<Vector2> { new Vector2(0, height) };
                    for (var i = 0; i <= 24; i++)
                        points.Add(new Vector2(width * i / 24, height * (0.45f + (hill * 0.16f) + (0.05f * Mathf.Sin((i * 0.32f) + (hill * 2.3f))))));
                    points.Add(new Vector2(width, height));
                    Area(look.Hills[hill], points);
                }
            };
        }
    }
}
