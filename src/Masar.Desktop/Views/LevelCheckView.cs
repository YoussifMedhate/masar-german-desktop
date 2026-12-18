using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>A quick twelve-question check over a whole level.</summary>
public static class LevelCheckView
{
    public static Control Build(AppCtx ctx, Level level)
    {
        var store = ctx.Store;
        var words = level.Lessons.SelectMany(lesson => lesson.Words).ToList();
        var targets = words.Select(word => new Target(store.LessonOf(level.Lessons.First(l => l.Words.Contains(word)).Id), word)).ToList();
        var questions = Questions.Build(targets, words, 12, new Random());
        return new QuizRunner(questions, (right, missed) =>
        {
            foreach (var question in right) store.Review(question.Word, true, "level-check");
            foreach (var question in missed) store.Review(question.Word, false, "level-check");
            ctx.Nav.Back();
            ctx.Nav.Refresh();
            ctx.Toast("اتسجل. اللي غلطت فيه رجع لجدول المراجعة.");
        }, "خلصت — ارجع للمستوى",
        (right, missed) => Ui.Card(Ui.Ar(
            "اللي غلطت فيه (" + missed.Count + ") رجع لأول الجدول، فهيرجعلك قريب.",
            12, null, Palette.Current.Muted)));
    }
}
