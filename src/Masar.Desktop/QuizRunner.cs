using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop;

/// <summary>
/// The recall check, the review session and the level check all ask the same
/// way: one question at a time, four choices, the right answer shown with the
/// example that uses it, and a summary of what was missed at the end.
/// </summary>
public sealed class QuizRunner : UserControl
{
    private readonly IReadOnlyList<Question> _questions;
    private readonly Action<List<Question>, List<Question>> _onDone;
    private readonly string _doneLabel;
    private readonly Func<List<Question>, List<Question>, Control?>? _summaryExtra;
    private readonly Action? _onBack;
    private readonly List<Question> _right = new();
    private readonly List<Question> _missed = new();
    private int _index;
    private int? _picked;
    private bool _finished;

    public QuizRunner(
        IReadOnlyList<Question> questions,
        Action<List<Question>, List<Question>> onDone,
        string doneLabel,
        Func<List<Question>, List<Question>, Control?>? summaryExtra = null,
        Action? onBack = null)
    {
        _questions = questions;
        _onDone = onDone;
        _doneLabel = doneLabel;
        _summaryExtra = summaryExtra;
        _onBack = onBack;
        Render();
    }

    private void Render() => Content = _questions.Count == 0 ? EmptyPage() : _finished ? Summary() : QuestionPage();

    private Control EmptyPage() => Ui.Page(
        Ui.PageHeader("مفيش أسئلة هنا"),
        Ui.Empty("مفيش أسئلة هنا", "ارجع للدروس، والكلمات اللي هتحفظها هي اللي هتتسأل عليها."));

    private Control QuestionPage()
    {
        var palette = Palette.Current;
        var question = _questions[_index];
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.Row(10,
            Ui.Ar("سؤال " + (_index + 1) + " من " + _questions.Count, 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            Ui.Num(_right.Count + " صح", 12, FontWeight.Bold, palette.Accent)));
        stack.Children.Add(Ui.Bar((_index + (_picked is null ? 0 : 1)) / (double)_questions.Count, 6));

        var prompt = Ui.Col(10,
            Ui.Ar(question.GermanFirst ? "إيه معنى الكلمة دي؟" : "إيه الكلمة الألمانية اللي معناها كده؟", 12.5, null, palette.Muted),
            question.GermanFirst
                ? Ui.De(question.Prompt, 26, FontWeight.Bold)
                : Ui.Ar(question.Prompt, 22, FontWeight.Bold, null, TextWrapping.Wrap, TextAlignment.Center));
        stack.Children.Add(Ui.Card(prompt, padding: new Thickness(16, 22)));

        for (var i = 0; i < question.Options.Count; i++)
        {
            var state = _picked is null ? 0 : i == question.Answer ? 1 : i == _picked ? 2 : 0;
            stack.Children.Add(Option(question.Options[i], question.OptionsGerman, state, i));
        }

        if (_picked is not null)
        {
            stack.Children.Add(Feedback(question, _picked == question.Answer));
            stack.Children.Add(Ui.Btn(_index + 1 >= _questions.Count ? "شوف النتيجة" : "التالي", Next, expand: true));
        }

        return Ui.PageFrom(stack);
    }

    private Control Option(string label, bool german, int state, int index)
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
            background = palette.Card;
            border = palette.Danger;
            foreground = palette.Danger;
        }

        var text = german ? Ui.De(label, 14.5, FontWeight.SemiBold, foreground) : Ui.Ar(label, 14.5, FontWeight.SemiBold, foreground);
        var card = new Border
        {
            Background = new SolidColorBrush(background),
            BorderBrush = new SolidColorBrush(border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 13),
            Child = text,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
        };
        card.PointerPressed += (_, _) => Pick(index);
        return card;
    }

    private Control Feedback(Question question, bool right)
    {
        var palette = Palette.Current;
        var word = question.Word;
        var stack = Ui.Col(4,
            Ui.Ar(right ? "صح" : "غلط — الصح: " + question.Correct, 13.5, FontWeight.Bold, right ? palette.DoneFg : palette.Warn));
        if (!string.IsNullOrEmpty(word.Example))
        {
            stack.Children.Add(Ui.De(word.Example, 12.5, null, palette.Ink));
            if (!string.IsNullOrEmpty(word.ExampleAr)) stack.Children.Add(Ui.Ar(word.ExampleAr, 11.5, null, palette.Muted));
        }
        return Ui.Card(stack, background: right ? palette.DoneBg : palette.WarnSoft);
    }

    private void Pick(int index)
    {
        if (_picked is not null) return;
        _picked = index;
        if (index == _questions[_index].Answer) _right.Add(_questions[_index]);
        else _missed.Add(_questions[_index]);
        Render();
    }

    private void Next()
    {
        if (_index + 1 >= _questions.Count)
        {
            _finished = true;
            Render();
            return;
        }
        _index++;
        _picked = null;
        Render();
    }

    private Control Summary()
    {
        var palette = Palette.Current;
        var total = _questions.Count;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader(
            "خلصت الاختبار",
            _right.Count == total
                ? "كله صح. الكلمات دي هترجعلك بعد يوم."
                : "اللي غلطت فيه هيرجعلك قريب، مش بعد يوم.",
            _right.Count + " من " + total + " صح"));
        stack.Children.Add(Ui.Bar(total == 0 ? 0 : _right.Count / (double)total, 8));

        if (_missed.Count > 0)
        {
            stack.Children.Add(Ui.SectionHead("الكلمات اللي محتاجة مراجعة",
                Text.Counted(_missed.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")));
            foreach (var question in _missed)
            {
                var word = question.Word;
                var body = Ui.Col(2,
                    Ui.Row(10, Ui.De(word.De, 14, FontWeight.Bold), Ui.Ar(word.Ar, 12.5, null, palette.Muted)),
                    Ui.Ipa(word.Ipa));
                stack.Children.Add(Ui.Card(body, padding: new Thickness(12, 10)));
            }
        }

        var extra = _summaryExtra?.Invoke(_right, _missed);
        if (extra is not null) stack.Children.Add(extra);

        stack.Children.Add(Ui.Btn(_doneLabel, () => _onDone(_right, _missed), expand: true));
        return Ui.PageFrom(stack);
    }
}
