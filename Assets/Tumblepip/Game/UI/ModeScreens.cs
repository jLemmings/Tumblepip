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
            Add(Ui.Box("column sheet", page, Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();
    }

    /// <summary>What to play alone.</summary>
    internal sealed class ModesScreen : Screen
    {
        private readonly App _app;

        public ModesScreen(App app)
        {
            _app = app;
            VisualElement Solo(string name, int number, GameMode mode)
            {
                var best = app.Saved.BestScoreOf(mode);
                return Card(name, number, NameOf(mode), RulesOf(mode), best == 0 ? "" : Tr("Best score {0}", best),
                    () => app.PlaySolo(mode));
            }
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Choose a game"), "heading"),
                    Solo("endless", 4, GameMode.Endless),
                    Solo("countdown", 1, GameMode.Countdown),
                    Solo("orders", 5, GameMode.Orders),
                    Card("blueprint", 6, NameOf(GameMode.Blueprint), RulesOf(GameMode.Blueprint),
                        Tr("Level {0}  ·  {1} solved the shortest way", app.Saved.BlueprintLevel, app.Saved.BlueprintStars),
                        () => app.PlayBlueprint(app.Saved.BlueprintLevel))),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public static string NameOf(GameMode mode) => mode switch
        {
            GameMode.Endless => Tr("Endless"),
            GameMode.Territory => Tr("Territory"),
            GameMode.Countdown => Tr("Countdown"),
            GameMode.Orders => Tr("Orders"),
            GameMode.Blueprint => Tr("Blueprint"),
            _ => Tr("Versus"),
        };

        public static string RulesOf(GameMode mode) => mode switch
        {
            GameMode.Endless => Tr("Keep the board from filling up for as long as you can."),
            GameMode.Territory => Tr("Dice colour their cells when they sink. Whoever has the most cells after three minutes wins."),
            GameMode.Countdown => Tr("You have one minute, and every match adds time."),
            GameMode.Orders => Tr("Sink the dice that are asked for. If you are too late, extra dice arrive."),
            GameMode.Blueprint => Tr("Roll the dice onto the marked cells, with the right number on top. Take your time."),
            _ => Tr("The highest score after three minutes wins."),
        };

        public override void Back() => _app.ShowHome();

        private static VisualElement Card(string name, int number, string title, string rules, string result, Action clicked)
        {
            var card = Ui.Button(name, "", clicked, $"mode fun fun-{number}");
            card.Add(new DieFace(number, 44, false));
            card.Add(Ui.Box("mode-text", Ui.Text(title, "mode-title"), Ui.Text(rules, "mode-rules"),
                result.Length == 0 ? null : Ui.Text(result, "mode-result")));
            return card;
        }
    }

    internal sealed class PuzzlesScreen : Screen
    {
        private readonly App _app;

        public PuzzlesScreen(App app)
        {
            _app = app;
            var solved = app.Saved.SolvedPuzzles;
            VisualElement first = Ui.Box("tiles"), second = Ui.Box("tiles");
            for (var i = 0; i < Puzzle.All.Count; i++)
            {
                var tiles = i < Puzzle.SecondPart ? first : second;
                var index = i;
                tiles.Add(Ui.Button($"puzzle-{i + 1}", (i + 1).ToString(), () => app.PlayPuzzle(index),
                    solved.Contains(i) ? "tile chosen" : "tile"));
            }
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Puzzles"), "heading"),
                    Ui.Text(Tr("Make all dice sink before you run out of moves. Take your time: nothing happens until you move."), "muted"),
                    Ui.Text(Tr("{0} of {1} solved", solved.Count, Puzzle.All.Count), "card-title"),
                    first,
                    Ui.Text(Tr("More puzzles"), "card-title"),
                    second),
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
            var levels = new List<string>();
            var rules = Ui.Text(ModesScreen.RulesOf(app.Saved.OpponentMode), "muted");
            var modes = new[] { GameMode.Versus, GameMode.Territory };
            foreach (BotLevel level in Enum.GetValues(typeof(BotLevel))) levels.Add(NameOf(level));
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Against the computer"), "heading"),
                    Choice("mode", new[] { ModesScreen.NameOf(modes[0]), ModesScreen.NameOf(modes[1]) },
                        Array.IndexOf(modes, app.Saved.OpponentMode), i =>
                        {
                            app.Saved.OpponentMode = modes[i];
                            rules.text = ModesScreen.RulesOf(modes[i]);
                        }),
                    rules,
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
