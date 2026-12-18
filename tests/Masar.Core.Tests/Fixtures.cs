using Masar.Core;

namespace Masar.Core.Tests;

/// <summary>A small level built in code, so the tests do not depend on the shipped content.</summary>
public static class Fixtures
{
    public static Word Word(string de, string ar, string? plural = null, string? example = null) =>
        new(de, ar, example: example, exampleAr: example is null ? null : "ترجمة", plural: plural);

    public static Lesson Lesson(int number, int words, string idPrefix = "a1") => new(
        idPrefix + "-l" + number,
        number,
        "درس " + number,
        "Lektion " + number,
        "هدف الدرس",
        new[] { new Video("vid" + number, "فيديو " + number, 600, true) },
        new[] { new Note("قاعدة", new[] { "سطر" }) },
        Enumerable.Range(0, words).Select(index => Word("das Wort" + number + "x" + index, "كلمة " + number + " " + index)).ToList());

    public static Level Level(int lessons = 3, int wordsPerLesson = 10) => new(
        "A1",
        "A1 — البداية",
        "من أول حرف.",
        Enumerable.Range(1, lessons).Select(number => Lesson(number, wordsPerLesson)).ToList());

    public static Masar.Core.Store MakeStore(int lessons = 3, int wordsPerLesson = 10, DateTime? now = null)
    {
        var store = new Masar.Core.Store(new MemoryStorage(), new List<Level> { Level(lessons, wordsPerLesson) }, () => now ?? new DateTime(2026, 12, 18, 18, 0, 0));
        store.Load();
        return store;
    }

    /// <summary>Puts [count] words into the schedule with a due date in the past.</summary>
    public static void MakeDue(Store store, int count, DateTime now)
    {
        var words = store.Lessons.SelectMany(lesson => lesson.Words).Take(count).ToList();
        foreach (var word in words)
            store.Words[Masar.Core.Store.WordKey(word)] = new WordState(1, now.AddDays(-1), 1, 0);
    }
}
