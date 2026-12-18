using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// A placement test: ten questions from the level. The score suggests a lesson
/// to start from, without marking anything done.
/// </summary>
public static class PlacementView
{
    public static Control Build(AppCtx ctx, Level level)
    {
        var store = ctx.Store;
        var words = level.Lessons.SelectMany(lesson => lesson.Words).ToList();
        var targets = words.Select(word => new Target(level.Lessons.FirstOrDefault(l => l.Words.Contains(word)), word)).ToList();
        var questions = Questions.Build(targets, words, 10, new Random());
        return new QuizRunner(questions, (right, missed) =>
        {
            var share = questions.Count == 0 ? 0 : right.Count / (double)questions.Count;
            var lessons = level.Lessons;
            var index = share >= 0.8 ? (int)(lessons.Count * 0.5)
                : share >= 0.6 ? (int)(lessons.Count * 0.3)
                : share >= 0.4 ? (int)(lessons.Count * 0.15)
                : 0;
            var start = lessons[Math.Clamp(index, 0, lessons.Count - 1)];
            store.SetStartLesson(level.Code, start);
            ctx.Nav.Back();
            ctx.Nav.Refresh();
            ctx.Toast("خلاص. تقدر تبدأ من الدرس " + start.Number + " — " + start.Title + ".");
        }, "ابدأ من الدرس المقترح",
        (right, missed) => Ui.Card(Ui.Ar(
            "النتيجة دي بتحدد درس البداية بس. مفيش حاجة اتسجلت إنها خلصت.",
            12, null, Palette.Current.Muted)));
    }
}
