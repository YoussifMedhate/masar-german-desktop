using Masar.Desktop;
using Masar.Desktop.Views;

namespace Masar.Shots;

public sealed record ExtraShot(string Name, string Section, Action<MainWindow> Open);

public static class ExtraShots
{
    public static readonly List<ExtraShot> All = new()
    {
        new("lesson", "levels", window => window.PushForShot("الدرس 10", ctx => LessonView.Build(ctx, ctx.Store.LevelByCode("A1")!.Lessons[9]))),
        new("lesson-first", "levels", window => window.PushForShot("الدرس 1", ctx => LessonView.Build(ctx, ctx.Store.LevelByCode("A1")!.Lessons[0]))),
        new("level", "levels", window => window.PushForShot("A1", ctx => LevelView.Build(ctx, ctx.Store.LevelByCode("A1")!))),
        new("practice", "levels", window => window.PushForShot("تمرين", ctx => PracticeView.Build(ctx, ctx.Store.LevelByCode("A1")!.Lessons[0]))),
        new("recall", "levels", window => window.PushForShot("اختبار", ctx => RecallView.Build(ctx, ctx.Store.LevelByCode("A1")!.Lessons[0]))),
        new("review-session", "review", window => window.PushForShot("جلسة مراجعة", ctx => ReviewSessionView.Build(ctx, ctx.Store.DueQueue(ctx.Store.ReviewLessons)))),
        new("reading-text", "reading", window => window.PushForShot("نص", ctx => ReadingTextView.Build(ctx, ctx.ReadingTexts["A1"][0]))),
        new("checkpoint", "levels", window => window.PushForShot("شيك بوينت", ctx => CheckpointView.Build(ctx, ctx.Store.LevelByCode("A1")!, ctx.Store.LevelByCode("A1")!.Units[0]))),
        new("mock-exam", "levels", window => window.PushForShot("امتحان", ctx => MockExamView.Build(ctx, ctx.Store.LevelByCode("A1")!))),
        new("backup", "stats", window => window.PushForShot("النسخ الاحتياطي", ctx => BackupView.Build(ctx))),
        new("diagnosis", "levels", window => window.PushForShot("تحليل الأخطاء", ctx => DiagnosisView.Build(ctx))),
        new("themes", "levels", window => window.PushForShot("مواضيع الكلمات", ctx => ThemesView.Build(ctx, ctx.Store.LevelByCode("A1")!))),
        new("weak", "words", window => window.PushForShot("كلماتي الضعيفة", ctx => WeakWordsView.Build(ctx))),
        new("book", "levels", window => window.PushForShot("كتاب A1", ctx => BookPagesView.Build(ctx, "A1", new Masar.Core.BookRange(1, 2)))),
        new("tasks", "levels", window => window.PushForShot("مهمة", ctx => LessonTasksView.Build(ctx, ctx.Store.LevelByCode("A1")!.Lessons[0]))),
        new("rule-practice", "grammar", window => window.PushForShot("تمرين القاعدة", ctx => RulePracticeView.Build(ctx, "article"))),
    };
}
