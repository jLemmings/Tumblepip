using System;
using System.Collections;
using System.Linq;
using System.Net;
using NUnit.Framework;
using Tumblepip.Device;
using Tumblepip.Domain;
using Tumblepip.Net;
using Tumblepip.Session;
using Tumblepip.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Tumblepip.Tests
{
    /// <summary>Uses the real app the way a player does.</summary>
    public class AppTests
    {
        private SavedData _saved;
        private App _app;

        private VisualElement Root =>
            UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _saved = new SavedData("test_");
            _saved.Clear();
            _saved.KnowsRules = true;
            App.SavedOverride = _saved;
            App.LanguageOverride = "en";
            yield return Launch();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _saved.Clear();
            App.SavedOverride = null;
            App.LanguageOverride = null;
            Time.timeScale = 1;
            yield return null;
        }

        private IEnumerator Launch()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            _app = UnityEngine.Object.FindAnyObjectByType<App>();
            yield return null;
        }

        private bool Has(string name) => Root.Q(name) != null;

        private void Click(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.That(button, Is.Not.Null, $"no button {name}");
            Assert.That(button.enabledInHierarchy, Is.True, $"{name} is disabled");
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = button;
            button.SendEvent(e);
        }

        private static IEnumerator Until(Func<bool> condition, string what, float seconds = 10)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out: {what}");
                yield return null;
            }
        }

        private void Play(string mode = "endless")
        {
            Click("play");
            Click(mode);
        }

        [UnityTest]
        public IEnumerator PlayingPausingAndLeaving()
        {
            Play();
            yield return Until(() => Has("pause"), "the game");
            yield return Until(() => _app.Session.Game.Tick > 5, "time passing");
            Click("pause");
            yield return Until(() => Has("resume"), "the pause menu");
            Assert.That(_app.Session.IsPaused, Is.True);
            Click("resume");
            yield return Until(() => !_app.Session.IsPaused, "resuming");
            Click("pause");
            yield return Until(() => Has("quit"), "the pause menu");
            Click("quit");
            yield return Until(() => Has("play"), "the start screen");
            Assert.That(_app.Session, Is.Null);
        }

        [UnityTest]
        public IEnumerator PipMovesWhenPressed()
        {
            Play();
            yield return Until(() => Has("pause"), "the game");
            var pip = _app.Session.Game.Players[0];
            var y = pip.Y;
            _app.Press(Direction.North);
            _app.Release();
            yield return Until(() => pip.Y == y - 1, "moving");
        }

        [UnityTest]
        public IEnumerator AQuickTapOnTheBackButtonPauses()
        {
            Play();
            yield return Until(() => Has("pause"), "the game");
            // Test runs have no focused window, and would otherwise ignore keys.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            // Both before the next frame, as phones send them.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Until(() => Has("resume"), "the pause menu", 3);
            InputSystem.RemoveDevice(keyboard);
        }

        [UnityTest]
        public IEnumerator PipFitsOnADie()
        {
            Play();
            yield return Until(() => Has("pause"), "the game");
            yield return null;
            var parts = GameObject.Find("Pip 0").GetComponentsInChildren<Renderer>();
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            Assert.That(bounds.size.x, Is.InRange(0.4f, 0.9f));
            Assert.That(bounds.size.y, Is.InRange(0.7f, 1.3f));
        }

        [UnityTest]
        public IEnumerator EveryPageOpensAndCloses()
        {
            foreach (var page in new[] { "play", "how", "settings", "together", "daily", "puzzles", "computer", "garden", "shop" })
            {
                Click(page);
                yield return Until(() => Has("back"), page);
                yield return null;
                Click("back");
                yield return Until(() => Has("play"), "the start screen");
            }
        }

        [UnityTest]
        public IEnumerator GermanIsCompleteAndFits()
        {
            App.LanguageOverride = "de-CH";
            _saved.RecordSolo(12345, 12);
            yield return Launch();
            yield return CheckGerman("start");
            foreach (var page in new[] { "play", "how", "settings", "daily", "puzzles", "computer", "garden", "shop", "together" })
            {
                Click(page);
                yield return CheckGerman(page);
                if (page == "together") break;
                Click("back");
            }
            Click("challenge");
            yield return CheckGerman("challenge");
            Click("back");
            Click("host");
            yield return Until(() => Has("add-bot"), "the lobby");
            Click("add-bot");
            yield return Until(() => Has("bot-level"), "the bot");
            yield return CheckGerman("lobby");
            Click("leave");
            Click("back");
            Click("how");
            Click("practise");
            yield return CheckGerman("introduction");
            _app.LeaveSession("");
            Click("puzzles");
            Click("puzzle-1");
            yield return Until(() => Has("pause"), "the puzzle");
            Click("pause");
            yield return Until(() => Has("retry"), "the pause menu");
            yield return CheckGerman("puzzle");
            _app.LeaveSession("");
            Click("back");
            foreach (var mode in new[] { "countdown", "orders", "blueprint" })
            {
                Play(mode);
                yield return Until(() => Has("pause"), mode);
                yield return CheckGerman(mode);
                Click("pause");
                yield return Until(() => Has("resume"), "the pause menu");
                yield return CheckGerman(mode);
                _app.LeaveSession("");
                if (mode == "blueprint") Click("back");
            }
            Play();
            yield return Until(() => Has("pause"), "the game");
            Click("pause");
            yield return Until(() => Has("resume"), "the pause menu");
            yield return CheckGerman("pause");
            Click("resume");
            var session = _app.Session;
            for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
            yield return Until(() => Has("again"), "the result");
            yield return CheckGerman("result");
        }

        private static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        private IEnumerator CheckGerman(string page)
        {
            yield return null;
            yield return null;
            foreach (var text in Root.Query<TextElement>().ToList())
            {
                // Does.Not.Contain would also find "ss", which German treats as equal.
                Assert.That(text.text.IndexOf('ß'), Is.EqualTo(-1), text.text);
                if (Words.German.TryGetValue(text.text, out var german))
                    Assert.That(german, Is.EqualTo(text.text), $"English on {page}");
                if (!(text is Button) || !IsShown(text)) continue;
                var width = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0,
                    VisualElement.MeasureMode.Undefined).x;
                Assert.That(width, Is.LessThanOrEqualTo(text.contentRect.width + 0.5f), $"{text.text} on {page}");
            }
        }

        [UnityTest]
        public IEnumerator SwitchesCanBeSeen()
        {
            Click("settings");
            yield return Until(() => Has("sound"), "the settings");
            yield return null;
            yield return null;
            foreach (var name in new[] { "sound", "vibration" })
            {
                var row = Root.Q<Toggle>(name);
                var box = row.Q(className: "unity-toggle__checkmark");
                Assert.That(box.worldBound.width, Is.GreaterThan(20), name);
                Assert.That(box.worldBound.height, Is.GreaterThan(20), name);
                Assert.That(box.worldBound.xMax, Is.LessThanOrEqualTo(row.worldBound.xMax + 0.5f), name);
            }
        }

        [UnityTest]
        public IEnumerator SettingsAreSaved()
        {
            Click("settings");
            yield return Until(() => Has("sound"), "the settings");
            Root.Q<Toggle>("sound").value = false;
            Click("controls-4");
            yield return Launch();
            Assert.That(_app.Saved.Sound, Is.False);
            Play();
            yield return Until(() => Has("swipe"), "the game");
            Assert.That(Has("arrows"), Is.False);
        }

        private static void Touch<T>(VisualElement target, EventType type, Vector2 position) where T : PointerEventBase<T>, new()
        {
            using var e = PointerEventBase<T>.GetPooled(new Event { type = type, mousePosition = position, button = 0 });
            e.target = target;
            target.SendEvent(e);
        }

        [UnityTest]
        public IEnumerator EveryKindOfControlsMovesPip()
        {
            foreach (ControlStyle style in Enum.GetValues(typeof(ControlStyle)))
            {
                _saved.Controls = style;
                _app.PlayPuzzle(0);
                yield return Until(() => Has("pause"), "the game");
                yield return null;
                yield return null;
                yield return null;
                var game = _app.Session.Game;
                var pip = game.Players[0];
                // The first move of its solution.
                var y = pip.Y;
                var (kind, number) = game.Preview(pip, Direction.South);
                Assert.That(kind, Is.EqualTo(MoveKind.Roll).Or.EqualTo(MoveKind.Walk));
                var isPad = style == ControlStyle.Arrows || style == ControlStyle.PreviewPad;
                var target = Root.Q(isPad ? "arrows" : style == ControlStyle.Stick ? "stick" : style == ControlStyle.Tap ? "taps" : "swipe");
                var from = isPad ? Root.Q(className: "arrow-south").worldBound.center
                    : style == ControlStyle.Tap ? Root.Q("mark-south").worldBound.center : target.worldBound.center;
                Touch<PointerDownEvent>(target, EventType.MouseDown, from);
                if (style == ControlStyle.Stick || style == ControlStyle.Swipe)
                {
                    Assert.That(pip.Moves, Is.Zero);
                    Touch<PointerMoveEvent>(target, EventType.MouseDrag, from + new Vector2(3, 40));
                }
                Touch<PointerUpEvent>(target, EventType.MouseUp, from);
                yield return Until(() => pip.Moves > 0, $"{style} moving");
                Assert.That(pip.Y, Is.EqualTo(y + 1), style.ToString());
                if (kind == MoveKind.Roll) Assert.That(game.DieAt(pip.X, pip.Y).Top, Is.EqualTo(number));
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.That(pip.Moves, Is.EqualTo(1), $"{style}: a short touch is one move");
                _app.LeaveSession("");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AHeldFingerLeadsPipToItsCell()
        {
            _saved.Controls = ControlStyle.Tap;
            // Always the same dice.
            _app.PlayChallenge(new Challenge(GameMode.Endless, 7, 100));
            yield return Until(() => Has("pause"), "the game");
            yield return null;
            yield return null;
            var game = _app.Session.Game;
            var pip = game.Players[0];
            (int X, int Y) CellAhead(Direction d) => (pip.X + (2 * d.Dx()), pip.Y + (2 * d.Dy()));
            Vector2 PointOf((int X, int Y) cell) => _app.PanelPointOf(Tumblepip.View.BoardView.CellToWorld(game.Config, cell.X, cell.Y)
                + (Vector3.up * (game.DieAt(cell.X, cell.Y) == null ? 0 : 1)));
            // Two steps away and not hidden behind another die.
            var direction = Directions.All.First(d => game.Preview(pip, d).Kind != MoveKind.None
                && Tumblepip.View.BoardView.CellAt(game, _app.RayThrough(PointOf(CellAhead(d)))) == CellAhead(d));
            var (x, y) = CellAhead(direction);
            var point = PointOf((x, y));
            var taps = Root.Q("taps");
            Touch<PointerDownEvent>(taps, EventType.MouseDown, point);
            yield return Until(() => pip.X == x && pip.Y == y, "Pip arriving");
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That((pip.X, pip.Y), Is.EqualTo((x, y)), "Pip stays");
            Touch<PointerUpEvent>(taps, EventType.MouseUp, point);
        }

        [UnityTest]
        public IEnumerator ControlsChangeInThePauseMenu()
        {
            Play();
            yield return Until(() => Has("arrows"), "the game");
            foreach (var name in new[] { "pad-middle", "stick", "taps", "swipe", "arrows" })
            {
                Click("pause");
                yield return Until(() => Has("controls"), "the pause menu");
                Click("controls");
                Click("resume");
                yield return null;
                yield return null;
                Assert.That(Has(name), Is.True, name);
            }
            Assert.That(_saved.Controls, Is.EqualTo(ControlStyle.Arrows));
        }

        [UnityTest]
        public IEnumerator BeginnersStartWithTheIntroduction()
        {
            _saved.KnowsRules = false;
            Click("play");
            yield return Until(() => Has("skip"), "the introduction");
            var session = (TutorialSession)_app.Session;
            while (session.Phase == SessionPhase.Playing)
            {
                var lesson = session.Lesson;
                foreach (var direction in new[] { Direction.East, Direction.North, Direction.West })
                {
                    var pip = session.Game.Players[0];
                    var moves = pip.Moves;
                    _app.Press(direction);
                    _app.Release();
                    yield return Until(() => pip.Moves > moves && session.Game.IsWaiting, "moving");
                    if (session.IsReached) break;
                }
                yield return Until(() => session.IsReached, $"lesson {lesson + 1}");
                yield return Until(() => Has("celebration"), "the celebration");
                Assert.That(Root.Query<Label>().ToList().Any(l => l.text == "Correct!"), Is.True);
                yield return Until(() => session.Lesson > lesson || session.Phase == SessionPhase.Over, "the next lesson");
            }
            yield return null;
            Click("finish");
            yield return Until(() => Has("pause"), "the game");
            Assert.That(_app.Kind, Is.EqualTo(PlayKind.Solo));
            Assert.That(_saved.KnowsRules, Is.True);
        }

        [UnityTest]
        public IEnumerator ASoloGameContinuesAfterARestart()
        {
            Assert.That(Has("continue"), Is.False);
            Play();
            yield return Until(() => Has("pause") && _app.Session.Game.Tick > 20, "the game");
            Click("pause");
            yield return Until(() => Has("quit"), "the pause menu");
            var saved = SavedGame.Write(_app.Session.Game);
            Click("quit");
            yield return Launch();
            Click("continue");
            yield return Until(() => Has("resume"), "the game, paused");
            Assert.That(SavedGame.Write(_app.Session.Game), Is.EqualTo(saved));
        }

        [UnityTest]
        public IEnumerator TheDailyGameHasOneTry()
        {
            Click("daily");
            Click("start");
            yield return Until(() => Has("pause") && _app.Session.Game.Tick > 5, "the game");
            _app.LeaveSession("");
            Assert.That(_saved.DailyGameOf(App.Today).Tick, Is.GreaterThan(5));
            Click("start");
            yield return Until(() => Has("resume"), "continuing");
            Click("resume");
            var session = _app.Session;
            for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
            yield return Until(() => Has("share"), "the result");
            GUIUtility.systemCopyBuffer = "";
            Click("share");
            Assert.That(GUIUtility.systemCopyBuffer, Does.Contain(App.DateOf(App.Today)));
            Click("quit");
            yield return Until(() => Has("back"), "the page");
            Assert.That(Has("share"), Is.True);
            Assert.That(Has("start"), Is.False);
        }

        [UnityTest]
        public IEnumerator ASolvedPuzzleIsRemembered()
        {
            Click("puzzles");
            Click("puzzle-1");
            yield return Until(() => Has("pause"), "the puzzle");
            foreach (var letter in Puzzle.All[0].Solution)
            {
                yield return Until(() => _app.Session.Game.IsWaiting, "waiting");
                _app.Press(Directions.All["NESW".IndexOf(letter)]);
                _app.Release();
                // No hints on the way.
                Assert.That(Has("celebration") || Root.Q(className: "popup") != null, Is.False);
                yield return Until(() => !_app.Session.Game.IsWaiting, "moving");
            }
            // First a sign that it was right, then the result.
            yield return Until(() => Has("celebration"), "the celebration");
            Assert.That(Has("next"), Is.False);
            yield return Until(() => Has("next"), "the result");
            Assert.That(_saved.Seeds, Is.EqualTo(Puzzle.All[0].Start().Dice.Count));
            Assert.That(_saved.SolvedPuzzles, Is.EquivalentTo(new[] { 0 }));
            Assert.That(_saved.Coins, Is.EqualTo(Shop.PuzzleCoins + (_saved.Seeds / 2)));
            Click("next");
            yield return Until(() => _app.PuzzleIndex == 1 && Has("pause") && !Has("next"), "the next puzzle");
        }

        [UnityTest]
        public IEnumerator EverySoloModeEndsWithItsOwnRecord()
        {
            foreach (var (name, mode) in new[] { ("countdown", GameMode.Countdown), ("orders", GameMode.Orders) })
            {
                Play(name);
                yield return Until(() => Has("pause"), name);
                var session = _app.Session;
                Assert.That(session.Mode, Is.EqualTo(mode));
                Assert.That(Root.Q("order").resolvedStyle.display == DisplayStyle.Flex, Is.EqualTo(mode == GameMode.Orders));
                for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
                yield return Until(() => Has("again"), "the result");
                Click("again");
                yield return Until(() => _app.Session != session && !Has("again"), "another game");
                Assert.That(_app.Session.Mode, Is.EqualTo(mode));
                _app.LeaveSession("");
            }
            Assert.That(_saved.RecordSolo(9, 1, GameMode.Orders), Is.True);
            Assert.That((_saved.BestScoreOf(GameMode.Orders), _saved.BestScoreOf(GameMode.Countdown), _saved.BestScore),
                Is.EqualTo((9, 0, 0)));
        }

        [UnityTest]
        public IEnumerator ASolvedBlueprintLeadsToTheNext()
        {
            Play("blueprint");
            yield return Until(() => Has("pause"), "the blueprint");
            foreach (var letter in _app.Blueprint.Solution)
            {
                yield return Until(() => _app.Session.Game.IsWaiting, "waiting");
                _app.Press(Directions.All["NESW".IndexOf(letter)]);
                _app.Release();
                yield return Until(() => !_app.Session.Game.IsWaiting, "moving");
            }
            yield return Until(() => Has("next"), "the result");
            Assert.That((_saved.BlueprintLevel, _saved.BlueprintStars), Is.EqualTo((2, 1)));
            Assert.That((_saved.BlueprintsSolved, _saved.Seeds), Is.EqualTo((1, Garden.BlueprintSeeds)));
            Click("next");
            yield return Until(() => _app.Blueprint.Level == 2 && Has("pause") && !Has("next"), "the next level");
            Click("pause");
            yield return Until(() => Has("skip"), "the pause menu");
            Click("skip");
            yield return Until(() => _app.Blueprint.Level == 3, "the level after that");
            Assert.That((_saved.BlueprintLevel, _saved.BlueprintStars), Is.EqualTo((3, 1)));
        }

        [UnityTest]
        public IEnumerator AFriendsChallengeStartsTheSameDice()
        {
            var challenge = new Challenge(GameMode.Countdown, 77, 3);
            Click("together");
            Click("challenge");
            Assert.That(Root.Q<Button>("start").enabledSelf, Is.False);
            Root.Q<TextField>("code").value = "PIP-123-456-789";
            Assert.That(Root.Q<Button>("start").enabledSelf, Is.False);
            GUIUtility.systemCopyBuffer = "Try this: " + challenge.Code;
            Click("paste");
            Click("start");
            yield return Until(() => Has("pause"), "the game");
            Assert.That(_app.Session.Mode, Is.EqualTo(GameMode.Countdown));
            Assert.That(_app.Session.Game.Dice.Take(5).Select(d => (d.X, d.Y)), Is.EqualTo(challenge.Start().Dice.Take(5).Select(d => (d.X, d.Y))));
            Assert.That(Root.Q<Label>(className: "status").text, Does.Contain("Beat 3"));

            // The target is still there after a restart.
            _app.LeaveSession("");
            yield return Launch();
            Click("continue");
            yield return Until(() => Has("resume"), "the game, paused");
            Click("resume");
            var session = _app.Session;
            // Winning takes too long here.
            typeof(Player).GetProperty("Score").SetValue(session.Game.Players[0], 5);
            yield return null;
            for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
            yield return Until(() => Has("share"), "the result");
            Assert.That(Root.Query<Label>().ToList().Any(l => l.text == "Challenge won!"), Is.True);
            Click("share");
            Assert.That(Challenge.TryFind(GUIUtility.systemCopyBuffer, out var sent), Is.True);
            Assert.That((sent.Mode, sent.Number, sent.Score), Is.EqualTo((GameMode.Countdown, (ushort)77, 5)));
            Click("again");
            yield return Until(() => _app.Session != session && Has("pause"), "another try");
            Assert.That(_app.Challenge?.Code, Is.EqualTo(challenge.Code));
        }

        [UnityTest]
        public IEnumerator EveryDayHasOneGift()
        {
            Click("collect");
            yield return null;
            Assert.That(Has("collect"), Is.False);
            Assert.That((_saved.Coins, _saved.Gifts), Is.EqualTo((Shop.Gifts[0], 1)));
            yield return Launch();
            Assert.That(Has("collect"), Is.False);
            // The last one was some days ago.
            _saved.CollectGift(App.Today - 3);
            yield return Launch();
            Click("collect");
            Assert.That(_saved.Coins, Is.EqualTo(Shop.Gifts[0] + Shop.Gifts[1] + Shop.Gifts[2]));
        }

        [UnityTest]
        public IEnumerator SkinsCostCoinsOnce()
        {
            Click("shop");
            Click("dice-1");
            Assert.That(Root.Q<Button>("action").enabledSelf, Is.False, "too expensive");
            Assert.That(_saved.Buy(DiceSkin.Pastel), Is.False);
            _saved.AddCoins(300);
            Click("dice-2");
            Click("action");
            Assert.That((_saved.Coins, _saved.DiceSkin), Is.EqualTo((300 - Shop.PriceOf(DiceSkin.Stripes), DiceSkin.Stripes)));
            Assert.That(Tumblepip.View.DieArt.Skin, Is.EqualTo(DiceSkin.Stripes));
            Click("world-1");
            Click("action");
            var left = _saved.Coins;
            Assert.That(_saved.World, Is.EqualTo(World.Meadow));
            foreach (var (item, used) in new[] { ("dice-0", DiceSkin.Paper), ("dice-2", DiceSkin.Stripes) })
            {
                Click(item);
                Click("action");
                Assert.That((_saved.Coins, _saved.DiceSkin), Is.EqualTo((left, used)), "it is already bought");
            }
            yield return Launch();
            Assert.That((_saved.World, Tumblepip.View.DieArt.Skin), Is.EqualTo((World.Meadow, DiceSkin.Stripes)));
            Play();
            yield return Until(() => Has("pause"), "the game");
        }

        [UnityTest]
        public IEnumerator EveryLandscapeCanBeBuilt()
        {
            _saved.AddCoins(10000);
            foreach (World world in Enum.GetValues(typeof(World)))
            {
                _saved.Buy(world);
                _saved.World = world;
                _app.UseSkins();
                Play();
                yield return Until(() => Has("pause"), "the game");
                yield return null;
                _app.LeaveSession("");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheGardenGrowsAndPipDressesUp()
        {
            Assert.That(_app.HasNewInGarden, Is.False);
            Click("garden");
            Click("hat-1");
            Assert.That(_saved.Look.Hat, Is.EqualTo(Hat.None), "still locked");
            Click("back");
            _saved.AddSeeds(1500, 5);
            yield return Launch();
            Assert.That(_app.HasNewInGarden, Is.True);
            Assert.That(GameObject.Find("Garden").transform.childCount, Is.EqualTo(Garden.Plants.Count));
            Click("garden");
            foreach (var hat in new[] { Hat.Acorn, Hat.Party, Hat.TopHat })
            {
                Click($"hat-{(int)hat}");
                yield return null;
                Assert.That(_saved.Look.Hat, Is.EqualTo(hat));
            }
            Click("leaves-1");
            Click("back");
            Assert.That(_app.HasNewInGarden, Is.False);
            Play();
            yield return Until(() => Has("pause"), "the game");
            Assert.That(_app.Session.Seats[0].Look, Is.EqualTo(new Look(Hat.TopHat, Leaves.Autumn)));
        }

        [UnityTest]
        public IEnumerator TheStartScreenIsAToy()
        {
            var letter = Root.Q("letter-1");
            using (var e = PointerDownEvent.GetPooled())
            {
                e.target = letter;
                letter.SendEvent(e);
            }
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(Mathf.Abs(letter.style.rotate.value.angle.value), Is.GreaterThan(10));
            // Everything has dropped in, and nothing sticks out of the screen.
            yield return new WaitForSecondsRealtime(1.8f);
            foreach (var name in new[] { "letter-1", "letter-9", "play", "together" })
            {
                var bounds = Root.Q(name).worldBound;
                Assert.That(bounds.width, Is.GreaterThan(20), name);
                Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(0), name);
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(Root.worldBound.xMax), name);
            }
            var pip = GameObject.Find("Pip 0").transform.parent;
            var x = pip.localPosition.x;
            yield return Until(() =>
            {
                // Again and again, because Pip finishes a step of its own first.
                // It starts near the right end, so there is room in the west.
                _app.SteerPip(Direction.West);
                return pip.localPosition.x < x - 0.2f;
            }, "Pip walking");
        }

        [UnityTest]
        public IEnumerator PlayingForTerritory()
        {
            Click("computer");
            Click("mode-2");
            Click("start");
            yield return Until(() => Has("pause"), "the game");
            Assert.That(_app.Session.Mode, Is.EqualTo(GameMode.Territory));
            var session = _app.Session;
            for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
            yield return Until(() => Has("again"), "the result");
        }

        [UnityTest]
        public IEnumerator PlayingAgainstTheComputer()
        {
            Click("computer");
            Click("opponents-2");
            Click("level-3");
            Click("start");
            yield return Until(() => Has("pause"), "the game");
            Assert.That(_app.Session.Seats.Count, Is.EqualTo(3));
            yield return Until(() => _app.Session.Game.PlayerById(2).Moves > 3, "the computer moving");
        }

        [UnityTest]
        public IEnumerator AFriendJoinsAndBothPlay()
        {
            Click("together");
            yield return Until(() => Has("host"), "the page");
            Click("host");
            yield return Until(() => Has("start"), "the lobby");
            Assert.That(Root.Q<Button>("start").enabledSelf, Is.False);

            var connecting = Lan.Connect(new IPEndPoint(IPAddress.Loopback, ((HostSession)_app.Session).Port));
            yield return Until(() => connecting.IsCompleted, "connecting");
            using var friend = new GuestSession("Ben", connecting.Result);
            IEnumerator Together(Func<bool> condition, string what) => Until(() =>
            {
                friend.Update(Time.unscaledDeltaTime);
                return condition();
            }, what);

            yield return Together(() => friend.Phase == SessionPhase.Lobby && Root.Q<Button>("start").enabledSelf, "joining");
            Assert.That(Root.Query<Label>().ToList().Any(l => l.text == "Ben"), Is.True);
            Click("start");
            yield return Together(() => friend.Phase == SessionPhase.Playing && Has("pause"), "starting");
            var x = friend.Game.PlayerById(1).X;
            friend.Press(Direction.West);
            friend.Release();
            yield return Together(() => _app.Session.Game.PlayerById(1).X == x - 1, "the friend moving");
        }

        [UnityTest]
        public IEnumerator JoiningAGameAndLosingTheHost()
        {
            var host = new HostSession("Anna", new LanHost(0, 0));
            Click("together");
            yield return Until(() => Has("address"), "the page");
            Root.Q<TextField>("address").value = "nonsense";
            Click("join");
            Assert.That(_app.Session, Is.Null);
            Root.Q<TextField>("address").value = $"127.0.0.1:{host.Port}";
            Click("join");
            IEnumerator Together(Func<bool> condition, string what) => Until(() =>
            {
                host.Update(Time.unscaledDeltaTime);
                return condition();
            }, what);
            yield return Together(() => Has("leave") && host.CanStart, "the lobby");
            Assert.That(Has("start"), Is.False);
            host.StartGame(1);
            yield return Together(() => Has("pause"), "the game");
            host.Dispose();
            yield return Until(() => Has("host"), "going back");
            Assert.That(Root.Query<Label>().ToList().Any(l => l.text == "The host closed the game."), Is.True);
        }

        [UnityTest]
        public IEnumerator ASoloGameEndsAndSavesTheRecord()
        {
            Assert.That(_saved.RecordSolo(12, 2), Is.True);
            Assert.That(_saved.RecordSolo(5, 3), Is.False);
            Assert.That((_saved.BestScore, _saved.BestChain), Is.EqualTo((12, 3)));
            Play();
            yield return Until(() => Has("pause"), "the game");
            // Fast-forward: nobody moves, so the board fills up.
            var session = _app.Session;
            for (var i = 0; i < 100000 && session.Phase == SessionPhase.Playing; i++) session.Update(0.1f);
            yield return Until(() => Has("again"), "the result");
            Click("again");
            yield return Until(() => _app.Session != session && !Has("again"), "another game");
        }
    }
}
