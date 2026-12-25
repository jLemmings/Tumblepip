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

namespace Tumblepip
{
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
        private LocalSession _demo;
        private LanSearch _search;
        private float _demoMoveIn;
        private bool _joining;
        private int _shownPlayer = -1;
        private int _lastBusy;

        /// <summary>Tests replace it before the app starts.</summary>
        public static SavedData SavedOverride { get; set; }

        public SavedData Saved { get; private set; }
        public BuildInfo Build { get; private set; }

        /// <summary>Null on the start screen.</summary>
        public MatchSession Session => _session;
        public IReadOnlyList<FoundGame> NearbyGames => _search?.Games ?? NoGames;

        private void Awake()
        {
            Saved = SavedOverride ?? new SavedData();
            Build = BuildInfo.Load();
            Application.targetFrameRate = 60;
            _camera.Camera.backgroundColor = Palette.Background;
            _root = _document.rootVisualElement;
            _root.styleSheets.Add(Resources.Load<StyleSheet>("Style"));
            _root.AddToClassList("root");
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
            (_session as LocalSession)?.SetPaused(true);
        }

        private void Update()
        {
            FitScreen();
            ReadKeys();
            _session?.Update(Time.unscaledDeltaTime);
            FollowSession();
            var shown = _session?.Game != null ? _session : UpdateDemo();
            Draw(shown);
            _screen.Refresh();
        }

        public void ShowHome()
        {
            StopSearching();
            Show(new HomeScreen(this));
        }

        public void ShowHelp() => Show(new HelpScreen(this));
        public void ShowSettings() => Show(new SettingsScreen(this));
        public void ShowTogether() => ShowTogether("");

        public void PlaySolo()
        {
            _session?.Dispose();
            var solo = new LocalSession(Saved.Name);
            solo.StartGame(NewSeed());
            Enter(solo);
        }

        public void Host()
        {
            StopSearching();
            Phone.ReceiveBroadcasts(true);
            Enter(new HostSession(Saved.Name, new LanHost()));
        }

        public void StartHosted() => (_session as HostSession)?.StartGame(NewSeed());

        public async void Join(IPEndPoint endPoint)
        {
            if (_joining) return;
            _joining = true;
            (_screen as TogetherScreen)?.Say("Connecting…");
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
                together.Say("No answer. Check that both phones are on the same Wi-Fi.");
                return;
            }
            StopSearching();
            Enter(new GuestSession(Saved.Name, connection));
        }

        /// <param name="message">Shown on the next screen, if there is something to say.</param>
        public void LeaveSession(string message)
        {
            var wasSolo = _session != null && _session.GetType() == typeof(LocalSession);
            _session?.Dispose();
            _session = null;
            Phone.ReceiveBroadcasts(false);
            _board.Clear();
            if (wasSolo) ShowHome();
            else ShowTogether(message);
        }

        public void Press(Direction direction) => _session?.Press(direction);
        public void Release() => _session?.Release();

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

        private void Enter(MatchSession session)
        {
            _session = session;
            _session.Matched += OnMatched;
            _board.Clear();
            Show(session.Phase == SessionPhase.Playing
                ? new PlayScreen(this, session)
                : (UI.Screen)new LobbyScreen(this, session));
        }

        private void Show(UI.Screen screen)
        {
            _screen = screen;
            _root.Clear();
            _root.Add(screen);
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
                case SessionPhase.Lobby when _screen is PlayScreen:
                    Show(new LobbyScreen(this, _session));
                    break;
                case SessionPhase.Playing when !(_screen is PlayScreen) || _wasOver:
                    _wasOver = false;
                    _board.Clear();
                    Show(new PlayScreen(this, _session));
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
            Sound(_sounds.Over);
            if (_session.GetType() != typeof(LocalSession)) return;
            var me = _session.Game.Players[0];
            if (Saved.RecordSolo(me.Score, me.BestChain)) (_screen as PlayScreen)?.SetRecord();
        }

        private static string Explain(CloseReason reason) => reason switch
        {
            CloseReason.HostLeft => "The host closed the game.",
            CloseReason.ConnectionLost => "The connection was lost.",
            CloseReason.GameFull => "That game is full.",
            CloseReason.AlreadyPlaying => "That game has already started.",
            CloseReason.DifferentVersion => "You have different versions of Tumblepip. Update it on both phones.",
            _ => "",
        };

        private void OnMatched(DiceMatched match)
        {
            Sound(() => _sounds.Match(match.Chain));
            if (match.PlayerId == _session.LocalPlayerId && Saved.Vibration) Phone.Vibrate(35, 180);
            if (!(_screen is PlayScreen play)) return;
            var world = BoardView.CellToWorld(_session.Game.Config, match.X, match.Y) + (Vector3.up * 1.3f);
            play.ShowMatch(match, RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, world, _camera.Camera));
        }

        private void Sound(Action play)
        {
            _sounds.IsOn = Saved.Sound;
            play();
        }

        /// <summary>A Pip that wanders around behind the start screen.</summary>
        private MatchSession UpdateDemo()
        {
            if (_demo == null || _demo.Phase != SessionPhase.Playing)
            {
                _demo = new LocalSession("");
                _demo.StartGame(NewSeed(), new GameConfig { InitialDice = 16, SpawnTicks = 150 });
            }
            _demoMoveIn -= Time.unscaledDeltaTime;
            if (_demoMoveIn <= 0)
            {
                _demoMoveIn = UnityEngine.Random.Range(0.35f, 0.8f);
                _demo.Press(Directions.All[UnityEngine.Random.Range(0, 4)]);
                _demo.Release();
            }
            _demo.Update(Time.unscaledDeltaTime);
            return _demo;
        }

        private void Draw(MatchSession session)
        {
            var game = session.Game;
            var key = session == _demo ? -2 : session.LocalPlayerId;
            if (key != _shownPlayer)
            {
                _shownPlayer = key;
                _board.Clear();
            }
            _board.Show(game, session.LocalPlayerId, session.Fraction);

            var busy = game.PlayerById(session.LocalPlayerId)?.BusyTicks ?? 0;
            if (busy > _lastBusy && session != _demo)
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
            if (keys == null || !(_screen is PlayScreen)) return;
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
