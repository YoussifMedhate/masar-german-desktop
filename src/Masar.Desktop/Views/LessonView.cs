using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// One lesson: the pages of the printed book, the videos with their watched
/// marks, the grammar notes in Arabic, the words, his own note, and the recall
/// check that closes it.
/// </summary>
public static class LessonView
{
    public static Control Build(AppCtx ctx, Lesson lesson) =>
        ctx.Cached("lesson:" + lesson.Id, () => new LessonScreen(ctx, lesson)).Build();
}

public sealed class LessonScreen
{
    private readonly AppCtx _ctx;
    private readonly Lesson _lesson;
    private int _session;

    public LessonScreen(AppCtx ctx, Lesson lesson)
    {
        _ctx = ctx;
        _lesson = lesson;
        _session = lesson.FirstOpenSession(ctx.Store.DoneSessions);
    }

    private Store Store => _ctx.Store;

    /// <summary>The sitting on screen. Kept on the instance, which the screen cache keeps alive.</summary>
    public int Session
    {
        get => _session;
        set => _session = Math.Clamp(value, 0, _lesson.Sessions.Count - 1);
    }

    public Control Build()
    {
        var palette = Palette.Current;
        var store = Store;
        var lesson = _lesson;
        var done = store.IsDone(lesson.Id);
        var unseen = store.NewWordsOf(lesson).Count;
        var sessions = lesson.Sessions;
        var split = sessions.Count > 1;
        var current = sessions[Math.Clamp(_session, 0, sessions.Count - 1)];
        var watched = store.WatchedCountOf(lesson);
        var sessionsDone = store.SessionsDoneOf(lesson);
        var levelCode = lesson.Id.Split('-')[0].ToUpperInvariant();
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(lesson.Title, lesson.Goal, "الدرس " + lesson.Number + " · " + lesson.Subtitle));

        if (lesson.Book is not null)
            stack.Children.Add(Ui.Clickable(
                Ui.Card(Ui.Row(10,
                    Ui.Col(1,
                        Ui.Ar("الحصة في كتاب " + levelCode + " المطبوع", 13.5, FontWeight.Bold),
                        Ui.Ar(lesson.Book.Label + " · افتحها من هنا", 11.5, null, palette.Muted)),
                    Ui.Ar("افتح", 12.5, FontWeight.Bold, palette.Accent))),
                () => _ctx.Nav.Push("كتاب " + levelCode, () => BookPagesView.Build(_ctx, levelCode, lesson.Book!))));

        if (split)
        {
            var chips = Ui.Row(8);
            foreach (var session in sessions)
            {
                var isDone = store.SessionDone(lesson.Id, session.Index);
                var index = session.Index;
                chips.Children.Add(Ui.Btn(
                    "الحصة " + (index + 1) + (isDone ? " ✓" : string.Empty),
                    () => { _session = index; _ctx.Nav.Refresh(); },
                    index == current.Index ? BtnKind.Primary : BtnKind.Ghost,
                    small: true));
            }
            stack.Children.Add(new ScrollViewer
            {
                Content = chips,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            });
            stack.Children.Add(Ui.Ar(
                "الدرس مقسوم " + (sessions.Count == 2 ? "حصتين" : sessions.Count + " حصص")
                + "، كل حصة لحد " + Lesson.SessionTarget + " دقيقة. "
                + (sessionsDone == 0 ? "لسه ما خلصتش ولا حصة." : "خلصت " + sessionsDone + " من " + sessions.Count + "."),
                11.5, null, palette.Muted));
        }

        if (current.Videos.Count > 0)
        {
            stack.Children.Add(Ui.SectionHead(
                "الفيديو",
                Text.Counted(current.Videos.Count, "فيديو واحد", "فيديوهين", "فيديوهات", "فيديو") + " · "
                + MinutesOf(current) + " من الشرح · شفت " + watched + " من " + lesson.Videos.Count));
            foreach (var video in current.Videos)
                stack.Children.Add(VideoCard(ctx: _ctx, lesson: lesson, video: video, primary: video.Id == lesson.MainVideo.Id));
        }

        if (current.Notes.Count > 0)
        {
            stack.Children.Add(Ui.SectionHead("قواعد الدرس",
                split ? "بالعربي، والألماني زي ما هو · " + current.Notes.Count + " من " + lesson.Notes.Count
                      : "بالعربي، والألماني زي ما هو"));
            foreach (var note in current.Notes)
            {
                var body = Ui.Col(5, Ui.Ar(note.Title, 14, FontWeight.Bold, palette.AccentInk));
                foreach (var line in note.Lines) body.Children.Add(Ui.Ar("• " + line, 12.8, null, palette.Ink));
                stack.Children.Add(Ui.Card(body));
            }
        }

