using Masar.Core;
using Xunit;

namespace Masar.Core.Tests;

public class FsrsTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0);

    [Fact]
    public void A_first_correct_answer_schedules_the_card_forward()
    {
        var fsrs = new Fsrs();
        var card = new FsrsCard(0, 0, Now);
        var after = fsrs.Answer(card, Grade.Good, Now);

        Assert.Equal(1, after.Reviews);
        Assert.True(after.Due > Now);
        Assert.True(after.Stability > 0);
        Assert.InRange(after.Difficulty, Fsrs.MinimumDifficulty, Fsrs.MaximumDifficulty);
    }

    [Fact]
    public void A_forgotten_card_comes_back_sooner_than_a_remembered_one()
    {
        var fsrs = new Fsrs();
        var card = new FsrsCard(10, 5, Now.AddDays(-10), 3, 0, Now.AddDays(-10));
        var good = fsrs.Answer(card, Grade.Good, Now);
        var again = fsrs.Answer(card, Grade.Again, Now);

        Assert.True(again.Due <= good.Due);
        Assert.True(again.Stability < good.Stability);
    }

    [Fact]
    public void The_interval_grows_with_stability()
    {
        var fsrs = new Fsrs();
        Assert.True(fsrs.IntervalDays(30) > fsrs.IntervalDays(3));
        Assert.Equal(1, fsrs.IntervalDays(0));
    }
}

public class StoreTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0);

    [Fact]
    public void The_same_word_in_two_lessons_is_one_card()
    {
        var shared = Fixtures.Word("das Haus", "البيت");
        var level = new Level("A1", "A1", "خط", new List<Lesson>
        {
            new("a1-l1", 1, "أ", "A", "هدف", Array.Empty<Video>(), Array.Empty<Note>(), new[] { shared }),
            new("a1-l2", 2, "ب", "B", "هدف", Array.Empty<Video>(), Array.Empty<Note>(), new[] { shared }),
        });
        var store = new Masar.Core.Store(new MemoryStorage(), new List<Level> { level }, () => Now);
        store.Load();

        store.Review(shared, true);
        store.Review(shared, true);

        Assert.Single(store.Words);
        Assert.Equal(1, store.ReviewWordCount);
    }

    [Fact]
    public void Finishing_a_lesson_pays_xp_once()
    {
        var store = Fixtures.MakeStore(now: Now);
        var lesson = store.Lessons.First();

        store.CompleteLesson(lesson, lesson.Words, Array.Empty<Word>());
        var first = store.Xp;
        store.CompleteLesson(lesson, lesson.Words, Array.Empty<Word>());

        Assert.Equal(Xp.Lesson + lesson.Words.Count * 0, first);
        Assert.Equal(first, store.Xp);
    }

    [Fact]
    public void A_progress_file_round_trips_with_its_xp_and_words()
    {
        var store = Fixtures.MakeStore(now: Now);
        var lesson = store.Lessons.First();
        store.CompleteLesson(lesson, lesson.Words.Take(3), Array.Empty<Word>());
        store.AddOwnWord("die Übung", "التمرين");
        var raw = store.ExportJson();

        var other = Fixtures.MakeStore(now: Now);
        other.ImportJson(raw);

        Assert.Equal(store.Xp, other.Xp);
        Assert.Equal(store.Words.Count, other.Words.Count);
        Assert.Single(other.OwnWords);
        Assert.Contains(lesson.Id, other.DoneLessons);
    }

    [Fact]
    public void A_newer_progress_file_is_refused()
    {
        var store = Fixtures.MakeStore(now: Now);
        Assert.Throws<FormatException>(() => store.ImportJson("{\"v\":999}"));
    }
}

public class BackupTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0);

    [Fact]
    public void A_backup_round_trips()
    {
        var store = Fixtures.MakeStore(now: Now);
        store.CompleteLesson(store.Lessons.First(), store.Lessons.First().Words.Take(2), Array.Empty<Word>());
        var text = Backup.Build(store.ExportJson(), Now, "1.0.0");

        var info = BackupInfo.Parse(text);

        Assert.True(info.Wrapped);
        Assert.Equal(Now, info.At);
        Assert.Equal(store.Words.Count, info.Words);
        Assert.Equal(1, info.Lessons);
    }

    [Fact]
    public void A_checksum_catches_a_changed_backup()
    {
        var store = Fixtures.MakeStore(now: Now);
        var text = Backup.Build(store.ExportJson(), Now, "1.0.0");
        // Change the recorded checksum, which is what a file edited by hand looks like.
        var tampered = System.Text.RegularExpressions.Regex.Replace(text, "\"sum\": \"[0-9a-f]{8}\"", "\"sum\": \"00000000\"");

        Assert.Throws<FormatException>(() => BackupInfo.Parse(tampered));
    }
}

public class ExportTests
{
    [Theory]
    [InlineData("Straße", "strasse")]
    [InlineData("Straße", "STRASSE")]
    [InlineData("die Übung", "die uebung")]
    public void German_search_tolerates_umlauts_and_eszett(string haystack, string needle) =>
        Assert.True(Export.MatchesSearch(haystack, needle));

    [Theory]
    [InlineData("الشارع", "الشارع")]
    [InlineData("أحمد", "احمد")]
    [InlineData("مدرسة", "مدرسه")]
    public void Arabic_search_tolerates_hamza_and_taa_marbuta(string haystack, string needle) =>
        Assert.True(Export.MatchesSearch(haystack, needle));

    [Fact]
    public void The_anki_export_has_one_row_per_word()
    {
        var store = Fixtures.MakeStore(lessons: 1, wordsPerLesson: 4);
        var lines = Export.AnkiExport(store).Split('\n');

        Assert.Equal("#separator:tab", lines[0]);
        Assert.Equal(3 + 4, lines.Length);
        Assert.Equal(4, Export.AnkiNoteCount(store));
    }
}
