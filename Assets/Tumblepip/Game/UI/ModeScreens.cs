using System;
using System.Collections.Generic;
using Tumblepip.Domain;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>Today's game, or its result.</summary>
    internal sealed class DailyScreen : Screen
    {
        private readonly App _app;

        public DailyScreen(App app)
        {
            _app = app;
            AddToClassList("solid");
            var day = App.Today;
            var page = Page(
                Ui.Text(Tr("Daily game"), "heading"),
                Ui.Text(App.DateOf(day), "muted"));
            if (app.Saved.DailyResultOf(day) is var (score, chain))
            {
                page.Add(Ui.Box("card",
                    Ui.Text(score.ToString(), "big-score"),
                    Ui.Text(Tr("Longest chain {0}", chain), "muted centre")));
                page.Add(Ui.Text(Tr("There are new dice tomorrow."), "muted centre"));
                page.Add(Ui.Button("share", Tr("Share"), app.ShareDaily, "primary"));
            }
            else
            {
                page.Add(Ui.Box("card", Ui.Text(Tr(
                    "Everyone starts with the same dice today. You have three minutes and one try. Compare your score with your friends."))));
                var isStarted = app.Saved.DailyGameOf(day) != null;
                page.Add(Ui.Button("start", isStarted ? Tr("Continue") : Tr("Start"), app.PlayDaily, "primary"));
            }
            Add(Ui.Box("column safe", page, Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();
    }

    internal sealed class PuzzlesScreen : Screen
    {
        private readonly App _app;

        public PuzzlesScreen(App app)
        {
            _app = app;
            AddToClassList("solid");
            var solved = app.Saved.SolvedPuzzles;
            var tiles = Ui.Box("tiles");
            for (var i = 0; i < Puzzle.All.Count; i++)
            {
                var index = i;
                tiles.Add(Ui.Button($"puzzle-{i + 1}", (i + 1).ToString(), () => app.PlayPuzzle(index),
                    solved.Contains(i) ? "tile chosen" : "tile"));
            }
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("Puzzles"), "heading"),
                    Ui.Text(Tr("Make all dice sink before you run out of moves. Take your time: nothing happens until you move."), "muted"),
                    Ui.Text(Tr("{0} of {1} solved", solved.Count, Puzzle.All.Count), "card-title"),
                    tiles),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();
    }

    /// <summary>Choose computer opponents.</summary>
    internal sealed class ComputerScreen : Screen
    {
        private readonly App _app;

        public ComputerScreen(App app)
        {
            _app = app;
            AddToClassList("solid");
            var levels = new List<string>();
            foreach (BotLevel level in Enum.GetValues(typeof(BotLevel))) levels.Add(NameOf(level));
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("Against the computer"), "heading"),
                    Ui.Text(Tr("The highest score after three minutes wins."), "muted"),
                    Ui.Text(Tr("Opponents"), "card-title"),
                    Choice("opponents", new[] { "1", "2", "3" }, app.Saved.Opponents - 1, i => app.Saved.Opponents = i + 1),
                    Ui.Text(Tr("Difficulty"), "card-title"),
                    Choice("level", levels, (int)app.Saved.OpponentLevel, i => app.Saved.OpponentLevel = (BotLevel)i)),
                Ui.Button("start", Tr("Start"), app.PlayComputer, "primary"),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public static string NameOf(BotLevel level) => level switch
        {
            BotLevel.Easy => Tr("Easy"),
            BotLevel.Medium => Tr("Medium"),
            _ => Tr("Hard"),
        };

        public override void Back() => _app.ShowHome();

        private static VisualElement Choice(string name, IReadOnlyList<string> texts, int chosen, Action<int> choose)
        {
            var row = Ui.Box("row");
            for (var i = 0; i < texts.Count; i++)
            {
                var index = i;
                var button = Ui.Button($"{name}-{i + 1}", texts[i], () =>
                {
                    choose(index);
                    for (var other = 0; other < row.childCount; other++)
                        row[other].EnableInClassList("chosen", other == index);
                }, "choice grow");
                button.EnableInClassList("chosen", i == chosen);
                row.Add(button);
            }
            return row;
        }
    }
}