        if (current.Words.Count > 0)
        {
            stack.Children.Add(Ui.SectionHead("كلمات الدرس",
                split ? current.Words.Count + " من " + lesson.Words.Count + " كلمة في الحصة ديه"
                : unseen == 0 ? lesson.Words.Count + " كلمة — كلهم دخلوا المراجعة"
                : lesson.Words.Count + " كلمة · " + unseen + " لسه جديدة"));
            foreach (var word in current.Words) stack.Children.Add(WordCard.Build(_ctx, word));
        }

        if (split)
        {
            var sessionDone = store.SessionDone(lesson.Id, current.Index);
            var index = current.Index;
            stack.Children.Add(Ui.Btn(
                sessionDone ? "الحصة ديه خلصت" : "خلصت الحصة ديه",
                sessionDone ? null : () =>
                {
                    store.MarkSessionDone(lesson.Id, index);
                    if (index < sessions.Count - 1) _session = index + 1;
                    _ctx.Toast(index < sessions.Count - 1
                        ? "الحصة " + (index + 1) + " خلصت. الجاية الحصة " + (index + 2) + "."
                        : "خلصت كل حصص الدرس.");
                    _ctx.Nav.Refresh();
                },
                sessionDone ? BtnKind.Ghost : BtnKind.Primary,
                expand: true));
        }

        stack.Children.Add(NotesPanel());
        stack.Children.Add(Ui.Btn("تمرين إنتاج — اكتب وسمّع",
            () => _ctx.Nav.Push("تمرين الإنتاج", () => PracticeView.Build(_ctx, lesson)), BtnKind.Ghost, expand: true));
        stack.Children.Add(Ui.Btn("مهمة الكلام والكتابة",
            () => _ctx.Nav.Push("مهمة الكلام والكتابة", () => LessonTasksView.Build(_ctx, lesson)), BtnKind.Ghost, expand: true));
        stack.Children.Add(Ui.Btn(
            !done ? "خلصت الدرس — اختبرني"
            : unseen > 0 ? "اختبرني على " + unseen + " كلمة جديدة"
            : "اختبرني على كلمات الدرس تاني",
            () => _ctx.Nav.Push("اختبار الاسترجاع", () => RecallView.Build(_ctx, lesson)),
            expand: true));
        stack.Children.Add(Ui.Ar(
            !done ? "الاختبار 8 أسئلة عشوائية من كلمات الدرس. اللي تجاوب عليه صح بيدخل جدول المراجعة، واللي ما اتسألش بيفضل جديد."
            : unseen > 0 ? "لسه " + unseen + " كلمة ما اتسألتش. اختبرهم عشان يدخلوا جدول المراجعة."
            : "الدرس متسجل إنك خلصته. الاختبار بيعيد ترتيب مواعيد كلماته.",
            12, null, palette.Muted, TextWrapping.Wrap, TextAlignment.Center));

        return Ui.PageFrom(stack);
    }

    private static string MinutesOf(LessonSession session) =>
        (int)Math.Round(session.Videos.Sum(video => video.Seconds) / 60.0) + " دقيقة";

    private Control VideoCard(AppCtx ctx, Lesson lesson, Video video, bool primary)
    {
        var palette = Palette.Current;
        var store = ctx.Store;
        var watched = store.VideoWatched(lesson.Id, video.Id);
        var body = Ui.Col(8);
        body.Children.Add(Ui.Ar(video.Title, 13.5, FontWeight.Bold));
        body.Children.Add(Ui.Row(6,
            Ui.Pill(primary ? "الفيديو الأساسي" : "فيديو إضافي", primary ? Tone.Accent : Tone.Plain, dense: true),
            Ui.Num(video.Length, 11.5, FontWeight.Normal, palette.Faint),
            watched ? Ui.Pill("شفت الفيديو", Tone.Done, dense: true) : Ui.Spacer(0)));
        body.Children.Add(Ui.Row(8,
            Ui.Btn("اتفرج على يوتيوب", () => ctx.Services.OpenUrl(video.Url), primary ? BtnKind.Primary : BtnKind.Ghost, small: true),
            Ui.Btn(watched ? "شيل علامة المشاهدة" : "علّم إنك شفته", () =>
            {
                store.SetVideoWatched(lesson.Id, video.Id, !watched);
                ctx.Nav.Refresh();
            }, watched ? BtnKind.Quiet : BtnKind.Ghost, small: true)));
        return Ui.Card(body, alt: primary);
    }

    private Control NotesPanel()
    {
        var palette = Palette.Current;
        var field = Ui.Field("مثال: الفرق بين sein و haben لسه بيلخبطني.", Store.Note(_lesson.Id), multiline: true);
        var saved = !string.IsNullOrEmpty(Store.Note(_lesson.Id));
        var body = Ui.Col(8,
            Ui.SectionHead("ملاحظاتي", "أي حاجة عايز تفتكرها من الدرس ده"),
            field,
            Ui.Btn("احفظ الملاحظة", () =>
            {
                Store.SetNote(_lesson.Id, field.Text ?? string.Empty);
                _ctx.Toast("اتحفظت الملاحظة.");
                _ctx.Nav.Refresh();
            }, BtnKind.Ghost));
        return Ui.Card(body);
    }
}
