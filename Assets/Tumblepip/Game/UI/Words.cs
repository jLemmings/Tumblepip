using System.Collections.Generic;

namespace Tumblepip.UI
{
    /// <summary>The app's texts in the phone's language. English is in the code and is the key.</summary>
    public static class Words
    {
        private static bool _german;
        private static bool _swiss;

        /// <summary>A language tag such as de-CH. Every language without a translation gets English.</summary>
        public static string Language
        {
            set
            {
                var parts = (value ?? "").Split('-', '_');
                // Android's own name for Swiss German is gsw.
                _german = parts[0] == "de" || parts[0] == "gsw";
                _swiss = System.Array.Exists(parts, p => p == "CH" || p == "LI");
            }
        }

        /// <param name="english">Always a literal, so that a test can find it. {0} is the first value.</param>
        public static string Tr(string english, params object[] values)
        {
            var text = _german && German.TryGetValue(english, out var german) ? german : english;
            // The only difference in spelling.
            if (_german && _swiss) text = text.Replace("ß", "ss");
            return values.Length == 0 ? text : string.Format(text, values);
        }

        public static readonly IReadOnlyDictionary<string, string> German = new Dictionary<string, string>
        {
            // Start screen
            ["Best score {0}  ·  Longest chain {1}"] = "Rekord {0}  ·  Längste Kette {1}",
            ["Play"] = "Spielen",
            ["Continue"] = "Fortsetzen",
            ["Daily game"] = "Tagesspiel",
            ["Puzzles"] = "Rätsel",
            ["Computer"] = "Computer",
            ["Friends"] = "Freunde",
            ["How to play"] = "Anleitung",
            ["Settings"] = "Einstellungen",
            ["Back"] = "Zurück",

            // Modes
            ["Choose a game"] = "Wähle ein Spiel",
            ["Endless"] = "Endlos",
            ["Territory"] = "Revier",
            ["Countdown"] = "Countdown",
            ["Orders"] = "Aufträge",
            ["Blueprint"] = "Bauplan",
            ["Keep the board from filling up for as long as you can."] = "Verhindere so lange wie möglich, dass das Feld voll wird.",
            ["Dice colour their cells when they sink. Whoever has the most cells after three minutes wins."] =
                "Versinkende Würfel färben ihre Felder. Wer nach drei Minuten die meisten Felder hat, gewinnt.",
            ["You have one minute, and every match adds time."] = "Du hast eine Minute, und jede Kombination bringt mehr Zeit.",
            ["Sink the dice that are asked for. If you are too late, extra dice arrive."] =
                "Versenke die verlangten Würfel. Bist du zu spät, kommen zusätzliche.",
            ["Roll the dice onto the marked cells, with the right number on top. Take your time."] =
                "Rolle die Würfel auf die markierten Felder, mit der richtigen Zahl oben. Lass dir Zeit.",
            ["Best score {0}"] = "Rekord {0}",
            ["Level {0}  ·  {1} solved the shortest way"] = "Level {0}  ·  {1} auf kürzestem Weg gelöst",
            ["{0} points  ·  Level {1}"] = "{0} Punkte  ·  Level {1}",
            ["Sink {0} of {1}"] = "Versenkt: {0}/{1}",
            ["Order done!"] = "Auftrag erfüllt!",
            ["Too late! {0} extra dice"] = "Zu spät! {0} Würfel mehr",
            ["Orders done: {0}"] = "Aufträge erfüllt: {0}",
            ["moves  ·  shortest way {0}  ·  Level {1}"] = "Züge  ·  kürzester Weg {0}  ·  Level {1}",
            ["That was the shortest way!"] = "Das war der kürzeste Weg!",
            ["{0} moves. It can be done in {1}."] = "{0} Züge. Es geht auch mit {1}.",
            ["Next level"] = "Nächstes Level",

            // Introduction
            ["Try it out"] = "Ausprobieren",
            ["Again"] = "Nochmal",
            ["Skip"] = "Überspringen",
            ["Well done!"] = "Gut gemacht!",
            ["Swipe or use the arrows. Pip rolls the die along. Roll it three times and watch the number on top."] =
                "Wische oder nutze die Pfeile. Pip rollt den Würfel mit. Rolle ihn dreimal und achte auf die Zahl oben.",
            ["Two 2s that touch start to sink. Roll to the right, next to the other 2. It takes three 3s, four 4s and so on."] =
                "Zwei 2er, die sich berühren, versinken. Rolle nach rechts, neben die andere 2. Bei 3ern braucht es drei, bei 4ern vier und so weiter.",
            ["The 3s are sinking. Roll another 3 against them, to the right, before they are gone. That is a chain, and it's worth more."] =
                "Die 3er versinken. Rolle nach rechts eine weitere 3 an sie heran, bevor sie weg sind. Das ist eine Kette und zählt mehr.",
            ["A 1 is special. Roll it to the right, next to the sinking dice, and all other 1s on the board sink."] =
                "Die 1 ist besonders. Rolle sie nach rechts neben die versinkenden Würfel, und alle anderen 1er auf dem Feld versinken.",
            ["Pip can also stand on the floor and push dice. Push the 2 to the right, next to the other one."] =
                "Pip kann auch auf dem Boden stehen und Würfel schieben. Schiebe die 2 nach rechts, neben die andere.",
            ["You know the rules!"] = "Du kennst die Regeln!",
            ["In a real game, new dice keep coming. Don't let the board fill up."] =
                "Im richtigen Spiel kommen immer neue Würfel. Lass das Feld nicht voll werden.",

            // Daily game
            ["Everyone starts with the same dice today. You have three minutes and one try. Compare your score with your friends."] =
                "Heute starten alle mit den gleichen Würfeln. Du hast drei Minuten und einen Versuch. Vergleiche deine Punkte mit Freunden.",
            ["There are new dice tomorrow."] = "Morgen gibt es neue Würfel.",
            ["Longest chain {0}"] = "Längste Kette {0}",
            ["Share"] = "Teilen",
            ["Done"] = "Fertig",
            ["Time's up!"] = "Die Zeit ist um!",
            ["Tumblepip, daily game of {0}: {1} points, longest chain {2}"] =
                "Tumblepip, Tagesspiel vom {0}: {1} Punkte, längste Kette {2}",

            // Puzzles
            ["Make all dice sink before you run out of moves. Take your time: nothing happens until you move."] =
                "Lass alle Würfel versinken, bevor dir die Züge ausgehen. Lass dir Zeit: Es passiert nichts, bis du ziehst.",
            ["{0} of {1} solved"] = "{0} von {1} gelöst",
            ["moves left  ·  Puzzle {0}"] = "Züge übrig  ·  Rätsel {0}",
            ["Start again"] = "Neu beginnen",
            ["Try again"] = "Nochmal versuchen",
            ["Next puzzle"] = "Nächstes Rätsel",
            ["All puzzles"] = "Alle Rätsel",
            ["Solved!"] = "Gelöst!",
            ["No moves left"] = "Keine Züge mehr",

            // Against the computer
            ["Against the computer"] = "Gegen den Computer",
            ["Opponents"] = "Gegner",
            ["Difficulty"] = "Schwierigkeit",
            ["Easy"] = "Leicht",
            ["Medium"] = "Mittel",
            ["Hard"] = "Schwer",

            // How to play
            ["Roll"] = "Rollen",
            ["Swipe or use the arrows. Pip rolls the die underfoot in that direction. If there is already a die, Pip walks onto it."] =
                "Wische oder nutze die Pfeile. Pip rollt den Würfel unter sich in diese Richtung. Liegt dort schon ein Würfel, läuft Pip auf ihn.",
            ["Match"] = "Kombinieren",
            ["Put as many dice next to each other as the number on top: two 2s, three 3s, up to six 6s. They start to sink."] =
                "Bringe so viele Würfel nebeneinander, wie die Zahl oben zeigt: zwei 2er, drei 3er, bis zu sechs 6er. Dann versinken sie.",
            ["Chain"] = "Kette",
            ["Roll another die with the same number against sinking ones. It sinks too, and each link of the chain is worth more."] =
                "Rolle einen weiteren Würfel mit derselben Zahl an versinkende heran. Er versinkt auch, und jedes Glied der Kette zählt mehr.",
            ["Ones"] = "Einser",
            ["A 1 can't match by itself. Roll it next to sinking dice and every other 1 on the board sinks."] =
                "Eine 1 lässt sich nicht allein kombinieren. Rolle sie neben versinkende Würfel, und alle anderen 1er auf dem Feld versinken.",
            ["On the floor"] = "Auf dem Boden",
            ["When a die has sunk under Pip, push dice around or climb onto one that is at least half sunk."] =
                "Ist ein Würfel unter Pip versunken, schiebe andere Würfel herum oder klettere auf einen, der mindestens halb versunken ist.",
            ["The end"] = "Das Ende",
            ["New dice keep coming, faster and faster. A bright outline shows where the next one rises. Roll a die onto it in time to stop it. When the board is full, the game is over."] =
                "Es kommen immer neue Würfel, und immer schneller. Ein heller Umriss zeigt, wo der nächste auftaucht. Rolle rechtzeitig einen Würfel darauf, um ihn zu stoppen. Ist das Feld voll, ist das Spiel vorbei.",

            // Settings
            ["Sound"] = "Ton",
            ["Vibration"] = "Vibration",
            ["Arrow buttons"] = "Pfeiltasten",
            ["Swiping always works, with or without the buttons."] = "Wischen geht immer, mit oder ohne Tasten.",
            ["Privacy policy"] = "Datenschutzerklärung",
            ["Version {0}"] = "Version {0}",

            // Playing with friends
            ["Play with friends"] = "Mit Freunden spielen",
            ["Player"] = "Spieler",
            ["Up to four phones on the same Wi-Fi."] = "Bis zu vier Handys im selben WLAN.",
            ["Your name"] = "Dein Name",
            ["Host a game"] = "Spiel eröffnen",
            ["Games nearby"] = "Spiele in der Nähe",
            ["Searching…"] = "Suche läuft…",
            ["{0} of {1}"] = "{0} von {1}",
            ["Or enter the host's address"] = "Oder gib die Adresse des Gastgebers ein",
            ["Join"] = "Beitreten",
            ["Enter an address like 192.168.1.20. The host sees it on their screen."] =
                "Gib eine Adresse wie 192.168.1.20 ein. Sie steht auf dem Handy, das das Spiel eröffnet hat.",
            ["Connecting…"] = "Verbinde…",
            ["No answer. Check that both phones are on the same Wi-Fi."] =
                "Keine Antwort. Prüfe, ob beide Handys im selben WLAN sind.",
            ["The host closed the game."] = "Das Spiel wurde vom Gastgeber beendet.",
            ["The connection was lost."] = "Die Verbindung ist abgebrochen.",
            ["That game is full."] = "Dieses Spiel ist voll.",
            ["That game has already started."] = "Dieses Spiel hat schon begonnen.",
            ["You have different versions of Tumblepip. Update it on both phones."] =
                "Ihr habt verschiedene Versionen von Tumblepip. Aktualisiert es auf beiden Handys.",

            // Lobby
            ["Lobby"] = "Lobby",
            [" (you)"] = " (du)",
            ["Add a computer player"] = "Computer mitspielen lassen",
            ["Versus"] = "Versus",
            ["Co-op"] = "Koop",
            ["Start"] = "Starten",
            ["Leave"] = "Verlassen",
            ["Joining…"] = "Trete bei…",
            ["The highest score after three minutes wins."] = "Wer nach drei Minuten die meisten Punkte hat, gewinnt.",
            ["Score together until the board is full."] = "Sammelt zusammen Punkte, bis das Feld voll ist.",
            ["The host starts the game."] = "Der Gastgeber startet das Spiel.",
            ["Waiting for someone to join."] = "Es fehlt noch jemand zum Mitspielen.",
            ["Connect to Wi-Fi so that others can join."] = "Verbinde dich mit dem WLAN, damit andere beitreten können.",
            ["Others on this Wi-Fi find your game by themselves. If not, your address is {0}"] =
                "Andere in diesem WLAN finden dein Spiel von selbst. Falls nicht, ist deine Adresse {0}",

            // In the game
            [" (away)"] = " (weg)",
            ["Connection lost"] = "Verbindung verloren",
            ["Reconnecting… Your place is kept for 30 seconds."] = "Verbinde neu… Dein Platz bleibt 30 Sekunden frei.",
            ["The connection was lost. Reconnecting…"] = "Die Verbindung ist abgebrochen. Verbinde neu…",
            ["If you leave, your game is saved."] = "Wenn du gehst, wird dein Spiel gespeichert.",
            ["Level {0}"] = "Level {0}",
            ["Paused"] = "Pause",
            ["Paused by the host"] = "Der Gastgeber macht Pause",
            ["Resume"] = "Weiter",
            ["Leave the game?"] = "Spiel verlassen?",
            ["Keep playing"] = "Weiterspielen",
            ["Leave game"] = "Spiel verlassen",
            ["New best score!"] = "Neuer Rekord!",
            ["The board is full"] = "Das Feld ist voll",
            ["It's a draw"] = "Unentschieden",
            ["You win!"] = "Du gewinnst!",
            ["{0} wins"] = "{0} gewinnt",
            ["Level {0}  ·  Longest chain {1}"] = "Level {0}  ·  Längste Kette {1}",
            ["Play again"] = "Nochmal spielen",
            ["Back to lobby"] = "Zurück zur Lobby",
            ["The host can start another game."] = "Der Gastgeber kann ein neues Spiel starten.",
        };
    }
}
