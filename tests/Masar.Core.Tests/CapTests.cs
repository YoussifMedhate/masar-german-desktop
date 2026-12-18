using Masar.Core;
using Xunit;

namespace Masar.Core.Tests;

/// <summary>
/// The daily new-card cap has to hold for the whole day: answering one of
/// today's new words a second time must not free a place for another new word.
/// </summary>
public class CapTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 10, 0, 0);

    [Fact]
    public void Answering_a_new_word_again_does_not_reopen_the_cap()
    {
        var store = Fixtures.MakeStore(lessons: 3, wordsPerLesson: 20, now: Now);
        store.SetNewCardsPerDay(15);

        var first = store.NewQueue(store.ReviewLessons);
        Assert.Equal(15, first.Count);

        // Take the whole day's new words, then answer one of them a second time
        // (a wrong answer brings it back ten minutes later).
        foreach (var entry in first) store.Review(entry.Word, true);
        Assert.Equal(0, store.NewRoomToday);
        Assert.Empty(store.NewQueue(store.ReviewLessons));

        store.Review(first[0].Word, false);

        Assert.Equal(0, store.NewRoomToday);
        Assert.Empty(store.NewQueue(store.ReviewLessons));
    }

    [Fact]
    public void A_card_keeps_the_day_it_was_introduced()
    {
        var store = Fixtures.MakeStore(lessons: 1, wordsPerLesson: 3, now: Now);
        var word = store.Lessons.First().Words[0];

        store.Review(word, true);
        var card = store.Words[Store.WordKey(word)].Card;
        Assert.NotNull(card);
        Assert.Equal(Now, card!.FirstReview);

        store.Review(word, true);
        var later = store.Words[Store.WordKey(word)].Card;
        Assert.Equal(Now, later!.FirstReview);
    }

    [Fact]
    public void The_next_day_starts_with_a_full_allowance()
    {
        var today = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 20, now: Now);
        today.SetNewCardsPerDay(15);
        foreach (var entry in today.NewQueue(today.ReviewLessons)) today.Review(entry.Word, true);

        var raw = today.ExportJson();
        var tomorrow = new Store(new MemoryStorage(raw), today.Levels, () => Now.AddDays(1));
        tomorrow.Load();

        Assert.Equal(0, today.NewRoomToday);
        Assert.Equal(15, tomorrow.NewRoomToday);
    }
}

/// <summary>
/// An imported file replaces the whole progress, including the parts it does
/// not mention: a grammar card or a mock exam from before the import must not
/// survive it.
/// </summary>
public class ImportTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 10, 0, 0);

    [Fact]
    public void Importing_clears_what_the_file_does_not_carry()
    {
        var store = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 5, now: Now);
        store.AnswerRule("plural", true);
        store.StartExam(ExamPlan.ForLevel("A1"));
        Assert.NotEmpty(store.Grammar);
        Assert.NotNull(store.ExamAttempt);

        var empty = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 5, now: Now).ExportJson();
        store.ImportJson(empty);

        Assert.Empty(store.Grammar);
        Assert.Null(store.ExamAttempt);
    }

    [Fact]
    public void Importing_keeps_what_the_file_carries()
    {
        var source = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 5, now: Now);
        source.AnswerRule("plural", true);
        var target = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 5, now: Now);

        target.ImportJson(source.ExportJson());

        Assert.Single(target.Grammar);
        Assert.Equal(1, target.Grammar["plural"].Right);
    }
}
