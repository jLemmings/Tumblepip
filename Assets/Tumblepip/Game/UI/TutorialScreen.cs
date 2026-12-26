using Tumblepip.Session;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>The board with an explanation above it.</summary>
    internal sealed class TutorialScreen : BoardScreen
    {
        private readonly App _app;
        private readonly TutorialSession _session;
        private readonly Label _number = Ui.Text("", "muted");
        private readonly Label _text = Ui.Text("");
        private readonly VisualElement _panel = Ui.Box("overlay");
        private string _shown;

        public TutorialScreen(App app, TutorialSession session) : base(app)
        {
            _app = app;
            _session = session;
            Add(Ui.Box("play safe",
                Ui.Box("card lesson",
                    _number,
                    _text,
                    Ui.Box("row",
                        Ui.Button("restart", Tr("Again"), session.Restart, "small left"),
                        Ui.Button("skip", Tr("Skip"), app.FinishTutorial, "small"))),
                Stage,
                Ui.Box("pad-area", Pad)));
            _panel.Add(Ui.Box("dialog",
                Ui.Text(Tr("You know the rules!"), "heading"),
                Ui.Text(Tr("In a real game, new dice keep coming. Don't let the board fill up."), "muted centre"),
                Ui.Button("finish", Tr("Play"), app.FinishTutorial, "primary")));
            Add(_panel);
        }

        public override void Back() => _app.LeaveSession("");

        public override void Refresh()
        {
            var shown = $"{_session.Lesson} {_session.IsReached} {_session.Phase}";
            if (shown == _shown) return;
            _shown = shown;
            var isOver = _session.Phase == SessionPhase.Over;
            Ui.Show(_panel, isOver);
            _panel.pickingMode = isOver ? PickingMode.Position : PickingMode.Ignore;
            _number.text = _session.IsReached ? Tr("Well done!")
                : Tr("{0} of {1}", _session.Lesson + 1, TutorialSession.Lessons);
            _text.text = _session.Lesson switch
            {
                0 => Tr("Swipe or use the arrows. Pip rolls the die along. Roll it three times and watch the number on top."),
                1 => Tr("Two 2s that touch start to sink. Roll to the right, next to the other 2. It takes three 3s, four 4s and so on."),
                2 => Tr("The 3s are sinking. Roll another 3 against them, to the right, before they are gone. That is a chain, and it's worth more."),
                3 => Tr("A 1 is special. Roll it to the right, next to the sinking dice, and all other 1s on the board sink."),
                _ => Tr("Pip can also stand on the floor and push dice. Push the 2 to the right, next to the other one."),
            };
        }
    }
}
