using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Masar.Core;
using Masar.Desktop;
using Masar.Desktop.Views;
using Xunit;

namespace Masar.Desktop.Tests;

/// <summary>
/// A screen that keeps state — a checkpoint's score, an exercise's place, the
/// sitting of a long lesson — must survive a redraw. The window redraws the
/// current screen after almost every change, so a screen that restarts on a
/// redraw can never be finished.
/// </summary>
public class StateTests
{
    private static (MainWindow Window, Store Store) Build()
    {
        var level = new Level("A1", "A1", "خط", Enumerable.Range(1, 4).Select(number => new Lesson(
            "a1-l" + number,
            number,
            "درس " + number,
            "Lektion " + number,
            "هدف",
            new[] { new Video("v" + number, "فيديو " + number, 1800, true) },
            new[] { new Note("قاعدة", new[] { "سطر" }) },
            Enumerable.Range(0, 6).Select(index => new Word("das Wort" + number + index, "كلمة " + index)).ToList(),
            new BookRange(1, 2))).ToList());
        var store = new Store(new MemoryStorage(), new List<Level> { level }, () => new DateTime(2026, 12, 18, 18, 0, 0));
        store.Load();
        var window = new MainWindow(store, new Dictionary<string, List<ReadingText>>(), ".");
        window.Width = 1228;
        window.Height = 691;
        window.Show();
        return (window, store);
    }

    [AvaloniaFact]
    public void A_checkpoint_keeps_its_place_across_a_redraw()
    {
        var (window, store) = Build();
        var level = store.Levels[0];
        var unit = level.Units[0];

        window.Select("levels");
        window.PushForShot("شيك بوينت", ctx => CheckpointView.Build(ctx, level, unit));
        window.CaptureRenderedFrame();

        var key = "checkpoint:" + level.Code + ":" + unit.From;
        Assert.True(window.ContextForTests.ScreenCache.TryGetValue(key, out var before));

        window.ContextForTests.Nav.Refresh();
        window.CaptureRenderedFrame();

        Assert.True(window.ContextForTests.ScreenCache.TryGetValue(key, out var after));
        Assert.Same(before, after);
        window.Close();
    }

    [AvaloniaFact]
    public void A_long_lesson_keeps_the_sitting_he_picked()
    {
        var (window, store) = Build();
        var lesson = store.Levels[0].Lessons[0];
        Assert.True(lesson.Sessions.Count > 1, "the fixture lesson must be long enough to split");

        window.Select("levels");
        window.PushForShot("الدرس", ctx => LessonView.Build(ctx, lesson));
        window.CaptureRenderedFrame();

        var screen = (LessonScreen)window.ContextForTests.ScreenCache["lesson:" + lesson.Id];
        screen.Session = 1;
        window.ContextForTests.Nav.Refresh();
        window.CaptureRenderedFrame();

        var after = (LessonScreen)window.ContextForTests.ScreenCache["lesson:" + lesson.Id];
        Assert.Same(screen, after);
        Assert.Equal(1, after.Session);
        window.Close();
    }

    [AvaloniaFact]
    public void Opening_a_screen_again_starts_it_fresh()
    {
        var (window, store) = Build();
        var lesson = store.Levels[0].Lessons[0];

        window.Select("levels");
        window.PushForShot("الدرس", ctx => LessonView.Build(ctx, lesson));
        window.CaptureRenderedFrame();
        var first = window.ContextForTests.ScreenCache["lesson:" + lesson.Id];

        window.ContextForTests.Nav.Back();
        window.PushForShot("الدرس", ctx => LessonView.Build(ctx, lesson));
        window.CaptureRenderedFrame();
        var second = window.ContextForTests.ScreenCache["lesson:" + lesson.Id];

        Assert.NotSame(first, second);
        window.Close();
    }
}

/// <summary>
/// Switching the appearance rebuilds every screen with the new palette, so no
/// screen built with the old one may be reused.
/// </summary>
public class ThemeTests
{
    [AvaloniaFact]
    public void Switching_the_appearance_throws_away_the_old_screens()
    {
        var level = new Level("A1", "A1", "خط", new List<Lesson>
        {
            new("a1-l1", 1, "درس", "Lektion", "هدف", Array.Empty<Video>(), Array.Empty<Note>(),
                new[] { new Word("das Haus", "البيت") }),
        });
        var store = new Store(new MemoryStorage(), new List<Level> { level }, () => new DateTime(2026, 12, 18, 18, 0, 0));
        store.Load();
        var window = new MainWindow(store, new Dictionary<string, List<ReadingText>>(), ".");
        window.Width = 1228;
        window.Height = 691;
        window.Show();

        window.Select("levels");
        window.PushForShot("الدرس", ctx => Masar.Desktop.Views.LessonView.Build(ctx, level.Lessons[0]));
        window.CaptureRenderedFrame();
        Assert.NotEmpty(window.ContextForTests.ScreenCache);

        store.SetAppearance("dark");
        window.ApplyAppearance();

        Assert.Empty(window.ContextForTests.ScreenCache);
        Assert.True(Palette.Current.IsDark);
        store.SetAppearance("light");
        window.ApplyAppearance();
        Assert.False(Palette.Current.IsDark);
        window.Close();
    }
}
