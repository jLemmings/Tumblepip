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

    internal sealed class HelpScreen : Screen
    {
        private readonly App _app;

        public HelpScreen(App app)
        {
            _app = app;
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("How to play"), "heading"),
                    Rule(Tr("Roll"), ControlStyles.HowTo(app.Saved.Controls) + " " + Tr("Pip rolls the die underfoot in that direction. If there is already a die, Pip walks onto it.")),
                    Rule(Tr("Match"), Tr("Put as many dice next to each other as the number on top: two 2s, three 3s, up to six 6s. They start to sink.")),
                    Rule(Tr("Chain"), Tr("Roll another die with the same number against sinking ones. It sinks too, and each link of the chain is worth more.")),
                    Rule(Tr("Ones"), Tr("A 1 can't match by itself. Roll it next to sinking dice and every other 1 on the board sinks.")),
                    Rule(Tr("On the floor"), Tr("When a die has sunk under Pip, push dice around or climb onto one that is at least half sunk.")),
                    Rule(Tr("The end"), Tr("New dice keep coming, faster and faster. A bright outline shows where the next one rises. Roll a die onto it in time to stop it. When the board is full, the game is over."))),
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

        private static VisualElement Controls(SavedData saved)
        {
            var list = Ui.Box("");
            foreach (var style in ControlStyles.All)
            {
                var card = Ui.Button($"controls-{(int)style}", "", () =>
                {
                    saved.Controls = style;
                    for (var i = 0; i < list.childCount; i++) list[i].EnableInClassList("chosen", i == (int)style);
                }, "mode control");
                card.EnableInClassList("chosen", style == saved.Controls);
                card.Add(new ControlPicture(style));
                card.Add(Ui.Box("mode-text", Ui.Text(ControlStyles.NameOf(style), "mode-title control-title"),
                    Ui.Text(ControlStyles.AboutOf(style), "mode-rules")));
                list.Add(card);
            }
            return list;
        }

        public SettingsScreen(App app)
        {
            _app = app;
            var build = app.Build;
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Settings"), "heading"),
                    Ui.Switch("sound", Tr("Sound"), app.Saved.Sound, on => app.Saved.Sound = on),
                    Ui.Switch("vibration", Tr("Vibration"), app.Saved.Vibration, on => app.Saved.Vibration = on),
                    Ui.Text(Tr("Controls"), "card-title"),
                    Controls(app.Saved),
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
            _name = Field("name", Tr("Your name"), app.Saved.Name, PlayerName.MaxLength);
            _name.RegisterValueChangedCallback(e => app.Saved.Name = e.newValue);
            _address = Field("address", Tr("Or enter the host's address"), "", 21);
            _games = Ui.Box("");
            _message = Ui.Text(message, "warning");
            Ui.Show(_message, message.Length > 0);
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Play with friends"), "heading"),
                    Ui.Text(Tr("Up to four phones on the same Wi-Fi."), "muted"),
                    _message,
                    _name,
                    Ui.Button("host", Tr("Host a game"), app.Host, "primary"),
                    Ui.Button("challenge", Tr("Enter a challenge code"), app.ShowChallenge),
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
        private readonly List<(GameMode Mode, Button Button)> _modes = new List<(GameMode, Button)>();
        private readonly Button _start;
        private string _shown;

        public LobbyScreen(App app, MatchSession session)
        {
            _app = app;
            _session = session;
            var host = session as HostSession;
            void AddMode(string name, GameMode mode)
            {
                var button = Ui.Button(name, mode == GameMode.Endless ? Tr("Co-op") : ModesScreen.NameOf(mode),
                    () => host?.SetMode(mode), "choice grow");
                button.SetEnabled(host != null);
                _modes.Add((mode, button));
            }
            AddMode("versus", GameMode.Versus);
            AddMode("territory", GameMode.Territory);
            AddMode("coop", GameMode.Endless);
            AddMode("orders", GameMode.Orders);
            _start = host == null ? null : Ui.Button("start", Tr("Start"), app.StartHosted, "primary");
            _addBot = Ui.Button("add-bot", Tr("Add a computer player"), () => host?.AddBot(app.Saved.OpponentLevel), "quiet");
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Lobby"), "heading"),
                    host == null ? null : Ui.Text(AddressText(host), "muted"),
                    _seats,
                    _addBot,
                    Ui.Box("row", _modes[0].Button, _modes[1].Button),
                    Ui.Box("row", _modes[2].Button, _modes[3].Button),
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
                dot.style.backgroundColor = Palette.Banner(seat.Id);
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
            foreach (var (mode, button) in _modes) button.EnableInClassList("chosen", mode == _session.Mode);
            _start?.SetEnabled(((HostSession)_session).CanStart);
            var rules = _session.Mode == GameMode.Endless
                ? Tr("Score together until the board is full.")
                : ModesScreen.RulesOf(_session.Mode);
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
        private readonly App _controlled;
        private readonly VisualElement _touch = Ui.Box("fill");
        private readonly VisualElement _popups = Ui.Box("fill");
        private readonly Action _celebrated;
        private IFollowsGame _follower;

        protected BoardScreen(App app)
        {
            Stage = Ui.Box("grow");
            _controlled = app;
            Add(_touch);
            Add(_popups);
            _celebrated = app.PlaySuccess;
            UseControls();
        }

        /// <summary>Below or beside the board, for controls that need room.</summary>
        protected VisualElement PadArea { get; } = Ui.Box("pad-area");

        /// <summary>Those from the settings, also after they changed during a game.</summary>
        protected void UseControls()
        {
            var app = _controlled;
            app.Release();
            _touch.Clear();
            PadArea.Clear();
            _follower = null;
            switch (app.Saved.Controls)
            {
                case ControlStyle.Stick:
                    var stick = new FloatingStick(app.Press, app.Release);
                    _touch.Add(stick);
                    PadArea.Add(stick.Resting);
                    break;
                case ControlStyle.Tap:
                    var taps = new BoardTaps(app);
                    _touch.Add(taps);
                    _follower = taps;
                    break;
                case var style:
                    _touch.Add(new SwipeArea(app.Press, app.Release));
                    if (style == ControlStyle.Swipe) break;
                    var pad = new ArrowPad(app.Press, app.Release, style == ControlStyle.PreviewPad ? app.Saved.Look : (Look?)null);
                    PadArea.Add(pad);
                    _follower = pad;
                    break;
            }
        }

        /// <summary>Call every frame.</summary>
        protected void RefreshControls(MatchSession session) =>
            _follower?.Follow(session.Game, session.Game.PlayerById(session.LocalPlayerId));

        /// <param name="isRight">Adds a tick or a cross.</param>
        protected void Popup(string text, Color color, Vector2 position, bool? isRight = null)
        {
            var popup = Ui.Box("popup row", Ui.Text(text, "popup-text"));
            if (isRight is bool right) popup.Insert(0, new Mark(right, 26));
            Paper.Make(popup, color);
            popup.style.left = position.x;
            popup.style.top = position.y;
            _popups.Add(popup);
            popup.schedule.Execute(() => popup.AddToClassList("popup-gone")).StartingIn(30);
            popup.schedule.Execute(popup.RemoveFromHierarchy).StartingIn(1200);
        }

        protected void Celebrate(string text)
        {
            // Low, because the dice that were right are often in the middle.
            Add(new Celebration(text, StagePoint(0.8f)));
            _celebrated();
        }

        /// <summary>In the middle of the board, this far down.</summary>
        protected Vector2 StagePoint(float down)
        {
            var stage = Stage.worldBound;
            return this.WorldToLocal(new Vector2(stage.center.x, Mathf.Lerp(stage.yMin, stage.yMax, down)));
        }
    }

    internal sealed class PlayScreen : BoardScreen
    {
        private readonly App _app;
        private readonly MatchSession _session;
        private readonly PlayKind _kind;
        private readonly Label _score = Ui.Text("0", "score");
        private readonly Label _status = Ui.Text("", "status");
        private readonly OrderCard _order = new OrderCard();
        private readonly VisualElement _rivals = Ui.Box("rivals");
        private readonly List<Paper> _rivalPapers = new List<Paper>();
        private readonly VisualElement _panel = Ui.Box("overlay");
        private float? _solvedAt;
        private bool? _isAhead;
        private string _panelShown = "";
        private bool _askToLeave;
        private bool _isRecord;
        private (int Done, int Missed, int Bonus)? _orders;

        public PlayScreen(App app, MatchSession session) : base(app)
        {
            _app = app;
            _session = session;
            _kind = app.Kind;
            Add(Ui.Box("play safe",
                Ui.Box("hud",
                    Ui.Box("grow", _score, _status),
                    Ui.Button("pause", "II", OnPause, "round")),
                _rivals,
                _order,
                Stage,
                PadArea));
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
            // Points don't matter in a puzzle, and only the solution is worth a sign.
            if (_kind == PlayKind.Puzzle) return;
            var chain = match.Chain > 1 ? $"  ×{match.Chain}" : "";
            var time = match.Seconds > 0 ? $"  +{match.Seconds} s" : "";
            Popup($"+{match.Points}{chain}{time}", Palette.Banner(match.PlayerId), position);
        }

        public override void Refresh()
        {
            var game = _session.Game;
            if (game == null) return;
            RefreshControls(_session);
            var versus = game.Config.IsVersus;
            var me = game.PlayerById(_session.LocalPlayerId);
            if (_kind == PlayKind.Puzzle)
            {
                _score.text = game.MovesLeft.ToString();
                _status.text = Tr("moves left  ·  Puzzle {0}", _app.PuzzleIndex + 1);
            }
            else if (_kind == PlayKind.Blueprint)
            {
                _score.text = (me?.Moves ?? 0).ToString();
                _status.text = Tr("moves  ·  shortest way {0}  ·  Level {1}", _app.Blueprint.Solution.Length, _app.Blueprint.Level);
            }
            else if (game.Config.Mode == GameMode.Countdown)
            {
                _score.text = Ui.Time(game.TicksRemaining);
                _score.EnableInClassList("hurry", game.TicksRemaining < 10 * GameConfig.TicksPerSecond);
                _status.text = Tr("{0} points  ·  Level {1}", game.TotalScore, game.Level);
            }
            else
            {
                _score.text = (!versus ? game.TotalScore : me == null ? 0 : game.ScoreOf(me)).ToString();
                _status.text = versus ? Ui.Time(game.TicksRemaining) : Tr("Level {0}", game.Level);
            }
            RefreshTarget(game);
            if (game.IsSolved && _solvedAt == null)
            {
                _solvedAt = Time.unscaledTime;
                Celebrate(Tr("Solved!"));
            }
            RefreshOrder(game);
            RefreshRivals(game, versus);
            RefreshPanel(game, versus);
        }

        /// <summary>The score of a friend to beat, or 0.</summary>
        private int Target => _kind == PlayKind.Solo ? _app.Challenge?.Score ?? 0 : 0;

        private void RefreshTarget(Game game)
        {
            if (Target == 0) return;
            _status.text += "  ·  " + Tr("Beat {0}", Target);
            var isAhead = game.TotalScore > Target;
            if (isAhead && _isAhead == false) Celebrate(Tr("You're ahead!"));
            _isAhead = isAhead;
        }

        private void RefreshOrder(Game game)
        {
            Ui.Show(_order, game.Order != null);
            if (!(game.Order is Order order)) return;
            _order.Show(order);
            var middle = StagePoint(0.3f);
            if (_orders is var (done, missed, bonus))
            {
                if (game.OrdersDone > done) Popup(Tr("Order done!") + $"  +{bonus}", Palette.Good, middle, true);
                if (game.OrdersMissed > missed) Popup(Tr("Too late! {0} extra dice", Game.Penalty), Palette.Bad, middle, false);
                if (game.OrdersDone > done || game.OrdersMissed > missed) _app.PlayOrder(game.OrdersDone > done);
            }
            _orders = (game.OrdersDone, game.OrdersMissed, order.Bonus);
        }

        private void RefreshRivals(Game game, bool versus)
        {
            Ui.Show(_rivals, versus);
            if (!versus) return;
            var others = game.Players.Where(p => p.Id != _session.LocalPlayerId).ToList();
            while (_rivals.childCount < others.Count)
            {
                var rival = Ui.Text("", "rival");
                _rivals.Add(rival);
                _rivalPapers.Add(Paper.Make(rival, Color.white));
            }
            while (_rivals.childCount > others.Count)
            {
                _rivals.RemoveAt(_rivals.childCount - 1);
                _rivalPapers.RemoveAt(_rivalPapers.Count - 1);
            }
            for (var i = 0; i < others.Count; i++)
            {
                var label = (Label)_rivals[i];
                label.text = $"{NameOf(others[i].Id)} · {game.ScoreOf(others[i])}";
                _rivalPapers[i].Colour = Palette.Banner(others[i].Id);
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
                // Not over the sign that says so.
                : Time.unscaledTime - _solvedAt < Celebration.Seconds ? ""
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
                _kind == PlayKind.Blueprint ? Ui.Button("retry", Tr("Start again"), () => _app.PlayBlueprint(_app.Blueprint.Level)) : null,
                _kind == PlayKind.Blueprint ? Ui.Button("skip", Tr("Skip"), _app.SkipBlueprint) : null,
                ControlsButton(),
                IsSaved ? Ui.Text(Tr("If you leave, your game is saved."), "muted centre") : null,
                Ui.Button("quit", Tr("Leave game"), () => _app.LeaveSession("")));
        }

        /// <summary>Every tap is the next style.</summary>
        private Button ControlsButton()
        {
            string Text() => Tr("Controls: {0}", ControlStyles.NameOf(_app.Saved.Controls));
            Button button = null;
            button = Ui.Button("controls", Text(), () =>
            {
                _app.Saved.Controls = (ControlStyle)(((int)_app.Saved.Controls + 1) % ControlStyles.All.Length);
                UseControls();
                button.text = Text();
            }, "control-switch");
            return button;
        }

        private VisualElement OverPanel(Game game, bool versus)
        {
            var dialog = Ui.Box("dialog", Ui.Text(Headline(game, versus), "heading"));
            if (_kind == PlayKind.Puzzle || _kind == PlayKind.Blueprint)
                dialog.Insert(0, Ui.Box("row centred", new Mark(game.IsSolved, 48)));
            if (_kind == PlayKind.Puzzle)
            {
                AddHarvest(dialog);
                if (game.IsSolved && _app.PuzzleIndex + 1 < Puzzle.All.Count)
                    dialog.Add(Ui.Button("next", Tr("Next puzzle"), () => _app.PlayPuzzle(_app.PuzzleIndex + 1), "primary"));
                if (!game.IsSolved) dialog.Add(Ui.Button("retry", Tr("Try again"), _app.RetryPuzzle, "primary"));
                dialog.Add(Ui.Button("quit", Tr("All puzzles"), () => _app.LeaveSession("")));
                return dialog;
            }
            if (_kind == PlayKind.Blueprint)
            {
                int moves = game.Players[0].Moves, shortest = _app.Blueprint.Solution.Length, level = _app.Blueprint.Level;
                dialog.Add(Ui.Text(moves <= shortest
                    ? Tr("That was the shortest way!")
                    : Tr("{0} moves. It can be done in {1}.", moves, shortest), "muted centre"));
                AddHarvest(dialog);
                dialog.Add(Ui.Button("next", Tr("Next level"), () => _app.PlayBlueprint(level + 1), "primary"));
                if (moves > shortest) dialog.Add(Ui.Button("retry", Tr("Try again"), () => _app.PlayBlueprint(level)));
                dialog.Add(Ui.Button("quit", Tr("Done"), () => _app.LeaveSession("")));
                return dialog;
            }
            if (_kind == PlayKind.Daily)
            {
                var me = game.Players[0];
                dialog.Add(Ui.Text(me.Score.ToString(), "big-score"));
                dialog.Add(Ui.Text(Tr("Longest chain {0}", me.BestChain), "muted centre"));
                AddHarvest(dialog);
                dialog.Add(Ui.Button("share", Tr("Share"), _app.ShareDaily, "primary"));
                dialog.Add(Ui.Button("quit", Tr("Done"), () => _app.LeaveSession("")));
                return dialog;
            }
            if (versus)
            {
                foreach (var p in game.Players.OrderByDescending(game.ScoreOf))
                {
                    var line = Ui.Text($"{NameOf(p.Id)}  ·  {game.ScoreOf(p)}", "result centre");
                    Paper.Make(line, Palette.Banner(p.Id));
                    dialog.Add(line);
                }
            }
            else
            {
                dialog.Add(Ui.Text(game.TotalScore.ToString(), "big-score"));
                var chain = game.Players.Count == 0 ? 0 : game.Players.Max(p => p.BestChain);
                dialog.Add(Ui.Text(Tr("Level {0}  ·  Longest chain {1}", game.Level, chain), "muted centre"));
                if (game.Order != null) dialog.Add(Ui.Text(Tr("Orders done: {0}", game.OrdersDone), "muted centre"));
                if (Target > game.TotalScore) dialog.Add(Ui.Text(Tr("{0} points short of your friend", Target - game.TotalScore), "muted centre"));
                else if (Target > 0) dialog.Add(Ui.Text(Tr("Your friend had {0} points.", Target), "muted centre"));
            }
            AddHarvest(dialog);
            switch (_session)
            {
                case HostSession host:
                    if (host.CanStart) dialog.Add(Ui.Button("again", Tr("Play again"), _app.StartHosted, "primary"));
                    dialog.Add(Ui.Button("lobby", Tr("Back to lobby"), host.BackToLobby));
                    break;
                case LocalSession _:
                    dialog.Add(Ui.Button("again", Tr("Play again"), _kind == PlayKind.Computer ? _app.PlayComputer : (Action)PlayAgain, "primary"));
                    if (_kind == PlayKind.Solo && _app.Challenge != null && game.TotalScore > 0)
                        dialog.Add(Ui.Button("share", Tr("Challenge a friend"), _app.ShareChallenge));
                    break;
                default:
                    dialog.Add(Ui.Text(Tr("The host can start another game."), "muted centre"));
                    break;
            }
            dialog.Add(Ui.Button("quit", Tr("Leave"), () => _app.LeaveSession("")));
            return dialog;
        }

        /// <summary>The same dice for a challenge, otherwise others.</summary>
        private void PlayAgain()
        {
            if (Target > 0) _app.PlayChallenge(_app.Challenge.Value);
            else _app.PlaySolo(_session.Mode);
        }

        /// <summary>What the game brought for the garden.</summary>
        private void AddHarvest(VisualElement dialog)
        {
            var (seeds, coins, before) = _app.Harvest;
            if (coins > 0) dialog.Add(Ui.Box("row centred", new Coin(18), Ui.Text(coins == 1 ? Tr("1 coin") : Tr("{0} coins", coins), "harvest-coins")));
            if (seeds == 0) return;
            var now = _app.Saved.Progress;
            var line = seeds == 1 ? Tr("1 seed for your garden") : Tr("{0} seeds for your garden", seeds);
            dialog.Add(Ui.Text(line, "harvest centre"));
            int from = Garden.GrownWith(before.Seeds), to = Garden.GrownWith(now.Seeds);
            if (to > from)
                dialog.Add(Ui.Text(Tr("New: {0}", string.Join(", ", Garden.Plants.Take(to).Skip(from).Select(p => GardenScreen.NameOf(p.Plant)))), "harvest centre"));
            if (Garden.CountUnlocked(now) - to > Garden.CountUnlocked(before) - from)
                dialog.Add(Ui.Text(Tr("Something new for Pip to wear!"), "harvest centre"));
        }

        private string Headline(Game game, bool versus)
        {
            if (Target > 0 && game.TotalScore > Target) return Tr("Challenge won!");
            if (_kind == PlayKind.Blueprint) return Tr("Solved!");
            if (_kind == PlayKind.Puzzle) return game.IsSolved ? Tr("Solved!") : Tr("No moves left");
            if (_kind == PlayKind.Daily) return game.IsBoardFull ? Tr("The board is full") : Tr("Time's up!");
            if (!versus) return _isRecord ? Tr("New best score!")
                : game.IsBoardFull ? Tr("The board is full") : Tr("Time's up!");
            var best = game.Players.Count == 0 ? 0 : game.Players.Max(game.ScoreOf);
            var winners = game.Players.Where(p => game.ScoreOf(p) == best).ToList();
            if (winners.Count != 1) return Tr("It's a draw");
            return winners[0].Id == _session.LocalPlayerId ? Tr("You win!") : Tr("{0} wins", NameOf(winners[0].Id));
        }
    }

    /// <summary>Which dice are wanted, and how much time is left.</summary>
    internal sealed class OrderCard : VisualElement
    {
        private readonly DieFace _face = new DieFace(2, 36);
        private readonly Label _count = Ui.Text("", "card-title");
        private readonly VisualElement _bar = Ui.Box("order-bar");

        public OrderCard()
        {
            name = "order";
            pickingMode = PickingMode.Ignore;
            AddToClassList("order");
            Paper.Make(this);
            Add(_face);
            Add(Ui.Box("grow order-text", _count, Ui.Box("order-track", _bar)));
        }

        public void Show(Order order)
        {
            _face.Number = order.Number;
            _count.text = Tr("Sink {0} of {1}", order.Sunk, order.Count);
            var left = order.Ticks == 0 ? 0 : (float)order.TicksLeft / order.Ticks;
            _bar.style.width = Length.Percent(Mathf.Clamp01(left) * 100);
            _bar.style.backgroundColor = left < 0.25f ? Palette.Face(1) : Palette.Face(4);
        }
    }
}
