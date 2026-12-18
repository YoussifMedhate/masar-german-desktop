using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Production practice for one lesson: type, order and fill in German.</summary>
public static class PracticeView
{
    public static Control Build(AppCtx ctx, Lesson lesson) =>
        ctx.Cached("practice:" + lesson.Id, () => new ExerciseRunner(ctx, "تمرين الإنتاج", Practice.Build(lesson, new Random()), "خلصت — ارجع للدرس"));
}
