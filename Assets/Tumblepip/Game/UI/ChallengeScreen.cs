using Tumblepip.Session;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>Enter the code of a friend to play with the same dice.</summary>
    internal sealed class ChallengeScreen : Screen
    {
        private readonly App _app;
        private readonly TextField _code;
        private readonly Label _found = Ui.Text("", "muted centre");
        private readonly Button _start;
        private Challenge? _challenge;

        public ChallengeScreen(App app)
        {
            _app = app;
            // Long enough for a whole message.
            _code = new TextField(Tr("Code")) { name = "code", maxLength = 500 };
            _code.AddToClassList("field");
            _code.RegisterValueChangedCallback(e => Read(e.newValue));
            _start = Ui.Button("start", Tr("Start"), () =>
            {
                if (_challenge is Challenge challenge) app.PlayChallenge(challenge);
            }, "primary");
            _start.SetEnabled(false);
            Add(Ui.Box("column sheet",
                Page(
                    Ui.Text(Tr("Challenge"), "heading"),
                    Ui.Text(Tr("Enter the code from a friend. You start with the same dice and try to beat their score, wherever you both are."), "muted"),
                    _code,
                    Ui.Button("paste", Tr("Paste"), () => _code.value = GUIUtility.systemCopyBuffer),
                    _found,
                    _start,
                    Ui.Box("card", Ui.Text(Tr("Challenge your friends"), "card-title"),
                        Ui.Text(Tr("Finish a game of Endless, Countdown or Orders. Then you can send your dice and your score.")))),
                Ui.Button("back", Tr("Back"), Back)));
        }

        public override void Back() => _app.ShowTogether();

        private void Read(string text)
        {
            _challenge = Challenge.TryFind(text, out var found) ? found : (Challenge?)null;
            _start.SetEnabled(_challenge != null);
            _found.EnableInClassList("warning", _challenge == null);
            _found.text = _challenge is Challenge c ? ModesScreen.NameOf(c.Mode) + "  ·  " + Tr("{0} points to beat", c.Score)
                : text.Trim().Length < 9 ? ""
                : Tr("That code isn't right. Maybe a letter is wrong, or it comes from another version.");
        }
    }
}
