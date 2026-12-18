namespace Masar.Core;

/// <summary>
/// The numbers the review screen prints, worked out in one place so two
/// figures on the same screen can never be read as the same thing:
/// <see cref="TotalDue"/> is everything due in his schedule, and
/// <see cref="SessionDue"/> is what one sitting will actually ask, which the
/// session cap limits.
/// </summary>
public sealed class ReviewPlan
{
    private ReviewPlan(
        int totalDue,
        List<DueWord> sessionDue,
        int sessionCap,
        List<DueWord> newLessonWords,
        List<DueWord> newOwnWords,
        int newCardsPerDay,
        DateTime? nextDue)
    {
        TotalDue = totalDue;
        SessionDue = sessionDue;
        SessionCap = sessionCap;
        NewLessonWords = newLessonWords;
        NewOwnWords = newOwnWords;
        NewCardsPerDay = newCardsPerDay;
        NextDue = nextDue;
    }

    public static ReviewPlan Build(Store store, int? cap = null)
    {
        var all = store.DueQueue(store.ReviewLessons);
        var sessionCap = cap ?? store.SessionCap;
        var session = all.Count > sessionCap ? all.GetRange(0, sessionCap) : all;

        var fresh = store.NewQueue(store.ReviewLessons);
        var lessonWords = fresh.Where(word => word.Lesson.Id != Store.OwnLessonId).ToList();
        var ownWords = fresh.Where(word => word.Lesson.Id == Store.OwnLessonId).ToList();

        return new ReviewPlan(
            all.Count,
            session,
            sessionCap,
            lessonWords,
            ownWords,
            store.NewCardsPerDay,
            store.NextDue(store.ReviewLessons));
    }

    /// <summary>Every word whose date has arrived.</summary>
    public int TotalDue { get; }

    /// <summary>What one sitting asks: never more than <see cref="SessionCap"/>.</summary>
    public List<DueWord> SessionDue { get; }

    public int SessionCap { get; }

    /// <summary>New lesson words the daily cap allows today: never over the cap.</summary>
    public List<DueWord> NewLessonWords { get; }

    /// <summary>
    /// His own words. The daily cap is about how much new lesson vocabulary a
    /// day carries, so it does not hold these back; they are counted apart and
    /// never added into the capped figure.
    /// </summary>
    public List<DueWord> NewOwnWords { get; }

    public int NewCardsPerDay { get; }

    public DateTime? NextDue { get; }

    /// <summary>True when the cap is holding words back for the next sitting.</summary>
    public bool Capped => TotalDue > SessionDue.Count;

    public int HeldBack => Math.Max(0, TotalDue - SessionDue.Count);
}
