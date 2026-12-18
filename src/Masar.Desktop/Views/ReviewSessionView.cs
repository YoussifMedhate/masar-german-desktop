using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>One review sitting: every due word, asked once, then scheduled from the answer.</summary>
public static class ReviewSessionView
{
    public static Control Build(AppCtx ctx, IReadOnlyList<DueWord> due)
    {
        var store = ctx.Store;
        var targets = due.Select(entry => new Target(entry.Lesson, entry.Word)).ToList();
        var pool = store.ReviewLessons.SelectMany(lesson => lesson.Words).ToList();
        var questions = Questions.Build(targets, pool, due.Count, new Random());
        return new QuizRunner(questions, (right, missed) =>
        {
            foreach (var question in right) store.Review(question.Word, true);
            foreach (var question in missed) store.Review(question.Word, false);
            ctx.Nav.Back();
            ctx.Nav.Refresh();
            ctx.Toast("خلصت الجلسة. كل كلمة خدت ميعادها الجديد.");
        }, "خلصت — رجعني");
    }
}
