using Masar.Core;
using Xunit;

namespace Masar.Core.Tests;

/// <summary>The flows a learner actually takes, driven end to end over the store.</summary>
public class FlowTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 10, 0, 0);

    [Fact]
    public void The_anki_file_has_the_same_field_count_in_the_header_and_every_row()
    {
        var store = Fixtures.MakeStore(lessons: 2, wordsPerLesson: 6, now: Now);
        var lines = Export.AnkiExport(store).Split('\n');
        var header = lines.First(line => line.StartsWith("#columns:"));
        var columns = header["#columns:".Length..].Split('\t').Length;

        Assert.Equal(7, columns);
        foreach (var row in lines.Skip(3))
            Assert.Equal(columns, row.Split('\t').Length);
    }

    [Fact]
    public void A_word_with_a_tab_or_a_newline_cannot_break_the_anki_file()
    {
        var store = Fixtures.MakeStore(lessons: 1, wordsPerLesson: 2, now: Now);
        store.AddOwnWord("der\tTest", "اختبار\nسطر");
        var lines = Export.AnkiExport(store).Split('\n');

        Assert.All(lines.Skip(3), line => Assert.Equal(7, line.Split('\t').Length));
    }

    [Fact]
    public void Search_finds_a_word_in_any_level_by_the_way_it_is_typed()
    {
        var a1 = Fixtures.Level(lessons: 1, wordsPerLesson: 2);
        var b1 = new Level("B1", "B1", "خط", new List<Lesson>
        {
            new("b1-l1", 1, "درس", "Lektion", "هدف", Array.Empty<Video>(), Array.Empty<Note>(),
                new[] { new Word("die Straße", "الشارع") }),
        });
        var store = new Store(new MemoryStorage(), new List<Level> { a1, b1 }, () => Now);
        store.Load();

        Assert.True(Export.MatchesSearch("die Straße", "strasse"));
        Assert.True(Export.MatchesSearch("الشارع", "الشارع"));
        var found = store.ReviewLessons.SelectMany(lesson => lesson.Words)
            .Count(word => Export.MatchesSearch(word.De, "strasse"));
        Assert.Equal(1, found);
    }

    [Theory]
    [InlineData("19:00", 19, 0)]
    [InlineData("9:05", 9, 5)]
    [InlineData(" 07.30 ", 7, 30)]
    [InlineData("00:00", 0, 0)]
    public void A_reminder_time_is_read_the_way_it_is_typed(string text, int hours, int minutes)
    {
        Assert.True(Text.TryParseClock(text, out var time));
        Assert.Equal(hours, time.Hours);
        Assert.Equal(minutes, time.Minutes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("19")]
    [InlineData("25:00")]
    [InlineData("19:70")]
    [InlineData("مساءً")]
    public void A_time_that_makes_no_sense_is_refused_instead_of_throwing(string text) =>
        Assert.False(Text.TryParseClock(text, out _));

    [Fact]
    public void A_settings_change_takes_effect_on_the_next_review_plan()
    {
        var store = Fixtures.MakeStore(lessons: 3, wordsPerLesson: 10, now: Now);
        store.SetNewCardsPerDay(40);
        Assert.Equal(30, ReviewPlan.Build(store).NewLessonWords.Count);

        store.SetNewCardsPerDay(5);
        Assert.Equal(5, ReviewPlan.Build(store).NewLessonWords.Count);
    }
}
