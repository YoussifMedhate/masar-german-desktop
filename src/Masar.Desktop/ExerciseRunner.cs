using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop;

/// <summary>
/// Runs production exercises one at a time: type it, choose it, or put the
/// sentence in order. Every answer goes through the same store call the review
/// session uses, and the grammar rule the item tests is scheduled from it.
/// </summary>
public sealed class ExerciseRunner : UserControl
{
    private readonly AppCtx _ctx;
    private readonly IReadOnlyList<Exercise> _exercises;
    private readonly string _title;
    private readonly string _doneLabel;
    private readonly bool _scheduleRules;
    private readonly TextBox _typed = Ui.Field("اكتب إجابتك بالألماني");
    private readonly List<string> _ordered = new();
    private int _index;
    private bool? _correct;
    private bool _finished;
    private int _right;

    public ExerciseRunner(AppCtx ctx, string title, IReadOnlyList<Exercise> exercises, string doneLabel, bool scheduleRules = true)
    {
        _ctx = ctx;
        _title = title;
        _exercises = exercises;
        _doneLabel = doneLabel;
        _scheduleRules = scheduleRules;
        Render();
    }

    /// <summary>Where the session is, for the tests.</summary>
    public int Index => _index;

    private void Render() => Content = Build();

    private Control Build()
    {
        var palette = Palette.Current;
        if (_exercises.Count == 0)
            return Ui.Page(Ui.PageHeader(_title), Ui.Empty("مفيش تمرين هنا", "مفيش كلمات كفاية لتمرين إنتاج في الحتة دي."));

        if (_finished)
        {
            var stack = Ui.Col(12);
            stack.Children.Add(Ui.PageHeader("خلصت التمرين",
                "اللي غلطت فيه رجع لأول الجدول، واللي صح طلع مرحلة.",
                _right + " من " + _exercises.Count + " صح"));
            stack.Children.Add(Ui.Bar(_right / (double)_exercises.Count, 8));
            stack.Children.Add(Ui.Btn(_doneLabel, () => _ctx.Nav.Back(), expand: true));
            return Ui.PageFrom(stack);
        }

        var exercise = _exercises[_index];
        var page = Ui.Col(12);
        page.Children.Add(Ui.Row(10,
            Ui.Ar("تمرين " + (_index + 1) + " من " + _exercises.Count, 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            Ui.Num(_right + " صح", 12, FontWeight.Bold, palette.Accent)));
        page.Children.Add(Ui.Bar((_index + (_correct is null ? 0 : 1)) / (double)_exercises.Count, 6));

        var prompt = Ui.Col(10, Ui.Ar(ExerciseKindText.Instruction(exercise.Kind), 12.5, null, palette.Muted));
        if (exercise.Prompt is not null)
            prompt.Children.Add(exercise.PromptIsGerman
                ? Ui.De(exercise.Prompt, 17, FontWeight.Bold)
                : Ui.Ar(exercise.Prompt, 22, FontWeight.Bold, null, TextWrapping.Wrap, TextAlignment.Center));
        if (exercise.Kind == ExerciseKind.Dictation)
            prompt.Children.Add(Ui.Btn("اسمع تاني", () =>
            {
                if (!_ctx.Services.Say(exercise.Spoken ?? string.Empty)) _ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
            }, BtnKind.Ghost, small: true));
        page.Children.Add(Ui.Card(prompt, padding: new Thickness(16, 20)));

        if (exercise.IsChoice)
        {
            foreach (var option in exercise.Options)
            {
                var state = _correct is null ? 0
                    : Answers.Match(option, exercise.Answer) ? 1
                    : Answers.Match(option, _typed.Text ?? string.Empty) ? 2 : 0;
                var card = OptionTile(option, state);
                var captured = option;
                card.PointerPressed += (_, _) =>
                {
                    if (_correct is not null) return;
                    _typed.Text = captured;
                    Check();
                };
                page.Children.Add(card);
            }
        }
        else if (exercise.IsOrdering)
        {
            var chosen = Ui.Row(6);
            if (_ordered.Count == 0) chosen.Children.Add(Ui.Ar("دوس الكلمات بالترتيب", 12, null, palette.Faint));
            foreach (var word in _ordered.ToList())
            {
                var captured = word;
                chosen.Children.Add(Ui.Btn(word, _correct is null ? () => { _ordered.Remove(captured); Render(); } : null, BtnKind.Ghost, small: true));
            }
            page.Children.Add(Ui.Card(chosen));

            var tiles = Ui.Col(6);
            var row = Ui.Row(6);
            var used = new Dictionary<string, int>();
            foreach (var tile in _ordered) used[tile] = (used.TryGetValue(tile, out var n) ? n : 0) + 1;
            var seen = new Dictionary<string, int>();
            foreach (var tile in exercise.Tiles)
            {
                seen[tile] = (seen.TryGetValue(tile, out var n) ? n : 0) + 1;
                if (used.TryGetValue(tile, out var taken) && seen[tile] <= taken) continue;
                var captured = tile;
                row.Children.Add(Ui.Btn(tile, _correct is null ? () => { _ordered.Add(captured); Render(); } : null, BtnKind.Quiet, small: true));
                if (row.Children.Count == 4)
                {
                    tiles.Children.Add(row);
                    row = Ui.Row(6);
                }
            }
            if (row.Children.Count > 0) tiles.Children.Add(row);
            page.Children.Add(tiles);
        }
        else
        {
            page.Children.Add(_typed);
        }

        if (_correct is null)
        {
            page.Children.Add(Ui.Btn("تحقق", Check, expand: true));
        }
        else
        {
            page.Children.Add(Feedback(exercise, _correct.Value));
            page.Children.Add(Ui.Btn(_index + 1 >= _exercises.Count ? "شوف النتيجة" : "التالي", Next, expand: true));
        }

        return Ui.PageFrom(page);
    }

    private Border OptionTile(string label, int state)
    {
        var palette = Palette.Current;
        var background = palette.Card;
        var border = palette.Border;
        var foreground = palette.Ink;
        if (state == 1)
        {
            background = palette.DoneBg;
            border = palette.Accent;
            foreground = palette.DoneFg;
        }
        else if (state == 2)
        {
            border = palette.Danger;
            foreground = palette.Danger;
        }
        return new Border
        {
            Background = new SolidColorBrush(background),
            BorderBrush = new SolidColorBrush(border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 13),
            Child = Ui.De(label, 14.5, FontWeight.SemiBold, foreground),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
        };
    }

    private Control Feedback(Exercise exercise, bool right)
    {
        var palette = Palette.Current;
        var stack = Ui.Col(4, Ui.Ar(right ? "صح" : "غلط — الصح: " + exercise.Answer, 13.5, FontWeight.Bold, right ? palette.DoneFg : palette.Warn));
        if (!string.IsNullOrEmpty(exercise.Word.Example))
        {
            stack.Children.Add(Ui.De(exercise.Word.Example, 12.5, null, palette.Ink));
            if (!string.IsNullOrEmpty(exercise.Word.ExampleAr)) stack.Children.Add(Ui.Ar(exercise.Word.ExampleAr, 11.5, null, palette.Muted));
        }
        return Ui.Card(stack, background: right ? palette.DoneBg : palette.WarnSoft);
    }

    private void Check()
    {
        if (_correct is not null) return;
        var exercise = _exercises[_index];
        var answer = exercise.IsOrdering ? string.Join(" ", _ordered) : _typed.Text ?? string.Empty;
        _correct = Answers.Match(answer, exercise.Answer);
        if (_correct.Value) _right++;
        Render();
    }

    private void Next()
    {
        var exercise = _exercises[_index];
        var store = _ctx.Store;
        store.Review(exercise.Word, _correct ?? false);
        store.BumpSkill(exercise.Kind == ExerciseKind.Dictation ? "listening" : "production");
        if (_scheduleRules)
        {
            var rule = Grammar.RuleOf(exercise);
            if (rule is not null) store.AnswerRule(rule, _correct ?? false);
        }
        if (_index + 1 >= _exercises.Count)
        {
            _finished = true;
        }
        else
        {
            _index++;
            _correct = null;
            _ordered.Clear();
            _typed.Text = string.Empty;
        }
        Render();
    }
}
