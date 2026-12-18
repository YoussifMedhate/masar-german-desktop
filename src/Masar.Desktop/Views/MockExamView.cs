using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The timed mock exam: the Goethe section lengths, questions drawn from the
/// level, and speaking as practice with no score. The timer is worked out from
/// the stored start, so closing the app does not give him extra time.
/// </summary>
public static class MockExamView
{
    public static Control Build(AppCtx ctx, Level level) => new MockExamScreen(ctx, level).Build();
}

internal sealed class MockExamScreen
{
    private readonly AppCtx _ctx;
    private readonly Level _level;
    private readonly ExamPlan _plan;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly TextBlock _clock = new();
    private readonly List<Question> _questions;
    private int _questionIndex;
    private bool _finished;

    public MockExamScreen(AppCtx ctx, Level level)
    {
        _ctx = ctx;
        _level = level;
        _plan = ExamPlan.ForLevel(level.Code);
        var words = level.Lessons.SelectMany(lesson => lesson.Words).ToList();
        _questions = Questions.Build(words.Select(word => new Target(null, word)).ToList(), words, _plan.TotalQuestions, new Random(3));
        _clock.FontFamily = Fonts.Cairo;
        _clock.FontSize = 22;
        _clock.FontWeight = FontWeight.Bold;
        _clock.FlowDirection = FlowDirection.LeftToRight;
        _timer.Tick += (_, _) =>
        {
            var attempt = _ctx.Store.ExamAttempt;
            if (attempt is null) return;
            var left = attempt.Remaining(_plan, _ctx.Store.Now);
            _clock.Text = left.ToString(@"mm\:ss");
            if (left <= TimeSpan.Zero) CloseSection();
        };
    }

    private Store Store => _ctx.Store;

    public Control Build()
    {
        var attempt = Store.ExamAttempt;
        if (_finished || attempt is { IsFinished: true }) return Result();
        if (attempt is null || attempt.LevelCode != _level.Code) return Intro();
        StartTimerIfNeeded();
        return Section(attempt);
    }

    private bool _timerStarted;

    private void StartTimerIfNeeded()
    {
        if (_timerStarted) return;
        _timerStarted = true;
        _timer.Start();
    }

