using Avalonia;
using Avalonia.Headless;
using Masar.Core;
using Masar.Desktop;

namespace Masar.Shots;

/// <summary>
/// Renders the real windows headlessly, so the README's screenshots are the
/// app's own screens and not mockups.
/// </summary>
internal static class Program
{
    public static void Main(string[] args)
    {
        var output = args.Length > 0 ? args[0] : "/tmp/shots";
        var width = 1280.0;
        var height = 820.0;
        foreach (var arg in args)
        {
            if (arg.StartsWith("--size=", StringComparison.Ordinal))
            {
                var parts = arg[7..].Split('x');
                width = double.Parse(parts[0]);
                height = double.Parse(parts[1]);
            }
        }
        var seed = args.Contains("--demo");
        Directory.CreateDirectory(output);

        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        var contentDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "content");
        var levels = Content.LoadLevels(contentDirectory);
        var storage = new MemoryStorage();
        var store = new Store(storage, levels, () => DemoClock.Now);
        store.Load();
        if (seed) DemoClock.Seed(store);

        Palette.Current = Palette.Light;
        var reading = Content.LoadReadingTexts(Path.Combine(contentDirectory, Content.ReadingFile));
        var window = new MainWindow(store, reading, contentDirectory);
        window.Width = width;
        window.Height = height;
        window.Show();

        if (args.Contains("--icon"))
        {
            IconShot.Render(Path.Combine(output, "icon.png"));
            Console.WriteLine("icon");
            return;
        }

        void Shot(string name)
        {
            var frame = window.CaptureRenderedFrame();
            frame?.Save(Path.Combine(output, name + ".png"));
            Console.WriteLine("shot " + name);
        }

        foreach (var section in new[] { "home", "levels", "review", "grammar", "passport", "reading", "words", "search", "shadow", "pairs", "stats", "settings", "plan" })
        {
            window.Select(section);
            Shot(section);
        }

        foreach (var extra in ExtraShots.All)
        {
            window.Select(extra.Section);
            extra.Open(window);
            Shot(extra.Name);
        }
    }
}

/// <summary>The clock the demo screenshots are taken at, so the numbers are stable.</summary>
public static class DemoClock
{
    public static readonly DateTime Now = new(2026, 12, 18, 18, 40, 0, DateTimeKind.Local);

    public static void Seed(Store store)
    {
        // Ten days of real work, so the screens show a learner in progress
        // instead of an empty first run.
        var level = store.LevelByCode("A1")!;
        var random = new Random(7);
        foreach (var lesson in level.Lessons.Take(9))
        {
            var right = lesson.Words.Take(lesson.Words.Count - 1).ToList();
            var missed = lesson.Words.Skip(lesson.Words.Count - 1).ToList();
            store.CompleteLesson(lesson, right, missed);
            foreach (var video in lesson.Videos) store.SetVideoWatched(lesson.Id, video.Id, true);
            if (lesson.Sessions.Count > 1) store.MarkSessionDone(lesson.Id, 0);
        }
        foreach (var lesson in level.Lessons.Skip(9).Take(2))
            foreach (var video in lesson.Videos.Take(1)) store.SetVideoWatched(lesson.Id, video.Id, true);

        var due = 0;
        foreach (var (key, state) in store.Words)
        {
            if (due++ % 3 == 0) continue;
            state.Due = Now.AddDays(-random.Next(0, 4)).AddHours(-random.Next(1, 9));
            if (state.Card is not null) state.Card = state.Card.With(due: state.Due);
            state.Right += random.Next(0, 3);
            if (random.Next(0, 5) == 0) state.Wrong += 1;
        }
        store.StudyDays.Add(Text.DayKey(Now.AddDays(-4)));
        store.StudyDays.Add(Text.DayKey(Now.AddDays(-3)));
        store.StudyDays.Add(Text.DayKey(Now.AddDays(-2)));
        store.StudyDays.Add(Text.DayKey(Now.AddDays(-1)));
        store.StudyDays.Add(Text.DayKey(Now));

        var unit = level.Units[0];
        store.SaveCheckpoint(level.Code, unit, new CheckpointResult(
            new Dictionary<string, int[]> { ["hoeren"] = new[] { 4, 5 }, ["lesen"] = new[] { 5, 5 }, ["schreiben"] = new[] { 3, 4 } },
            Now.AddDays(-2)));
        store.RecordReading("a1-lesen-1", 3, 3);
        store.RecordReading("a1-hoeren-1", 2, 3);
        store.AnswerRule("article", true);
        store.AnswerRule("plural", true);
        store.AnswerRule("plural", false);
        store.SetNote(level.Lessons[0].Id, "الفرق بين ä و a لسه بيلخبطني، هرجعله تاني.");
        store.ToggleFavourite(level.Lessons[1].Words[0]);
        store.AddOwnWord("die Übung", "التمرين", plural: "die Übungen", example: "Die Übung ist leicht.", exampleAr: "التمرين سهل.");
        store.Save();
    }
}
