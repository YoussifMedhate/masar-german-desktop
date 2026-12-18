using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The speaking and writing task of a lesson. Speaking is practice with no
/// score: a prompt, a timer, and his own ear. Writing keeps three sentences and
/// records that he wrote them.
/// </summary>
public static class LessonTasksView
{
    public static Control Build(AppCtx ctx, Lesson lesson) =>
        ctx.Cached("tasks:" + lesson.Id, () => new TasksScreen(ctx, lesson)).Build();
}

internal sealed class TasksScreen
{
    private readonly AppCtx _ctx;
    private readonly Lesson _lesson;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly TextBlock _clock = new();
    private readonly Button _start;
    private int _secondsLeft = 30;
    private bool _running;

    public TasksScreen(AppCtx ctx, Lesson lesson)
    {
        _ctx = ctx;
        _lesson = lesson;
        _clock.FontFamily = Fonts.Cairo;
        _clock.FontSize = 34;
        _clock.FontWeight = FontWeight.Bold;
        _clock.HorizontalAlignment = HorizontalAlignment.Center;
        _clock.Foreground = new SolidColorBrush(Palette.Current.Accent);
        _clock.Text = "00:30";
        _start = Ui.Btn("ابدأ 30 ثانية", ToggleTimer, expand: true);
        _timer.Tick += (_, _) =>
        {
            _secondsLeft--;
            _clock.Text = "00:" + Math.Max(_secondsLeft, 0).ToString("00");
            if (_secondsLeft > 0) return;
            _timer.Stop();
            _running = false;
            _start.Content = new TextBlock { Text = "خلص الوقت — اسأل نفسك: قلت كل حاجة؟", FontFamily = Fonts.Cairo, FontSize = 12.5 };
            _ctx.Store.BumpSkill("speaking");
            _ctx.Toast("خلصت مهمة الكلام. اتسجلت في مهاراتك.");
        };
    }

    private void ToggleTimer()
    {
        if (_running)
        {
            _timer.Stop();
            _running = false;
            _start.Content = new TextBlock { Text = "كمّل", FontFamily = Fonts.Cairo, FontSize = 14 };
            return;
        }
        _running = true;
        _timer.Start();
        _start.Content = new TextBlock { Text = "وقّف", FontFamily = Fonts.Cairo, FontSize = 14 };
    }

    public Control Build()
    {
        var palette = Palette.Current;
        var store = _ctx.Store;
        var words = _lesson.Words.Take(3).ToList();
        var prompts = words.Count > 0
            ? words.Select(word => "اتكلم جملتين عن «" + word.Ar + "» (" + word.De + ").").ToList()
            : new List<string> { "عرّف نفسك في 30 ثانية." };

        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("مهمة الكلام والكتابة",
            "مفيش تصحيح آلي هنا: الكلام بتسمعه بنفسك، والكتابة بتتحفظ في ملاحظاتك.",
            "الدرس " + _lesson.Number + " · " + _lesson.Title));

        var speaking = Ui.Col(10,
            Ui.SectionHead("كلام · 30 ثانية", "من غير درجة: التقييم الذاتي مش قياس"),
            Ui.Card(Ui.Col(6, prompts.Select(prompt => (Control)Ui.Ar("• " + prompt, 13)).ToArray())),
            _clock,
            _start);
        stack.Children.Add(speaking);

        var writing = Ui.Field("اكتب 3 جمل بالألماني عن الدرس.", store.Note(_lesson.Id + "|writing"), multiline: true);
        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("كتابة · 3 جمل", "بتتحفظ مع ملاحظاتك، وبتتحسب في مهارة الكتابة"),
            writing,
            Ui.Btn("احفظ الجمل", () =>
            {
                store.SetNote(_lesson.Id + "|writing", writing.Text ?? string.Empty);
                store.BumpSkill("writing");
                _ctx.Toast("اتحفظت. اتسجلت في مهارة الكتابة.");
            }, BtnKind.Ghost))));

        var wordsCard = Ui.Col(6, Ui.SectionHead("كلمات تساعدك"));
        foreach (var word in words) wordsCard.Children.Add(Ui.Row(8, Ui.De(word.De, 13, FontWeight.Bold), Ui.Ar(word.Ar, 12, null, palette.Muted)));
        stack.Children.Add(Ui.Card(wordsCard));

        return Ui.PageFrom(stack);
    }
}
