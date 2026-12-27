using System;
using System.Collections.Generic;
using System.Net;
using Tumblepip.Device;
using Tumblepip.Domain;
using Tumblepip.Net;
using Tumblepip.Session;
using Tumblepip.UI;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip
{
    /// <summary>What the player chose on the start screen.</summary>
    public enum PlayKind
    {
        Solo,
        Daily,
        Puzzle,
        Blueprint,
        Tutorial,
        Computer,
        Together,
    }

    /// <summary>Connects the game, the 3D view and the screens.</summary>
    public sealed class App : MonoBehaviour
    {
        private static readonly List<FoundGame> NoGames = new List<FoundGame>();

        [SerializeField] private UIDocument _document;
        [SerializeField] private CameraRig _camera;
        [SerializeField] private BoardView _board;
        [SerializeField] private Sounds _sounds;

        // On Android this is the back button. An action also notices when it is
        // pressed and released within one frame.
        private readonly InputAction _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");

        private VisualElement _root;
        private UI.Screen _screen;
        private MatchSession _session;
        private Scenery _scenery;
        private LanSearch _search;
        private bool _joining;
        private int _shownPlayer = -1;
        private int _lastBusy;
        private int _day;
        private bool _wasHome;
        private int _seeds;
        private int _chain;
        private Progress _before;
        private int _coinsBefore;
        private Challenge? _afterTutorial;

        private const string StorePage = "https://play.google.com/store/apps/details?id=ch.joshuahemmings.tumblepip";

        /// <summary>Tests replace it before the app starts.</summary>
        public static SavedData SavedOverride { get; set; }

        /// <summary>A language tag such as de-CH, for tests.</summary>
        public static string LanguageOverride { get; set; }

        public SavedData Saved { get; private set; }
        public BuildInfo Build { get; private set; }

        /// <summary>Null on the start screen.</summary>
        public MatchSession Session => _session;
        public PlayKind Kind { get; private set; }

        /// <summary>Counts from 0.</summary>
        public int PuzzleIndex { get; private set; }

        /// <summary>The dice of the solo game. Null if they aren't known.</summary>
        public Challenge? Challenge { get; private set; }

        /// <summary>The one that is or was last played.</summary>
        public Blueprint Blueprint { get; private set; }

        /// <summary>Such as 20261224.</summary>
        public static int Today => (DateTime.Today.Year * 10000) + (DateTime.Today.Month * 100) + DateTime.Today.Day;

        /// <summary>Such as 2026-12-24, which every language understands.</summary>
        public static string DateOf(int day) => $"{day / 10000}-{day / 100 % 100:00}-{day % 100:00}";

        public IReadOnlyList<FoundGame> NearbyGames => _search?.Games ?? NoGames;

        private void Awake()
        {
            Language = LanguageOverride ?? Phone.Language;
            Saved = SavedOverride ?? new SavedData();
            Build = BuildInfo.Load();
            Application.targetFrameRate = 60;
            _root = _document.rootVisualElement;
            _root.styleSheets.Add(Resources.Load<StyleSheet>("Style"));
            _root.AddToClassList("root");
            UseSkins();
            _back.performed += _ => _screen?.Back();
            _back.Enable();
        }

        private void Start() => ShowHome();

        private void OnDestroy()
        {
            _back.Dispose();
            StopSearching();
            _session?.Dispose();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Release();
            // Android stops the app soon, and guests would wait without knowing why.
            // In the introduction, time stands still by itself.
            if (Kind != PlayKind.Tutorial) (_session as LocalSession)?.SetPaused(true);
            // The app may never come back.
            KeepSeeds();
            SaveProgress();
        }

        private void OnApplicationQuit()
        {
            KeepSeeds();
            SaveProgress();
        }

        private void Update()
        {
            FitScreen();
            ReadKeys();
            _session?.Update(Time.unscaledDeltaTime);
            FollowSession();
            var hasBoard = _session?.Game != null && _screen.Stage != null;
            _board.gameObject.SetActive(hasBoard);
            if (hasBoard) Draw(_session);
            _screen.Refresh();
        }

        public void ShowHome()
        {
            StopSearching();
            // What has grown since the last time sprouts now.
            _scenery.Grow(Garden.GrownWith(Saved.Seeds), _wasHome);
            _scenery.Dress(Saved.Look);
            Show(new HomeScreen(this, !_wasHome));
            _wasHome = true;
        }

        /// <summary>The solo modes, or the introduction for someone who has never played.</summary>
        public void ChooseMode()
        {
            if (Saved.KnowsRules) ShowModes();
            else StartTutorial();
        }

        public void ShowModes() => Show(new ModesScreen(this));

        public void ShowHelp() => Show(new HelpScreen(this));
        public void ShowSettings() => Show(new SettingsScreen(this));
        public void ShowTogether() => ShowTogether("");

        /// <summary>Whether something was unlocked that the player hasn't looked at.</summary>
        public bool HasNewInGarden => Garden.CountUnlocked(Saved.Progress) > Saved.GardenSeen;

        public void ShowGarden()
        {
            Saved.GardenSeen = Garden.CountUnlocked(Saved.Progress);
            Show(new GardenScreen(this));
        }

        public void Dress(Look look)
        {
            Saved.Look = look;
            _scenery.Dress(look);
        }

        public void ShowShop() => Show(new ShopScreen(this));

        /// <summary>Shows the dice and the landscape that the player chose in the shop.</summary>
        public void UseSkins()
        {
            DieArt.Skin = Saved.DiceSkin;
            Palette.Use(Saved.World);
            _camera.Camera.backgroundColor = Palette.Background;
            _root.EnableInClassList("dark-sky", Palette.IsDark);
            if (_scenery != null)
            {
                // It is still there until the end of the frame.
                _scenery.gameObject.SetActive(false);
                Destroy(_scenery.gameObject);
            }
            _scenery = Scenery.Create(_camera.Camera, _screen == null ? Scenery.Place.Home : Scenery.Place.Page, Saved.World);
            _scenery.Grow(Garden.GrownWith(Saved.Seeds), false);
            _scenery.Dress(Saved.Look);
            _board.Rebuild();
        }

        /// <summary>Whether today's gift is still there. Beginners get to know the game first.</summary>
        public bool HasGift => Saved.KnowsRules && Shop.HasGift(Today, Saved.LastGiftDay);

        public void CollectGift()
        {
            if (!HasGift) return;
            Saved.CollectGift(Today);
            PlaySuccess();
        }

        public void ShowChallenge()
        {
            StopSearching();
            Show(new ChallengeScreen(this));
        }

        public void ShowDaily() => Show(new DailyScreen(this));
        public void ShowPuzzles() => Show(new PuzzlesScreen(this));
        public void ShowComputer() => Show(new ComputerScreen(this));

        public void PlaySolo(GameMode mode) => PlayChallenge(new Challenge(mode, (ushort)NewSeed(), 0));

        /// <summary>A solo game. The dice may come from a friend, with a score to beat.</summary>
        public void PlayChallenge(Challenge challenge)
        {
            if (!Saved.KnowsRules)
            {
                StartTutorial();
                _afterTutorial = challenge;
                return;
            }
            Saved.SoloGame = null;
            Saved.SoloChallenge = challenge;
            Challenge = challenge;
            var solo = new LocalSession(Saved.Name);
            solo.StartGame(challenge.Start());
            Enter(solo, PlayKind.Solo);
        }

        /// <summary>Sends the dice of the finished solo game with the score.</summary>
        public void ShareChallenge()
        {
            if (!(Challenge is Challenge played)) return;
            var score = _session.Game.TotalScore;
            Phone.Share(Tr("I scored {0} points in Tumblepip ({1}). Can you beat that with the same dice? Enter this code under Friends: {2}",
                score, ModesScreen.NameOf(played.Mode), new Challenge(played.Mode, played.Number, score).Code) + "\n" + StorePage);
        }

        public void ContinueSolo()
        {
            var game = Saved.SoloGame;
            if (game == null)
            {
                PlaySolo(GameMode.Endless);
                return;
            }
            Challenge = Saved.SoloChallenge;
            Resume(game, PlayKind.Solo);
        }

        public void PlayDaily()
        {
            var day = Today;
            // It may have become tomorrow, or yesterday in the settings, since the page opened.
            if (Saved.DailyResultOf(day) != null)
            {
                ShowDaily();
                return;
            }
            _day = day;
            var game = Saved.DailyGameOf(day);
            if (game != null)
            {
                Resume(game, PlayKind.Daily);
                return;
            }
            var session = new LocalSession(Saved.Name);
            session.StartGame(DailyGame.Start(day));
            // Counts as started from now on, because there is only one try.
            Saved.SaveDaily(day, session.Game);
            Enter(session, PlayKind.Daily);
        }

        public void ShareDaily()
        {
            if (Saved.DailyResultOf(_day == 0 ? Today : _day) is var (score, chain))
            {
                Phone.Share(Tr("Tumblepip, daily game of {0}: {1} points, longest chain {2}",
                    DateOf(_day == 0 ? Today : _day), score, chain));
            }
        }

        public void PlayPuzzle(int index)
        {
            PuzzleIndex = index;
            var session = new LocalSession(Saved.Name);
            session.StartGame(Puzzle.All[index].Start());
            Enter(session, PlayKind.Puzzle);
        }

        public void RetryPuzzle() => PlayPuzzle(PuzzleIndex);

        /// <param name="level">From 1.</param>
        public void PlayBlueprint(int level)
        {
            if (Blueprint?.Level != level) Blueprint = Blueprint.Create(level);
            var session = new LocalSession(Saved.Name);
            session.StartGame(Blueprint.Start());
            Enter(session, PlayKind.Blueprint);
        }

        /// <summary>Goes on without solving this one.</summary>
        public void SkipBlueprint()
        {
            Saved.BlueprintLevel = Mathf.Max(Saved.BlueprintLevel, Blueprint.Level + 1);
            PlayBlueprint(Blueprint.Level + 1);
        }

        public void PlayComputer()
        {
            var bots = new BotLevel[Saved.Opponents];
            for (var i = 0; i < bots.Length; i++) bots[i] = Saved.OpponentLevel;
            var session = new LocalSession(Saved.Name, bots);
            session.StartGame(NewSeed(), GameConfig.For(Saved.OpponentMode));
            Enter(session, PlayKind.Computer);
        }

        public void StartTutorial()
        {
            _afterTutorial = null;
            Enter(new TutorialSession(Saved.Name), PlayKind.Tutorial);
        }

        /// <summary>Done or skipped. Goes on to the game that the player wanted to play.</summary>
        public void FinishTutorial()
        {
            Saved.KnowsRules = true;
            if (_afterTutorial is Challenge challenge) PlayChallenge(challenge);
            else ContinueSolo();
        }

        private void Resume(Game game, PlayKind kind)
        {
            var session = new LocalSession(Saved.Name);
            session.StartGame(game);
            // Time to look at the board first.
            session.SetPaused(true);
            Enter(session, kind);
        }

        /// <summary>What the last game brought for the garden.</summary>
        public (int Seeds, int Coins, Progress Before) Harvest => (Saved.Seeds - _before.Seeds, Saved.Coins - _coinsBefore, _before);

        private void StartHarvest()
        {
            _before = Saved.Progress;
            _coinsBefore = Saved.Coins;
        }

        private void KeepSeeds()
        {
            if (_seeds > 0) Saved.AddSeeds(_seeds, _chain);
            _seeds = _chain = 0;
        }

        private void SaveProgress()
        {
            if (_session == null || _session.Phase != SessionPhase.Playing) return;
            if (Kind == PlayKind.Solo) Saved.SoloGame = _session.Game;
            if (Kind == PlayKind.Daily) Saved.SaveDaily(_day, _session.Game);
        }

        public void Host()
        {
            StopSearching();
            Phone.ReceiveBroadcasts(true);
            Enter(new HostSession(Saved.Name, new LanHost()), PlayKind.Together);
        }

        public void StartHosted() => (_session as HostSession)?.StartGame(NewSeed());

        public async void Join(IPEndPoint endPoint)
        {
            if (_joining) return;
            _joining = true;
            (_screen as TogetherScreen)?.Say(Tr("Connecting…"));
            var connection = await Lan.Connect(endPoint);
            _joining = false;
            // The player may have left this screen in the meantime.
            if (this == null || !(_screen is TogetherScreen together))
            {
                connection?.Dispose();
                return;
            }
            if (connection == null)
            {
                together.Say(Tr("No answer. Check that both phones are on the same Wi-Fi."));
                return;
            }
            StopSearching();
            Enter(new GuestSession(Saved.Name, connection, endPoint, Saved.Look), PlayKind.Together);
        }

        /// <param name="message">Shown on the next screen, if there is something to say.</param>
        public void LeaveSession(string message)
        {
            KeepSeeds();
            SaveProgress();
            _session?.Dispose();
            _session = null;
            Phone.ReceiveBroadcasts(false);
            _board.Clear();
            switch (Kind)
            {
                case PlayKind.Daily:
                    ShowDaily();
                    break;
                case PlayKind.Puzzle:
                    ShowPuzzles();
                    break;
                case PlayKind.Blueprint:
                    ShowModes();
                    break;
                case PlayKind.Computer:
                    ShowComputer();
                    break;
                case PlayKind.Together:
                    ShowTogether(message);
                    break;
                default:
                    ShowHome();
                    break;
            }
        }

        public void Press(Direction direction) => _session?.Press(direction);
        public void Release() => _session?.Release();

        /// <summary>Moves the Pip on the start screen.</summary>
        public void SteerPip(Direction direction) => _scenery.Steer(direction);

        public void PlayNote(int halfTones) => Sound(() => _sounds.Note(halfTones));
        /// <summary>For something that was solved.</summary>
        public void PlaySuccess()
        {
            Sound(_sounds.Success);
            if (Saved.Vibration) Phone.Vibrate(60, 220);
        }

        public void PlayKnock() => Sound(_sounds.Roll);

        /// <summary>For an order that was done or missed.</summary>
        public void PlayOrder(bool done) => Sound(() =>
        {
            if (done) _sounds.Match(5);
            else _sounds.Over();
        });

        private static uint NewSeed() => (uint)Environment.TickCount ^ (uint)Guid.NewGuid().GetHashCode();

        private void ShowTogether(string message)
        {
            _search ??= new LanSearch();
            Show(new TogetherScreen(this, message));
        }

        private void StopSearching()
        {
            _search?.Dispose();
            _search = null;
        }

        private void Enter(MatchSession session, PlayKind kind)
        {
            KeepSeeds();
            _session?.Dispose();
            _session = session;
            (session as LocalSession)?.Wear(Saved.Look);
            StartHarvest();
            Kind = kind;
            _wasOver = false;
            _session.Matched += OnMatched;
            _board.Clear();
            Show(session.Phase == SessionPhase.Playing ? NewBoardScreen() : new LobbyScreen(this, session));
        }

        private UI.Screen NewBoardScreen() => _session is TutorialSession tutorial
            ? new TutorialScreen(this, tutorial)
            : (UI.Screen)new PlayScreen(this, _session);

        private void Show(UI.Screen screen)
        {
            _screen = screen;
            _root.Clear();
            _root.Add(screen);
            _scenery.Show(screen is HomeScreen || screen is GardenScreen ? Scenery.Place.Home
                : screen.Stage != null ? Scenery.Place.Game : Scenery.Place.Page);
            screen.Refresh();
        }

        private void FollowSession()
        {
            if (_session == null) return;
            // A dark screen would end the game for everyone.
            UnityEngine.Device.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            switch (_session.Phase)
            {
                case SessionPhase.Closed:
                    LeaveSession(Explain(_session.ClosedBecause));
                    break;
                case SessionPhase.Lobby when _screen is BoardScreen:
                    Show(new LobbyScreen(this, _session));
                    break;
                case SessionPhase.Playing when !(_screen is BoardScreen) || _wasOver:
                    _wasOver = false;
                    KeepSeeds();
                    StartHarvest();
                    _board.Clear();
                    Show(NewBoardScreen());
                    break;
                case SessionPhase.Over when !_wasOver:
                    _wasOver = true;
                    OnGameOver();
                    break;
            }
        }

        private bool _wasOver;

        private void OnGameOver()
        {
            var game = _session.Game;
            KeepSeeds();
            // What was solved has its own sound.
            if (Kind != PlayKind.Tutorial && !game.IsSolved) Sound(_sounds.Over);
            if (HasWon(game)) Saved.AddCoins(Shop.WinCoins);
            switch (Kind)
            {
                case PlayKind.Solo:
                    Saved.SoloGame = null;
                    if (Saved.RecordSolo(game.Players[0].Score, game.Players[0].BestChain, game.Config.Mode))
                        (_screen as PlayScreen)?.SetRecord();
                    break;
                case PlayKind.Daily:
                    Saved.AddCoins(Shop.DailyGameCoins);
                    Saved.FinishDaily(_day, game.Players[0].Score, game.Players[0].BestChain);
                    break;
                case PlayKind.Puzzle when game.IsSolved:
                    if (!Saved.SolvedPuzzles.Contains(PuzzleIndex)) Saved.AddCoins(Shop.PuzzleCoins);
                    Saved.MarkSolved(PuzzleIndex);
                    break;
                case PlayKind.Blueprint:
                    if (Blueprint.Level >= Saved.BlueprintLevel)
                    {
                        Saved.BlueprintsSolved++;
                        Saved.AddSeeds(Garden.BlueprintSeeds, 0);
                        Saved.AddCoins(Shop.BlueprintCoins);
                    }
                    Saved.BlueprintLevel = Mathf.Max(Saved.BlueprintLevel, Blueprint.Level + 1);
                    if (game.Players[0].Moves <= Blueprint.Solution.Length) Saved.BlueprintStars++;
                    break;
                case PlayKind.Tutorial:
                    Saved.KnowsRules = true;
                    break;
            }
        }

        /// <summary>Alone at the top, against others.</summary>
        private bool HasWon(Game game)
        {
            var me = game.PlayerById(_session.LocalPlayerId);
            if (!game.Config.IsVersus || me == null || game.Players.Count < 2) return false;
            foreach (var other in game.Players)
                if (other != me && game.ScoreOf(other) >= game.ScoreOf(me)) return false;
            return true;
        }

        private static string Explain(CloseReason reason) => reason switch
        {
            CloseReason.HostLeft => Tr("The host closed the game."),
            CloseReason.ConnectionLost => Tr("The connection was lost."),
            CloseReason.GameFull => Tr("That game is full."),
            CloseReason.AlreadyPlaying => Tr("That game has already started."),
            CloseReason.DifferentVersion => Tr("You have different versions of Tumblepip. Update it on both phones."),
            _ => "",
        };

        private void OnMatched(DiceMatched match)
        {
            Sound(() => _sounds.Match(match.Chain));
            if (match.PlayerId == _session.LocalPlayerId && Saved.Vibration) Phone.Vibrate(35, 180);
            if (match.PlayerId == _session.LocalPlayerId && Kind != PlayKind.Tutorial)
            {
                _seeds += match.DieIds.Count;
                _chain = Mathf.Max(_chain, match.Chain);
            }
            (_screen as PlayScreen)?.ShowMatch(match, PanelPositionOf(match.X, match.Y));
        }

        /// <summary>Where on the screen something above this cell is.</summary>
        private Vector2 PanelPositionOf(int x, int y) =>
            PanelPointOf(BoardView.CellToWorld(_session.Game.Config, x, y) + (Vector3.up * 1.3f));

        public Vector2 PanelPointOf(Vector3 world) => RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, world, _camera.Camera);

        /// <summary>From the camera through this point of the screen.</summary>
        public Ray RayThrough(Vector2 panel)
        {
            var all = _root.worldBound;
            return _camera.Camera.ViewportPointToRay(new Vector2((panel.x - all.x) / all.width, 1 - ((panel.y - all.y) / all.height)));
        }

        private void Sound(Action play)
        {
            _sounds.IsOn = Saved.Sound;
            play();
        }

        private void Draw(MatchSession session)
        {
            var game = session.Game;
            var key = session.LocalPlayerId;
            if (key != _shownPlayer)
            {
                _shownPlayer = key;
                _board.Clear();
            }
            _board.Show(game, session.LocalPlayerId, session.Fraction, session.Seats);

            var busy = game.PlayerById(session.LocalPlayerId)?.BusyTicks ?? 0;
            if (busy > _lastBusy)
            {
                Sound(_sounds.Roll);
                if (Saved.Vibration) Phone.Vibrate(8, 60);
            }
            _lastBusy = busy;

            var stage = _screen.Stage;
            var all = _root.worldBound;
            if (stage == null || all.width <= 0 || float.IsNaN(stage.worldBound.width)) return;
            var area = stage.worldBound;
            _camera.Frame(new Rect((area.x - all.x) / all.width, 1 - ((area.yMax - all.y) / all.height),
                area.width / all.width, area.height / all.height), new Vector2(game.Config.Width, game.Config.Height));
        }

        /// <summary>Same size of text and buttons on every phone, a bit more room on tablets.</summary>
        private void FitScreen()
        {
            float width = UnityEngine.Device.Screen.width, height = UnityEngine.Device.Screen.height;
            if (width < 1 || height < 1) return;
            var shortSide = Mathf.Min(width, height);
            var isTablet = Mathf.Max(width, height) / shortSide < 1.7f;
            var scale = shortSide / (isTablet ? 640 : 390);
            _document.panelSettings.scale = scale;
            _root.EnableInClassList("landscape", width > height);
            var safe = UnityEngine.Device.Screen.safeArea;
            _root.style.paddingLeft = safe.xMin / scale;
            _root.style.paddingRight = (width - safe.xMax) / scale;
            _root.style.paddingTop = (height - safe.yMax) / scale;
            _root.style.paddingBottom = safe.yMin / scale;
        }

        private void ReadKeys()
        {
            var keys = Keyboard.current;
            if (keys == null || !(_screen is BoardScreen)) return;
            Key(keys.upArrowKey, keys.wKey, Direction.North);
            Key(keys.rightArrowKey, keys.dKey, Direction.East);
            Key(keys.downArrowKey, keys.sKey, Direction.South);
            Key(keys.leftArrowKey, keys.aKey, Direction.West);
        }

        private void Key(UnityEngine.InputSystem.Controls.KeyControl a,
            UnityEngine.InputSystem.Controls.KeyControl b, Direction direction)
        {
            if (a.wasPressedThisFrame || b.wasPressedThisFrame) Press(direction);
            if (a.wasReleasedThisFrame || b.wasReleasedThisFrame) Release();
        }
    }
}
