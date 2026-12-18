using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// Production practice: he types, orders and fills in German instead of only
/// recognising it. Every answer feeds the same review schedule the recall check
/// uses, and the grammar rule the item tests gets the answer too.
/// </summary>
public static class PracticeView
{
    public static Control Build(AppCtx ctx, Lesson lesson) => new PracticeScreen(ctx, lesson).Build();
}

internal sealed class PracticeScreen
{
    private readonly AppCtx _ctx;
    private readonly Lesson _lesson;
    private readonly List<Exercise> _exercises;
    private readonly TextBox _typed = Ui.Field("اكتب إجابتك بالألماني");
    private readonly List<string> _ordered = new();
    private int _index;
    private bool? _correct;
    private bool _finished;
    private int _right;

    public PracticeScreen(AppCtx ctx, Lesson lesson)
    {
        _ctx = ctx;
        _lesson = lesson;
        _exercises = Practice.Build(lesson, new Random());
    }

    public Control Build()
    {
        var palette = Palette.Current;
        if (_exercises.Count == 0)
            return Ui.Page(Ui.PageHeader("تمرين الإنتاج"), Ui.Empty("مفيش تمرين هنا", "الدرس ده مفيهوش كلمات كفاية لتمرين إنتاج."));

        if (_finished)
        {
            var stack = Ui.Col(12);
            stack.Children.Add(Ui.PageHeader("خلصت تمرين الإنتاج",
                "اللي غلطت فيه رجع لأول الجدول، واللي صح طلع مرحلة.",
                _right + " من " + _exercises.Count + " صح"));
            stack.Children.Add(Ui.Bar(_right / (double)_exercises.Count, 8));
            stack.Children.Add(Ui.Btn("خلصت — ارجع للدرس", () => { _ctx.Nav.Back(); }, expand: true));
            return Ui.PageFrom(stack);
        }

        var exercise = _exercises[_index];
        var page = Ui.Col(12);
        page.Children.Add(Ui.Row(10,
            Ui.Ar("تمرين " + (_index + 1) + " من " + _exercises.Count, 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            Ui.Num(_right + " صح", 12, FontWeight.Bold, palette.Accent)));
        page.Children.Add(Ui.Bar((_index + (_correct is null ? 0 : 1)) / (double)_exercises.Count, 6));

        var prompt = Ui.Col(10,
            Ui.Ar(ExerciseKindText.Instruction(exercise.Kind), 12.5, null, palette.Muted));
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
                chosen.Children.Add(Ui.Btn(word, _correct is null ? () => { _ordered.Remove(captured); Rebuild(); } : null, BtnKind.Ghost, small: true));
            }
            page.Children.Add(Ui.Card(chosen));
            var tiles = Ui.Col(6);
            var row = Ui.Row(6);
            foreach (var tile in exercise.Tiles.Where(tile => !_ordered.Contains(tile) || exercise.Tiles.Count(t => t == tile) > _ordered.Count(t => t == tile)))
            {
                var captured = tile;
                var chip = Ui.Btn(tile, _correct is null ? () => { _ordered.Add(captured); Rebuild(); } : null, BtnKind.Quiet, small: true);
                row.Children.Add(chip);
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

    private void Rebuild() => _ctx.Nav.Refresh();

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
        Rebuild();
    }

    private void Next()
    {
        var exercise = _exercises[_index];
        var store = _ctx.Store;
        store.Review(exercise.Word, _correct ?? false);
        store.BumpSkill(exercise.Kind == ExerciseKind.Dictation ? "listening" : "production");
        var rule = Grammar.RuleOf(exercise);
        if (rule is not null) store.AnswerRule(rule, _correct ?? false);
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
        Rebuild();
    }
}
