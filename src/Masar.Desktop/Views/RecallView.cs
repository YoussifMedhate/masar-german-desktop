using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The recall check that closes a lesson: up to eight questions from the
/// lesson's words, the new ones first, so a word the check never asked stays new.
/// </summary>
public static class RecallView
{
    public const int MaxQuestions = 8;

    public static Control Build(AppCtx ctx, Lesson lesson)
    {
        var store = ctx.Store;
        var unseen = store.NewWordsOf(lesson);
        var targets = (unseen.Count > 0 ? unseen : lesson.Words.ToList())
            .Select(word => new Target(lesson, word))
            .ToList();
        var pool = lesson.Words.Concat(store.ReviewLessons.SelectMany(other => other.Words)).ToList();
        var questions = Questions.Build(targets, pool, MaxQuestions, new Random());

        return new QuizRunner(questions, (right, missed) =>
        {
            store.CompleteLesson(lesson,
                right.Select(question => question.Word),
                missed.Select(question => question.Word));
            ctx.Nav.Back();
            ctx.Nav.Refresh();
            ctx.Toast("اتسجلت. الكلمات اللي جبتها صح هترجعلك بعد يوم.");
        }, "خلصت — ارجع للدروس");
    }
}
