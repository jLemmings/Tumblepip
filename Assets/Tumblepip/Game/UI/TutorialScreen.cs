using Tumblepip.Session;
using Tumblepip.View;
using UnityEngine;
using UnityEngine.UIElements;
using static Tumblepip.UI.Words;

namespace Tumblepip.UI
{
    /// <summary>The board with an explanation above it.</summary>
    internal sealed class TutorialScreen : BoardScreen
    {
        private readonly App _app;
        private readonly TutorialSession _session;
        private readonly Steps _steps = new Steps(TutorialSession.Lessons);
        private readonly VisualElement _lesson;
        private readonly Label _title = Ui.Text(Tr("Well done!"), "card-title");
        private readonly Label _text = Ui.Text("");
        private readonly VisualElement _panel = Ui.Box("overlay");
        private string _shown;
        private int _missed;

        public TutorialScreen(App app, TutorialSession session) : base(app)
        {
            _app = app;
            _session = session;
            _lesson = Ui.Box("card lesson",
                Ui.Box("row steps", _steps, Ui.Box("grow")),
                _title,
                _text,
                Ui.Box("row",
                    Ui.Button("restart", Tr("Again"), session.Restart, "small left"),
                    Ui.Button("skip", Tr("Skip"), app.FinishTutorial, "small")));
            Add(Ui.Box("play safe",
                _lesson,
                Stage,
                PadArea));
            _panel.Add(Ui.Box("dialog",
                Ui.Box("row centred", new Mark(true, 48)),
                Ui.Text(Tr("You know the rules!"), "heading"),
                Ui.Text(Tr("In a real game, new dice keep coming. Don't let the board fill up."), "muted centre"),
                Ui.Text(Tr("There are other controls in the settings."), "muted centre"),
                Ui.Button("finish", Tr("Play"), app.FinishTutorial, "primary")));
            Add(_panel);
        }

        public override void Back() => _app.LeaveSession("");

        public override void Refresh()
        {
            RefreshControls(_session);
            if (_session.Missed > _missed) Popup(Tr("Too late. Try again!"), Palette.Bad, StagePoint(0.12f), false);
            _missed = _session.Missed;

            var isRight = _session.IsReached;
            var shown = $"{_session.Lesson} {isRight} {_session.Phase}";
            if (shown == _shown) return;
            _shown = shown;
            var isOver = _session.Phase == SessionPhase.Over;
            Ui.Show(_panel, isOver);
            _panel.pickingMode = isOver ? PickingMode.Position : PickingMode.Ignore;
            if (isRight && !isOver) Celebrate(Tr("Correct!"));
            _steps.Done = _session.Lesson + (isRight ? 1 : 0);
            _lesson.EnableInClassList("lesson-right", isRight);
            Ui.Show(_title, isRight);
            _text.text = isRight ? ReasonFor(_session.Lesson) : TaskOf(_session.Lesson);
        }

        private string TaskOf(int lesson) => lesson switch
        {
            0 => ControlStyles.HowTo(_app.Saved.Controls) + " " + Tr("Pip rolls the die along. Roll it three times and watch the number on top."),
            1 => Tr("Two 2s that touch start to sink. Roll to the right, next to the other 2. It takes three 3s, four 4s and so on."),
            2 => Tr("The 3s are sinking. Roll another 3 against them, to the right, before they are gone. That is a chain, and it's worth more."),
            3 => Tr("A 1 is special. Roll it to the right, next to the sinking dice, and all other 1s on the board sink."),
            _ => Tr("Pip can also stand on the floor and push dice. Push the 2 to the right, next to the other one."),
        };

        private static string ReasonFor(int lesson) => lesson switch
        {
            0 => Tr("With every roll, another number comes up."),
            1 => Tr("Two 2s touch, so both sink."),
            2 => Tr("The 3 sinks with the others. That's a chain!"),
            3 => Tr("All the other 1s are sinking too."),
            _ => Tr("Pushed together, the two 2s sink."),
        };
    }
}
