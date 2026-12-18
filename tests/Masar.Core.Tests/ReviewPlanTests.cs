using Masar.Core;
using Xunit;

namespace Masar.Core.Tests;

/// <summary>
/// The three numbers the review screen prints must never be confusable: the
/// whole schedule, one sitting, and the daily new-word cap.
/// </summary>
public class ReviewPlanTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 18, 0, 0);

    [Fact]
    public void The_sitting_is_capped_and_the_total_is_not()
    {
        var store = Fixtures.MakeStore(lessons: 3, wordsPerLesson: 40, now: Now);
        store.SetSessionCap(60);
        Fixtures.MakeDue(store, 85, Now);

        var plan = ReviewPlan.Build(store);

        Assert.Equal(85, plan.TotalDue);
        Assert.Equal(60, plan.SessionDue.Count);
        Assert.Equal(60, plan.SessionCap);
        Assert.Equal(25, plan.HeldBack);
        Assert.True(plan.Capped);
    }

    [Fact]
    public void The_sitting_is_never_larger_than_the_cap()
    {
        var store = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 30, now: Now);
        store.SetSessionCap(20);
        Fixtures.MakeDue(store, 31, Now);

        var plan = ReviewPlan.Build(store);

        Assert.True(plan.SessionDue.Count <= plan.SessionCap);
        Assert.Equal(20, plan.SessionDue.Count);
    }

    [Fact]
    public void The_daily_cap_holds_and_his_own_words_are_counted_apart()
    {
        var store = Fixtures.MakeStore(lessons: 3, wordsPerLesson: 10, now: Now);
        store.SetNewCardsPerDay(15);
        // One word of his own, which the cap deliberately does not hold back.
        store.AddOwnWord("die Übung", "التمرين");
        store.Words.Remove(Store.WordKey(store.OwnWords[0]));

        var plan = ReviewPlan.Build(store);

        Assert.True(plan.NewLessonWords.Count <= plan.NewCardsPerDay);
        Assert.Equal(15, plan.NewLessonWords.Count);
        Assert.Single(plan.NewOwnWords);
        // The pair shown on screen: the capped figure is the lesson words only.
        Assert.Equal(plan.NewCardsPerDay, plan.NewLessonWords.Count);
    }

    [Fact]
    public void New_words_never_exceed_a_smaller_cap()
    {
        var store = Fixtures.MakeStore(lessons: 3, wordsPerLesson: 10, now: Now);
        store.SetNewCardsPerDay(5);
        store.AddOwnWord("die Übung", "التمرين");

        var plan = ReviewPlan.Build(store);

        Assert.Equal(5, plan.NewLessonWords.Count);
        Assert.True(plan.NewLessonWords.Count <= plan.NewCardsPerDay);
        Assert.Single(plan.NewOwnWords);
    }
}
