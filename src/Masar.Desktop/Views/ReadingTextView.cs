using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>One graded text: the text itself, then its questions, then the score.</summary>
public static class ReadingTextView
{
    public static Control Build(AppCtx ctx, ReadingText text) =>
        ctx.Cached("reading:" + text.Id, () => new ReadingScreen(ctx, text)).Build();
}

internal sealed class ReadingScreen
{
    private readonly AppCtx _ctx;
    private readonly ReadingText _text;
    private readonly Dictionary<int, int> _answers = new();
    private int _index;
    private bool _finished;

    public ReadingScreen(AppCtx ctx, ReadingText text)
    {
        _ctx = ctx;
        _text = text;
    }

    public Control Build()
    {
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader(_text.Title,
            _text.KindLabel + " · " + _text.LevelCode,
            _text.TitleDe));

        var body = Ui.Col(8);
        foreach (var line in _text.Lines) body.Children.Add(Ui.De(line, 13.5));
        if (_text.IsListening)
            body.Children.Add(Ui.Btn("اسمع النص", () =>
            {
                if (!_ctx.Services.Say(_text.TextBody)) _ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
            }, BtnKind.Ghost));
        stack.Children.Add(Ui.Card(body));

        if (_finished) return Score(stack);

        var question = _text.Questions[_index];
        stack.Children.Add(Ui.SectionHead("سؤال " + (_index + 1) + " من " + _text.Questions.Count, question.Question));
        for (var i = 0; i < question.Options.Count; i++)
        {
            var picked = _answers.TryGetValue(_index, out var chosen) && chosen == i;
            var isAnswer = i == question.Answer;
            var state = !_answers.ContainsKey(_index) ? 0 : isAnswer ? 1 : picked ? 2 : 0;
            var card = new Border
            {
                Background = new SolidColorBrush(state == 1 ? palette.DoneBg : palette.Card),
                BorderBrush = new SolidColorBrush(state == 1 ? palette.Accent : state == 2 ? palette.Danger : palette.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12),
                Child = Ui.Ar(question.Options[i], 13.5, FontWeight.SemiBold, state == 2 ? palette.Danger : palette.Ink),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            };
            var captured = i;
            card.PointerPressed += (_, _) =>
            {
                if (_answers.ContainsKey(_index)) return;
                _answers[_index] = captured;
                _ctx.Nav.Refresh();
            };
            stack.Children.Add(card);
        }

        if (_answers.ContainsKey(_index))
        {
            stack.Children.Add(Ui.Card(Ui.Col(4,
                Ui.Ar(_answers[_index] == question.Answer ? "صح" : "غلط — الصح: " + question.Options[question.Answer],
                    13, FontWeight.Bold, _answers[_index] == question.Answer ? palette.DoneFg : palette.Warn),
                Ui.Ar(question.Why, 12, null, palette.Muted)),
                background: _answers[_index] == question.Answer ? palette.DoneBg : palette.WarnSoft));
            stack.Children.Add(Ui.Btn(_index + 1 >= _text.Questions.Count ? "شوف النتيجة" : "السؤال اللي بعده", Next, expand: true));
        }

        return Ui.PageFrom(stack);
    }

    private void Next()
    {
        if (_index + 1 >= _text.Questions.Count)
        {
            _finished = true;
            var right = _text.Questions.Where((question, i) => _answers.TryGetValue(i, out var picked) && picked == question.Answer).Count();
            _ctx.Store.RecordReading(_text.Id, right, _text.Questions.Count);
        }
        else
        {
            _index++;
        }
        _ctx.Nav.Refresh();
    }

    private Control Score(StackPanel stack)
    {
        var palette = Palette.Current;
        var right = _text.Questions.Where((question, i) => _answers.TryGetValue(i, out var picked) && picked == question.Answer).Count();
        var total = _text.Questions.Count;
        var passed = total > 0 && right / (double)total >= ReadingResult.PassMark;
        stack.Children.Add(Ui.PageHeader(passed ? "نجحت" : "لسه",
            passed ? "عديت الـ60% على النص ده." : "أقل من 60% — تقدر تعيده في أي وقت.",
            right + " من " + total));
        stack.Children.Add(Ui.Bar(total == 0 ? 0 : right / (double)total, 8));
        stack.Children.Add(Ui.Card(Ui.Ar(ReadingCopy.PassRule, 11.5, null, palette.Muted)));
        for (var i = 0; i < _text.Questions.Count; i++)
        {
            var question = _text.Questions[i];
            var ok = _answers.TryGetValue(i, out var picked) && picked == question.Answer;
            stack.Children.Add(Ui.Card(Ui.Col(3,
                Ui.Ar((ok ? "صح · " : "غلط · ") + question.Question, 12.5, FontWeight.SemiBold, ok ? palette.DoneFg : palette.Warn),
                Ui.Ar(question.Why, 11.5, null, palette.Muted)),
                padding: new Thickness(12, 10)));
        }
        stack.Children.Add(Ui.Btn("خلصت", () => _ctx.Nav.Back(), expand: true));
        return Ui.PageFrom(stack);
    }
}
