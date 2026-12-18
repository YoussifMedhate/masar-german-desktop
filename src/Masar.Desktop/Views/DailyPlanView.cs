using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>The day's work in one place: the next lesson, the reviews, and the practice around them.</summary>
public static class DailyPlanView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var level = store.ActiveLevelData;
        var lessons = level?.Lessons ?? (IReadOnlyList<Lesson>)Array.Empty<Lesson>();
        var next = store.NextLesson(lessons);
        var due = store.DueCount(store.ReviewLessons);
        var fresh = store.NewQueue(store.ReviewLessons);
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader("خطة النهاردة",
            "الدرس اللي بعده، والمراجعة المستحقة، والتمرين — في مكان واحد.",
            Text.ArabicDate(store.Now)));

        if (next is not null)
        {
            stack.Children.Add(Ui.Card(Ui.Col(6,
                Ui.Ar("الدرس " + next.Number + " — " + next.Title, 14.5, FontWeight.Bold),
                Ui.Ar(next.Goal, 12, null, palette.Muted),
                Ui.Row(10,
                    Ui.Ar(Text.Counted(next.Videos.Count, "فيديو واحد", "فيديوهين", "فيديوهات", "فيديو") + " · " + next.Length, 11.5, null, palette.Faint),
                    Ui.Spacer(0),
                    Ui.Btn("افتح الدرس", () => ctx.Nav.Push("الدرس " + next.Number, () => LessonView.Build(ctx, next)), BtnKind.Primary, small: true)))));
        }

        stack.Children.Add(Ui.Card(Ui.Col(6,
            Ui.Ar(due == 0 ? "مفيش مراجعة مستحقة" : "مراجعة " + Text.Counted(due, "كلمة واحدة", "كلمتين", "كلمات", "كلمة"), 14.5, FontWeight.Bold),
            Ui.Ar(due == 0 ? "كل كلماتك في ميعادها." : "المراجعة بتاخد دقيقتين.", 12, null, palette.Muted),
            due == 0 ? Ui.Spacer(0) : Ui.Btn("ابدأ المراجعة", () =>
            {
                var queue = store.DueQueue(store.ReviewLessons);
                var capped = queue.Count > store.SessionCap ? queue.GetRange(0, store.SessionCap) : queue;
                ctx.Nav.Push("جلسة مراجعة", () => ReviewSessionView.Build(ctx, capped));
            }, BtnKind.Ghost, small: true))));

        if (next is not null)
        {
            stack.Children.Add(Ui.Card(Ui.Col(6,
                Ui.Ar("تمرين إنتاج", 14.5, FontWeight.Bold),
                Ui.Ar("اكتب وسمّع كلمات الدرس (10 تمارين).", 12, null, palette.Muted),
                Ui.Btn("افتح التمرين", () => ctx.Nav.Push("تمرين الإنتاج", () => PracticeView.Build(ctx, next)), BtnKind.Ghost, small: true))));
            stack.Children.Add(Ui.Card(Ui.Col(6,
                Ui.Ar("كلام وكتابة", 14.5, FontWeight.Bold),
                Ui.Ar("30 ثانية كلام بمؤقت + 3 جمل كتابة.", 12, null, palette.Muted),
                Ui.Btn("افتح المهمة", () => ctx.Nav.Push("مهمة الكلام والكتابة", () => LessonTasksView.Build(ctx, next)), BtnKind.Ghost, small: true))));
        }

        if (fresh.Count > 0)
            stack.Children.Add(Ui.Card(Ui.Ar("فيه " + Text.Counted(fresh.Count, "كلمة جديدة واحدة", "كلمتين جداد", "كلمات جديدة", "كلمة جديدة")
                + " مستنية تدخل المراجعة النهاردة.", 12.5, null, palette.Muted)));

        return Ui.PageFrom(stack);
    }
}
