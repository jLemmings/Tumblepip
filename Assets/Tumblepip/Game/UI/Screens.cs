using System;
using System.Collections.Generic;
using System.Linq;
using Tumblepip.Device;
using Tumblepip.Domain;
using Tumblepip.Net;
using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>A page of the app. Screens only show things and report taps.</summary>
    internal abstract class Screen : VisualElement
    {
        protected Screen()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
        }

        /// <summary>The part of the screen where the board is visible.</summary>
        public VisualElement Stage { get; protected set; }

        /// <summary>The Android back button.</summary>
        public abstract void Back();

        /// <summary>Called every frame.</summary>
        public virtual void Refresh()
        {
        }

        protected static VisualElement Page(params VisualElement[] children)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("page");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            foreach (var child in children)
                if (child != null) scroll.Add(child);
            return scroll;
        }
    }

    internal sealed class HomeScreen : Screen
    {
        public HomeScreen(App app)
        {
            Stage = Ui.Box("grow home-stage");
            var best = app.Saved.BestScore == 0
                ? null
                : Ui.Text(Tr("Best score {0}  ·  Longest chain {1}", app.Saved.BestScore, app.Saved.BestChain), "muted centre best");
            var play = app.Saved.SoloGame == null
                ? (VisualElement)Ui.Button("play", Tr("Play"), app.PlaySolo, "primary")
                : Ui.Box("row",
                    Ui.Button("continue", Tr("Continue"), app.ContinueSolo, "primary grow left"),
                    Ui.Button("play", Tr("New game"), app.PlaySolo, "grow"));
            Add(Ui.Box("column safe home",
                Ui.Box("home-title",
                    Ui.Text("Tumblepip", "title"),
                    Ui.Text(Tr("Roll the dice. Match the numbers."), "muted centre"),
                    app.Build.IsDev ? Ui.Text("DEV", "badge") : null),
                Stage,
                Ui.Box("menu",
                    best,
                    play,
                    Ui.Box("row",
                        Ui.Button("daily", Tr("Daily game"), app.ShowDaily, "grow left"),
                        Ui.Button("puzzles", Tr("Puzzles"), app.ShowPuzzles, "grow")),
                    Ui.Box("row",
                        Ui.Button("computer", Tr("Computer"), app.ShowComputer, "grow left"),
                        Ui.Button("together", Tr("Friends"), app.ShowTogether, "grow")),
                    Ui.Box("row",
                        Ui.Button("how", Tr("How to play"), app.ShowHelp, "quiet grow"),
                        Ui.Button("settings", Tr("Settings"), app.ShowSettings, "quiet grow")))));
        }

        public override void Back() => Application.Quit();
    }

    internal sealed class HelpScreen : Screen
    {
        private readonly App _app;

        public HelpScreen(App app)
        {
            _app = app;
            AddToClassList("solid");
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("How to play"), "heading"),
                    Rule(Tr("Roll"), Tr("Swipe or use the arrows. Pip rolls the die underfoot in that direction. If there is already a die, Pip walks onto it.")),
                    Rule(Tr("Match"), Tr("Put as many dice next to each other as the number on top: two 2s, three 3s, up to six 6s. They start to sink.")),
                    Rule(Tr("Chain"), Tr("Roll another die with the same number against sinking ones. It sinks too, and each link of the chain is worth more.")),
                    Rule(Tr("Ones"), Tr("A 1 can't match by itself. Roll it next to sinking dice and every other 1 on the board sinks.")),
                    Rule(Tr("On the floor"), Tr("When a die has sunk under Pip, push dice around or climb onto one that is at least half sunk.")),
                    Rule(Tr("The end"), Tr("New dice keep coming, faster and faster. When the board is full, the game is over."))),
                Ui.Button("practise", Tr("Try it out"), app.StartTutorial, "primary"),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();

        private static VisualElement Rule(string title, string text) =>
            Ui.Box("card", Ui.Text(title, "card-title"), Ui.Text(text));
    }

    internal sealed class SettingsScreen : Screen
    {
        public const string PrivacyPolicy = "https://github.com/jLemmings/Tumblepip/blob/master/PRIVACY.md";

        private readonly App _app;

        public SettingsScreen(App app)
        {
            _app = app;
            AddToClassList("solid");
            var build = app.Build;
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("Settings"), "heading"),
                    Ui.Switch("sound", Tr("Sound"), app.Saved.Sound, on => app.Saved.Sound = on),
                    Ui.Switch("vibration", Tr("Vibration"), app.Saved.Vibration, on => app.Saved.Vibration = on),
                    Ui.Switch("buttons", Tr("Arrow buttons"), app.Saved.Buttons, on => app.Saved.Buttons = on),
                    Ui.Text(Tr("Swiping always works, with or without the buttons."), "muted"),
                    Ui.Button("privacy", Tr("Privacy policy"), () => Application.OpenURL(PrivacyPolicy), "quiet"),
                    Ui.Text(Tr("Version {0}", build.Version), "muted"),
                    build.IsDev ? Ui.Text($"{build.branch} · {build.commit}", "muted") : null),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();
    }

    /// <summary>Host a game or join one.</summary>
    internal sealed class TogetherScreen : Screen
    {
        private readonly App _app;
        private readonly TextField _name;
        private readonly TextField _address;
        private readonly VisualElement _games;
        private readonly Label _message;
        private string _shown;

        public TogetherScreen(App app, string message)
        {
            _app = app;
            AddToClassList("solid");
            _name = Field("name", Tr("Your name"), app.Saved.Name, PlayerName.MaxLength);
            _name.RegisterValueChangedCallback(e => app.Saved.Name = e.newValue);
            _address = Field("address", Tr("Or enter the host's address"), "", 21);
            _games = Ui.Box("");
            _message = Ui.Text(message, "warning");
            Ui.Show(_message, message.Length > 0);
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("Play with friends"), "heading"),
                    Ui.Text(Tr("Up to four phones on the same Wi-Fi."), "muted"),
                    _message,
                    _name,
                    Ui.Button("host", Tr("Host a game"), app.Host, "primary"),
                    Ui.Text(Tr("Games nearby"), "card-title"),
                    _games,
                    _address,
                    Ui.Button("join", Tr("Join"), JoinAddress)),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowHome();

        public void Say(string message)
        {
            _message.text = message;
            Ui.Show(_message, message.Length > 0);
        }

        public override void Refresh()
        {
            var games = _app.NearbyGames;
            var shown = string.Join("|", games.Select(g => $"{g.EndPoint} {g.Advert.HostName} {g.Advert.Players}"));
            if (shown == _shown) return;
            _shown = shown;
            _games.Clear();
            if (games.Count == 0) _games.Add(Ui.Text(Tr("Searching…"), "muted"));
            foreach (var game in games)
            {
                _games.Add(Ui.Button("game", $"{game.Advert.HostName}  ·  " + Tr("{0} of {1}", game.Advert.Players, Game.MaxPlayers),
                    () => _app.Join(game.EndPoint)));
            }
        }

        private void JoinAddress()
        {
            if (Lan.TryParseAddress(_address.value, out var endPoint)) _app.Join(endPoint);
            else Say(Tr("Enter an address like 192.168.1.20. The host sees it on their screen."));
        }

        private static TextField Field(string name, string label, string value, int length)
        {
            var field = new TextField(label) { name = name, value = value, maxLength = length };
            field.AddToClassList("field");
            return field;
        }
    }

    /// <summary>Waiting for everyone before a game.</summary>
    internal sealed class LobbyScreen : Screen
    {
        private readonly App _app;
        private readonly MatchSession _session;
        private readonly VisualElement _seats = Ui.Box("");
        private readonly Label _hint = Ui.Text("", "muted centre");
        private readonly Button _addBot;
        private readonly Button _versus;
        private readonly Button _together;
        private readonly Button _start;
        private string _shown;

        public LobbyScreen(App app, MatchSession session)
        {
            _app = app;
            _session = session;
            AddToClassList("solid");
            var host = session as HostSession;
            _versus = Ui.Button("versus", Tr("Versus"), () => host?.SetMode(GameMode.Versus), "choice grow");
            _together = Ui.Button("coop", Tr("Co-op"), () => host?.SetMode(GameMode.Endless), "choice grow");
            _versus.SetEnabled(host != null);
            _together.SetEnabled(host != null);
            _start = host == null ? null : Ui.Button("start", Tr("Start"), app.StartHosted, "primary");
            _addBot = Ui.Button("add-bot", Tr("Add a computer player"), () => host?.AddBot(app.Saved.OpponentLevel), "quiet");
            Add(Ui.Box("column safe",
                Page(
                    Ui.Text(Tr("Lobby"), "heading"),
                    host == null ? null : Ui.Text(AddressText(host), "muted"),
                    _seats,
                    _addBot,
                    Ui.Box("row", _versus, _together),
                    _hint),
                _start,
                Ui.Button("leave", Tr("Leave"), Back)));
        }

        public override void Back() => _app.LeaveSession("");

        public override void Refresh()
        {
            var host = _session as HostSession;
            BotLevel? LevelOf(int id) => host != null && host.Bots.TryGetValue(id, out var level) ? level : (BotLevel?)null;
            var seats = string.Join("|", _session.Seats.Select(s => $"{s.Id} {s.Name} {LevelOf(s.Id)}"));
            var shown = $"{_session.Phase} {_session.IsReconnecting} {_session.Mode} {seats}";
            if (shown == _shown) return;
            _shown = shown;
            _seats.Clear();
            foreach (var seat in _session.Seats)
            {
                var dot = Ui.Box("dot");
                dot.style.backgroundColor = Palette.Player(seat.Id);
                var row = Ui.Box("card row", dot,
                    Ui.Text(seat.Name + (seat.Id == _session.LocalPlayerId ? Tr(" (you)") : ""), "card-title grow"));
                if (LevelOf(seat.Id) is BotLevel bot)
                {
                    var id = seat.Id;
                    row.Add(Ui.Button("bot-level", ComputerScreen.NameOf(bot),
                        () => host.ChangeBot(id, bot == BotLevel.Hard ? BotLevel.Easy : bot + 1), "small left"));
                    row.Add(Ui.Button("bot-remove", "×", () => host.ChangeBot(id, null), "small"));
                }
                _seats.Add(row);
            }
            Ui.Show(_addBot, host != null && _session.Seats.Count < Game.MaxPlayers);
            var versus = _session.Mode == GameMode.Versus;
            _versus.EnableInClassList("chosen", versus);
            _together.EnableInClassList("chosen", !versus);
            _start?.SetEnabled(((HostSession)_session).CanStart);
            var rules = versus
                ? Tr("The highest score after three minutes wins.")
                : Tr("Score together until the board is full.");
            _hint.text = _session.IsReconnecting ? Tr("The connection was lost. Reconnecting…")
                : _session.Phase == SessionPhase.Joining ? Tr("Joining…")
                : _start == null ? rules + " " + Tr("The host starts the game.")
                : _session.Seats.Count < 2 ? rules + " " + Tr("Waiting for someone to join.")
                : rules;
        }

        private static string AddressText(HostSession host)
        {
            var addresses = Lan.OwnAddresses();
            if (addresses.Count == 0) return Tr("Connect to Wi-Fi so that others can join.");
            var port = host.Port == Lan.GamePort ? "" : $":{host.Port}";
            return Tr("Others on this Wi-Fi find your game by themselves. If not, your address is {0}", addresses[0] + port);
        }
    }

    /// <summary>A screen with a board to play on.</summary>
    internal abstract class BoardScreen : Screen
    {
        protected BoardScreen(App app)
        {
            Stage = Ui.Box("grow");
            Pad = new ArrowPad(app.Press, app.Release);
            Ui.Show(Pad, app.Saved.Buttons);
            Add(new SwipeArea(app.Press, app.Release));
        }

        protected ArrowPad Pad { get; }
    }

    internal sealed class PlayScreen : BoardScreen
    {
        private readonly App _app;
        private readonly MatchSession _session;
        private readonly PlayKind _kind;
        private readonly Label _score = Ui.Text("0", "score");
        private readonly Label _status = Ui.Text("", "status");
        private readonly VisualElement _rivals = Ui.Box("rivals");
        private readonly VisualElement _popups = Ui.Box("fill");
        private readonly VisualElement _panel = Ui.Box("overlay");
        private string _panelShown = "";
        private bool _askToLeave;
        private bool _isRecord;

        public PlayScreen(App app, MatchSession session) : base(app)
        {
            _app = app;
            _session = session;
            _kind = app.Kind;
            Add(_popups);
            Add(Ui.Box("play safe",
                Ui.Box("hud",
                    Ui.Box("grow", _score, _status),
                    Ui.Button("pause", "II", OnPause, "round")),
                _rivals,
                Stage,
                Ui.Box("pad-area", Pad)));
            Add(_panel);
        }

        /// <summary>Whether this phone may pause the game for everyone.</summary>
        private bool IsHere => _session is LocalSession;

        /// <summary>Whether leaving keeps the game for later.</summary>
        private bool IsSaved => _kind == PlayKind.Solo || _kind == PlayKind.Daily;

        /// <summary>Told once by the app when a solo game ends.</summary>
        public void SetRecord() => _isRecord = true;

        public override void Back()
        {
            if (_session.Phase == SessionPhase.Over) _app.LeaveSession("");
            else OnPause();
        }

        public void ShowMatch(DiceMatched match, Vector2 position)
        {
            var chain = match.Chain > 1 ? $"  ×{match.Chain}" : "";
            var popup = Ui.Text($"+{match.Points}{chain}", "popup");
            popup.style.color = Palette.Player(match.PlayerId);
            popup.style.left = position.x;
            popup.style.top = position.y;
            _popups.Add(popup);
            popup.schedule.Execute(() => popup.AddToClassList("popup-gone")).StartingIn(30);
            popup.schedule.Execute(popup.RemoveFromHierarchy).StartingIn(1200);
        }

        public override void Refresh()
        {
            var game = _session.Game;
            if (game == null) return;
            var versus = game.Config.Mode == GameMode.Versus;
            var me = game.PlayerById(_session.LocalPlayerId);
            if (_kind == PlayKind.Puzzle)
            {
                _score.text = game.MovesLeft.ToString();
                _status.text = Tr("moves left  ·  Puzzle {0}", _app.PuzzleIndex + 1);
            }
            else
            {
                _score.text = (versus ? me?.Score ?? 0 : game.TotalScore).ToString();
                _status.text = versus ? Ui.Time(game.TicksRemaining) : Tr("Level {0}", game.Level);
            }
            RefreshRivals(game, versus);
            RefreshPanel(game, versus);
        }

        private void RefreshRivals(Game game, bool versus)
        {
            Ui.Show(_rivals, versus);
            if (!versus) return;
            var others = game.Players.Where(p => p.Id != _session.LocalPlayerId).ToList();
            while (_rivals.childCount < others.Count) _rivals.Add(Ui.Text("", "rival"));
            while (_rivals.childCount > others.Count) _rivals.RemoveAt(_rivals.childCount - 1);
            for (var i = 0; i < others.Count; i++)
            {
                var label = (Label)_rivals[i];
                label.text = $"{NameOf(others[i].Id)} {others[i].Score}";
                label.style.color = Palette.Player(others[i].Id);
            }
        }

        private string NameOf(int id)
        {
            foreach (var seat in _session.Seats)
                if (seat.Id == id) return seat.IsAway ? seat.Name + Tr(" (away)") : seat.Name;
            return Tr(PlayerName.Default);
        }

        private void OnPause()
        {
            if (_session.Phase != SessionPhase.Playing) return;
            _app.Release();
            if (IsHere) ((LocalSession)_session).SetPaused(true);
            else _askToLeave = true;
        }

        private void RefreshPanel(Game game, bool versus)
        {
            var wanted = _session.IsReconnecting ? "lost"
                : _session.Phase == SessionPhase.Over ? "over"
                : _session.IsPaused ? "paused"
                : _askToLeave ? "leave" : "";
            // Whether another game can start changes when someone leaves.
            var key = wanted == "over" ? $"over {_session.Seats.Count}" : wanted;
            if (key == _panelShown) return;
            _panelShown = key;
            _panel.Clear();
            Ui.Show(_panel, wanted.Length > 0);
            _panel.pickingMode = wanted.Length > 0 ? PickingMode.Position : PickingMode.Ignore;
            if (wanted.Length > 0)
            {
                _panel.Add(wanted == "over" ? OverPanel(game, versus)
                    : wanted == "lost" ? LostPanel()
                    : PausePanel(wanted == "paused"));
            }
        }

        private VisualElement LostPanel() => Ui.Box("dialog",
            Ui.Text(Tr("Connection lost"), "heading"),
            Ui.Text(Tr("Reconnecting… Your place is kept for 30 seconds."), "muted centre"),
            Ui.Button("quit", Tr("Leave game"), () => _app.LeaveSession("")));

        private VisualElement PausePanel(bool paused)
        {
            if (paused && !IsHere)
            {
                return Ui.Box("dialog", Ui.Text(Tr("Paused by the host"), "heading"),
                    Ui.Button("quit", Tr("Leave game"), () => _app.LeaveSession("")));
            }
            return Ui.Box("dialog",
                Ui.Text(paused ? Tr("Paused") : Tr("Leave the game?"), "heading"),
                Ui.Button("resume", paused ? Tr("Resume") : Tr("Keep playing"), () =>
                {
                    _askToLeave = false;
                    (_session as LocalSession)?.SetPaused(false);
                }, "primary"),
                _kind == PlayKind.Puzzle ? Ui.Button("retry", Tr("Start again"), _app.RetryPuzzle) : null,
                IsSaved ? Ui.Text(Tr("If you leave, your game is saved."), "muted centre") : null,
                Ui.Button("quit", Tr("Leave game"), () => _app.LeaveSession("")));
        }

        private VisualElement OverPanel(Game game, bool versus)
        {
            var dialog = Ui.Box("dialog", Ui.Text(Headline(game, versus), "heading"));
            if (_kind == PlayKind.Puzzle)
            {
                if (game.IsSolved && _app.PuzzleIndex + 1 < Puzzle.All.Count)
                    dialog.Add(Ui.Button("next", Tr("Next puzzle"), () => _app.PlayPuzzle(_app.PuzzleIndex + 1), "primary"));
                if (!game.IsSolved) dialog.Add(Ui.Button("retry", Tr("Try again"), _app.RetryPuzzle, "primary"));
                dialog.Add(Ui.Button("quit", Tr("All puzzles"), () => _app.LeaveSession("")));
                return dialog;
            }
            if (_kind == PlayKind.Daily)
            {
                var me = game.Players[0];
                dialog.Add(Ui.Text(me.Score.ToString(), "big-score"));
                dialog.Add(Ui.Text(Tr("Longest chain {0}", me.BestChain), "muted centre"));
                dialog.Add(Ui.Button("share", Tr("Share"), _app.ShareDaily, "primary"));
                dialog.Add(Ui.Button("quit", Tr("Done"), () => _app.LeaveSession("")));
                return dialog;
            }
            if (versus)
            {
                foreach (var p in game.Players.OrderByDescending(p => p.Score))
                {
                    var line = Ui.Text($"{NameOf(p.Id)}   {p.Score}", "card-title centre");
                    line.style.color = Palette.Player(p.Id);
                    dialog.Add(line);
                }
            }
            else
            {
                dialog.Add(Ui.Text(game.TotalScore.ToString(), "big-score"));
                var chain = game.Players.Count == 0 ? 0 : game.Players.Max(p => p.BestChain);
                dialog.Add(Ui.Text(Tr("Level {0}  ·  Longest chain {1}", game.Level, chain), "muted centre"));
            }
            switch (_session)
            {
                case HostSession host:
                    if (host.CanStart) dialog.Add(Ui.Button("again", Tr("Play again"), _app.StartHosted, "primary"));
                    dialog.Add(Ui.Button("lobby", Tr("Back to lobby"), host.BackToLobby));
                    break;
                case LocalSession _:
                    dialog.Add(Ui.Button("again", Tr("Play again"),
                        _kind == PlayKind.Computer ? _app.PlayComputer : (Action)_app.PlaySolo, "primary"));
                    break;
                default:
                    dialog.Add(Ui.Text(Tr("The host can start another game."), "muted centre"));
                    break;
            }
            dialog.Add(Ui.Button("quit", Tr("Leave"), () => _app.LeaveSession("")));
            return dialog;
        }

        private string Headline(Game game, bool versus)
        {
            if (_kind == PlayKind.Puzzle) return game.IsSolved ? Tr("Solved!") : Tr("No moves left");
            if (_kind == PlayKind.Daily) return game.IsBoardFull ? Tr("The board is full") : Tr("Time's up!");
            if (!versus) return _isRecord ? Tr("New best score!") : Tr("The board is full");
            var best = game.Players.Count == 0 ? 0 : game.Players.Max(p => p.Score);
            var winners = game.Players.Where(p => p.Score == best).ToList();
            if (winners.Count != 1) return Tr("It's a draw");
            return winners[0].Id == _session.LocalPlayerId ? Tr("You win!") : Tr("{0} wins", NameOf(winners[0].Id));
        }
    }
}