    private Control Intro()
    {
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("امتحان " + _level.Code + " التجريبي",
            "نفس أوقات جوته الرسمية لكل جزء. القراءة والكتابة والسمع بيتقاسوا، والكلام تدريب من غير درجة.",
            "الوقت الكلي " + (int)_plan.WrittenTime.TotalMinutes + " دقيقة"));
        foreach (var section in _plan.Sections)
        {
            stack.Children.Add(Ui.Card(Ui.Row(10,
                Ui.Ar(section.Title, 13.5, FontWeight.Bold),
                Ui.Spacer(0),
                Ui.Num(section.Minutes + " دقيقة", 12, FontWeight.Normal, palette.Muted),
                Ui.Pill(section.Scored ? section.Questions + " سؤال" : "بدون درجة", section.Scored ? Tone.Plain : Tone.Warn, dense: true)),
                padding: new Thickness(12, 10)));
        }
        stack.Children.Add(Ui.Btn("ابدأ الامتحان", () =>
        {
            Store.StartExam(_plan);
            _questionIndex = 0;
            _ctx.Nav.Refresh();
        }, expand: true));
        return Ui.PageFrom(stack);
    }

    private Control Section(ExamAttempt attempt)
    {
        var palette = Palette.Current;
        var section = _plan.Sections[Math.Clamp(attempt.SectionIndex, 0, _plan.Sections.Count - 1)];
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader(section.Title,
            section.Scored ? "الجزء " + (attempt.SectionIndex + 1) + " من " + _plan.Sections.Count : "تدريب كلام، مش متسجل بدرجة",
            _level.Code + " · امتحان تجريبي"));

        var clockCard = Ui.Card(Ui.Row(10,
            Ui.Ar("الوقت الباقي", 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            _clock), alt: true);
        stack.Children.Add(clockCard);
        _clock.Text = attempt.Remaining(_plan, Store.Now).ToString(@"mm\:ss");

        if (!section.Scored)
        {
            foreach (var task in _plan.SpeakingTasks)
                stack.Children.Add(Ui.Card(Ui.Ar("• " + task, 13)));
            stack.Children.Add(Ui.Ar(Passport.SpeakingWhy, 11.5, null, palette.Muted));
            stack.Children.Add(Ui.Btn("خلصت الجزء ده", CloseSection, expand: true));
            return Ui.PageFrom(stack);
        }

        var offset = _plan.Sections.Take(attempt.SectionIndex).Sum(part => part.Questions);
        if (_questionIndex >= section.Questions)
        {
            stack.Children.Add(Ui.Card(Ui.Ar("خلصت أسئلة الجزء ده. سلّمه عشان تبدأ اللي بعده.", 13)));
            stack.Children.Add(Ui.Btn("سلّم الجزء", CloseSection, expand: true));
            return Ui.PageFrom(stack);
        }

        var question = _questions[Math.Min(offset + _questionIndex, _questions.Count - 1)];
        stack.Children.Add(Ui.Row(10,
            Ui.Ar("سؤال " + (_questionIndex + 1) + " من " + section.Questions, 12.5, FontWeight.Bold, palette.Muted),
            Ui.Spacer(0),
            Ui.Num(attempt.Answers.Count + " إجابة", 12, FontWeight.Normal, palette.Muted)));

        var prompt = Ui.Col(10,
            Ui.Ar(section.Id == "hoeren" ? "اسمع واختار المعنى" : section.Id == "schreiben" ? "اختار الكتابة الصح" : "اختار المعنى الصح", 12.5, null, palette.Muted));
        if (section.Id == "hoeren")
            prompt.Children.Add(Ui.Btn("اسمع", () =>
            {
                if (!_ctx.Services.Say(question.Word.De)) _ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
            }, BtnKind.Ghost));
        else
            prompt.Children.Add(Ui.De(question.Word.De, 24, FontWeight.Bold));
        stack.Children.Add(Ui.Card(prompt, padding: new Thickness(16, 20)));

        var key = section.Id + ":" + _questionIndex;
        for (var i = 0; i < question.Options.Count; i++)
        {
            var option = question.Options[i];
            var chosen = attempt.Answers.TryGetValue(key, out var picked) && picked == i;
            var card = new Border
            {
                Background = new SolidColorBrush(chosen ? palette.AccentSoft : palette.Card),
                BorderBrush = new SolidColorBrush(chosen ? palette.Accent : palette.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 13),
                Child = Ui.Ar(option, 14.5, FontWeight.SemiBold),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            };
            var captured = i;
            card.PointerPressed += (_, _) =>
            {
                attempt.Answers[key] = captured;
                _questionIndex++;
                Store.SaveExam(attempt);
                _ctx.Nav.Refresh();
            };
            stack.Children.Add(card);
        }

        stack.Children.Add(Ui.Btn("سلّم الجزء بدري", CloseSection, BtnKind.Quiet, small: true));
        return Ui.PageFrom(stack);
    }

    /// <summary>Closes the current section: scores it from the answers, then moves on.</summary>
    private void CloseSection()
    {
        var attempt = Store.ExamAttempt;
        if (attempt is null) return;
        var plan = _plan;
        var section = plan.Sections[Math.Clamp(attempt.SectionIndex, 0, plan.Sections.Count - 1)];
        if (section.Scored)
        {
            var offset = plan.Sections.Take(attempt.SectionIndex).Sum(part => part.Questions);
            var right = 0;
            for (var i = 0; i < section.Questions; i++)
            {
                if (!attempt.Answers.TryGetValue(section.Id + ":" + i, out var picked)) continue;
                var question = _questions[Math.Min(offset + i, _questions.Count - 1)];
                if (picked == question.Answer) right++;
            }
            attempt.Scores[section.Id] = new[] { right, section.Questions };
        }
        attempt.SectionIndex++;
        attempt.SectionStartedAt = Store.Now;
        _questionIndex = 0;
        Store.SaveExam(attempt);
        if (attempt.IsFinished) _finished = true;
        _ctx.Nav.Refresh();
    }

    private Control Result()
    {
        var palette = Palette.Current;
        var attempt = Store.ExamAttempt;
        var stack = Ui.Col(12);
        if (attempt is null)
        {
            stack.Children.Add(Ui.Empty("مفيش امتحان", "ابدأ امتحان من صفحة المستوى."));
            return Ui.PageFrom(stack);
        }
        stack.Children.Add(Ui.PageHeader("نتيجة الامتحان",
            attempt.Passed ? "عديت الـ60% في الأجزاء اللي ليها درجة." : "أقل من 60% في الأجزاء اللي ليها درجة.",
            attempt.Right + " من " + attempt.Asked + " · " + (int)Math.Round(attempt.Share * 100) + "%"));
        stack.Children.Add(Ui.Bar(attempt.Share, 8));
        foreach (var section in _plan.ScoredSections)
        {
            if (!attempt.Scores.TryGetValue(section.Id, out var score)) continue;
            stack.Children.Add(Ui.Ar(section.Title + ": " + score[0] + " من " + score[1], 13, FontWeight.SemiBold));
        }
        stack.Children.Add(Ui.Card(Ui.Col(4,
            Ui.Ar("الكلام: " + Passport.SpeakingWhy, 11.5, null, palette.Muted),
            Ui.Ar("النتيجة دي محفوظة في جواز التقدم، وتقدر تعيد الامتحان في أي وقت.", 11.5, null, palette.Muted))));
        stack.Children.Add(Ui.Btn("خلصت", () =>
        {
            Store.ClearExam();
            _ctx.Nav.Back();
        }, expand: true));
        return Ui.PageFrom(stack);
    }
}
