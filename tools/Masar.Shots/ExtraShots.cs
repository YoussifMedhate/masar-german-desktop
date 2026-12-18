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
    };
}
