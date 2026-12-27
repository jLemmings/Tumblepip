using System;
using Tumblepip.Session;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>
    /// What grew from the dice that were sunk, and what Pip can wear. Leaves
    /// the hill free, where both can be seen.
    /// </summary>
    internal sealed class GardenScreen : Screen
    {
        private readonly App _app;
        private readonly VisualElement _hats = Ui.Box("row");
        private readonly VisualElement _leaves = Ui.Box("row");
        private readonly Label _hint = Ui.Text("", "muted centre look-hint");

        public GardenScreen(App app)
        {
            _app = app;
            Add(new SwipeArea(app.SteerPip, () => { }));
            var seeds = app.Saved.Seeds;
            var grown = Garden.GrownWith(seeds);
            var isFull = grown == Garden.Plants.Count;
            var bar = Ui.Box("seeds-bar");
            if (!isFull)
            {
                var from = grown == 0 ? 0 : Garden.Plants[grown - 1].Seeds;
                bar.style.width = Length.Percent(100f * (seeds - from) / (Garden.Plants[grown].Seeds - from));
            }
            Add(Ui.Box("column garden",
                Ui.Box("grow"),
                Ui.Box("column sheet garden-sheet",
                    Ui.Box("row", Ui.Text(Tr("Garden"), "heading grow"), Ui.Text(Tr("{0} seeds", seeds), "card-title")),
                    Ui.Box("order-track", bar),
                    Ui.Text(isFull
                        ? Tr("Everything has grown. What a garden!")
                        : Tr("Every die you sink is a seed. Next at {0}: {1}", Garden.Plants[grown].Seeds, NameOf(Garden.Plants[grown].Plant)), "muted centre"),
                    _hats,
                    _leaves,
                    _hint,
                    Ui.Button("back", Tr("Back"), Back))));
            _hint.text = Tr("Tap what Pip should wear. The pale ones are still locked.");
            BuildLooks();
        }

        public override void Back() => _app.ShowHome();

        public static string NameOf(Plant plant) => plant switch
        {
            Plant.Flower => Tr("Flower"),
            Plant.Bush => Tr("Bush"),
            Plant.Tree => Tr("Apple tree"),
            Plant.Mushroom => Tr("Mushroom"),
            Plant.House => Tr("House"),
            Plant.Pip => Tr("A friend for Pip"),
            Plant.Windmill => Tr("Windmill"),
            _ => Tr("Balloon"),
        };

        private static string TextOf(Milestone milestone) => milestone.Kind switch
        {
            MilestoneKind.Seeds => Tr("Collect {0} seeds.", milestone.Amount),
            MilestoneKind.Chain => Tr("Reach a chain of {0}.", milestone.Amount),
            MilestoneKind.Puzzles => Tr("Solve {0} puzzles.", milestone.Amount),
            _ => Tr("Solve {0} blueprints.", milestone.Amount),
        };

        private void BuildLooks()
        {
            var look = _app.Saved.Look;
            _hats.Clear();
            _leaves.Clear();
            foreach (Hat hat in Enum.GetValues(typeof(Hat)))
                _hats.Add(Tile($"hat-{(int)hat}", new Look(hat, look.Leaves), Garden.MilestoneOf(hat), hat == look.Hat));
            foreach (Leaves leaves in Enum.GetValues(typeof(Leaves)))
                _leaves.Add(Tile($"leaves-{(int)leaves}", new Look(look.Hat, leaves), Garden.MilestoneOf(leaves), leaves == look.Leaves));
        }

        private VisualElement Tile(string name, Look look, Milestone? milestone, bool isChosen)
        {
            var progress = _app.Saved.Progress;
            var isUnlocked = Garden.IsUnlocked(milestone, progress);
            var tile = Ui.Button(name, "", () =>
            {
                if (isUnlocked)
                {
                    _app.Dress(look);
                    BuildLooks();
                    _hint.text = "";
                    return;
                }
                var wanted = milestone.Value;
                _hint.text = TextOf(wanted) + $"  {Mathf.Min(progress.Of(wanted.Kind), wanted.Amount)}/{wanted.Amount}";
            }, isChosen ? "look chosen" : "look");
            var face = new PipFace(look, 0, 42);
            if (!isUnlocked) face.style.opacity = 0.3f;
            tile.Add(face);
            return tile;
        }
    }
}
