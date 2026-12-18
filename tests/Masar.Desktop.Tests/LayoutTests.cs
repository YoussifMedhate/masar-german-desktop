using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Masar.Core;
using Masar.Desktop;
using Xunit;

namespace Masar.Desktop.Tests;

/// <summary>
/// The layout checks that stand in for looking at the window on his laptop: at
/// 125% Windows scaling a 1920x1080 screen is about 1228x691 in the units the
/// app lays out in, and the smallest window the app allows is 900x600. Every
/// screen must fit inside both without being cut off.
/// </summary>
public class LayoutTests
{
    private static readonly string[] Sections =
    {
        "home", "plan", "levels", "review", "grammar", "passport", "reading",
        "words", "search", "shadow", "pairs", "stats", "settings",
    };

    private static (MainWindow Window, Store Store) BuildWindow(double width, double height)
    {
        var levels = new List<Level>
        {
            new("A1", "A1 — البداية", "من أول حرف لحد امتحان A1 كامل.",
                Enumerable.Range(1, 6).Select(number => new Lesson(
                    "a1-l" + number,
                    number,
                    "درس " + number,
                    "Lektion " + number,
                    "هدف الدرس " + number,
                    new[] { new Video("v" + number, "فيديو الدرس " + number, 900, true) },
                    new[] { new Note("قاعدة", new[] { "سطر الشرح الأول", "سطر الشرح التاني" }) },
                    Enumerable.Range(0, 8).Select(index => new Word(
                        "das Wort" + number + index,
                        "كلمة " + number + " " + index,
                        example: "Das ist das Wort" + number + index + ".",
                        exampleAr: "دي كلمة.",
                        plural: "die Wörter",
                        ipa: "/vɔʁt/")).ToList(),
                    new BookRange(1, 2))).ToList()),
        };

        var store = new Store(new MemoryStorage(), levels, () => new DateTime(2026, 12, 18, 18, 0, 0));
        store.Load();
        store.CompleteLesson(levels[0].Lessons[0], levels[0].Lessons[0].Words.Take(4), Array.Empty<Word>());
        foreach (var word in levels[0].Lessons[0].Words)
            store.Words[Store.WordKey(word)] = new WordState(1, new DateTime(2026, 12, 17), 2, 0);
        store.SetNote(levels[0].Lessons[0].Id, "ملاحظة على الدرس.");

        var window = new MainWindow(store, new Dictionary<string, List<ReadingText>>(), ".");
        window.Width = width;
        window.Height = height;
        window.Show();
        return (window, store);
    }

    private static IEnumerable<Control> Descendants(Visual root)
    {
        foreach (var child in root.GetVisualChildren())
        {
            if (child is Control control) yield return control;
            foreach (var deeper in Descendants(child)) yield return deeper;
        }
    }

    [AvaloniaTheory]
    [InlineData(1228, 691)]
    [InlineData(900, 600)]
    public void No_screen_needs_horizontal_scrolling(double width, double height)
    {
        var (window, _) = BuildWindow(width, height);
        foreach (var section in Sections)
        {
            window.Select(section);
            window.CaptureRenderedFrame();
            var page = Descendants(window).OfType<ScrollViewer>().FirstOrDefault(view => view.Content is PageFrame);
            Assert.NotNull(page);
            Assert.True(
                page!.Extent.Width <= page.Viewport.Width + 1,
                section + " needs " + page.Extent.Width + " but the window gives " + page.Viewport.Width);
        }
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(1228, 691)]
    [InlineData(900, 600)]
    public void Every_sidebar_section_is_reachable_without_scrolling(double width, double height)
    {
        var (window, _) = BuildWindow(width, height);
        window.Select("home");
        window.CaptureRenderedFrame();

        var sidebar = Descendants(window).OfType<ScrollViewer>().First(view => view.Content is StackPanel panel && panel.Children.Count == 13);
        Assert.True(
            sidebar.Extent.Height <= sidebar.Viewport.Height + 1,
            "the sidebar needs " + sidebar.Extent.Height + " but only " + sidebar.Viewport.Height + " is shown");
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("words")]
    [InlineData("search")]
    public void Word_lists_are_not_a_card_inside_a_card(string section)
    {
        var (window, store) = BuildWindow(1228, 691);
        store.AddOwnWord("die Übung", "التمرين");
        window.Select(section);
        window.CaptureRenderedFrame();

        foreach (var card in Descendants(window).OfType<Border>().Where(border => border.Classes.Contains("card")))
        {
            var parent = card.GetVisualParent();
            while (parent is not null)
            {
                if (parent is Border outer && outer.Classes.Contains("card"))
                    Assert.Fail("a word row is drawn as a card inside another card");
                parent = parent.GetVisualParent();
            }
        }
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(1228, 691)]
    [InlineData(900, 600)]
    public void Every_pushed_screen_fits_too(double width, double height)
    {
        var (window, store) = BuildWindow(width, height);
        var lesson = store.Levels[0].Lessons[0];

        var screens = new (string Name, Func<Control> Build)[]
        {
            ("lesson", () => Masar.Desktop.Views.LessonView.Build(window.ContextForTests, lesson)),
            ("level", () => Masar.Desktop.Views.LevelView.Build(window.ContextForTests, store.Levels[0])),
            ("passport", () => Masar.Desktop.Views.PassportView.Build(window.ContextForTests)),
            ("themes", () => Masar.Desktop.Views.ThemesView.Build(window.ContextForTests, store.Levels[0])),
            ("backup", () => Masar.Desktop.Views.BackupView.Build(window.ContextForTests)),
        };

        foreach (var (name, build) in screens)
        {
            window.Select("home");
            window.PushForShot(name, _ => build());
            window.CaptureRenderedFrame();
            var page = Descendants(window).OfType<ScrollViewer>().FirstOrDefault(view => view.Content is PageFrame);
            Assert.NotNull(page);
            Assert.True(
                page!.Extent.Width <= page.Viewport.Width + 1,
                name + " needs " + page.Extent.Width + " but the window gives " + page.Viewport.Width);
        }
        window.Close();
    }

    [Fact]
    public void Book_range_numbers_keep_their_order()
    {
        var label = new BookRange(1, 2).Label;

        // The numbers and the dash sit in one left-to-right run, so the range
        // cannot print as 2–1 inside the Arabic line.
        Assert.Contains("\u2066", label);
        Assert.Contains("1–2", label);
    }
}
