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

        [UnityTest]
        public IEnumerator PlayingPausingAndLeaving()
        {
            Click("play");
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
            Click("play");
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
            Click("play");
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
            Click("play");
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
            foreach (var page in new[] { "how", "settings", "together", "daily", "puzzles", "computer" })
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
            foreach (var page in new[] { "how", "settings", "daily", "puzzles", "computer", "together" })
            {
                Click(page);
                yield return CheckGerman(page);
                if (page == "together") break;
                Click("back");
            }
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
            Click("play");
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
            foreach (var name in new[] { "sound", "vibration", "buttons" })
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
            Root.Q<Toggle>("buttons").value = false;
            yield return Launch();
            Assert.That(_app.Saved.Sound, Is.False);
            Click("play");
            yield return Until(() => Has("arrows"), "the game");
            Assert.That(Root.Q("arrows").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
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
            Click("play");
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
                yield return Until(() => !_app.Session.Game.IsWaiting, "moving");
            }
            yield return Until(() => Has("next"), "the result");
            Assert.That(_saved.SolvedPuzzles, Is.EquivalentTo(new[] { 0 }));
            Click("next");
            yield return Until(() => _app.PuzzleIndex == 1 && Has("pause") && !Has("next"), "the next puzzle");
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
            Click("play");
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
