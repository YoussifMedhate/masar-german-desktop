using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Every level, with its progress, and the button that opens it.</summary>
public static class LevelsView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("المستويات", "A1 ثم A2 ثم B1 — كل مستوى دروسه وكلماته لوحده", "اختر مستواك"));

        foreach (var level in store.Levels) stack.Children.Add(LevelCard(ctx, level));

        stack.Children.Add(Ui.Card(Ui.Ar(
            "تقدمك وكلماتك محفوظة لكل مستوى لوحده، والمراجعة بتجمع كلمات المستويات اللي بدأتها كلها.",
            12.5, null, palette.Muted)));
        return Ui.PageFrom(stack);
    }

    private static Control LevelCard(AppCtx ctx, Level level)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var done = store.DoneCount(level.Lessons);
        var active = store.ActiveLevel == level.Code;
        var body = Ui.Col(8);

        body.Children.Add(Ui.Row(10,
            Ui.Pill(level.Code, active ? Tone.Accent : Tone.Plain),
            Ui.Ar(level.Title, 15.5, FontWeight.Bold),
            active ? Ui.Pill("مستواك الحالي", Tone.Done, dense: true) : Ui.Spacer(0)));

        body.Children.Add(Ui.Ar(level.Line, 12.5, null, palette.Muted));

        var progress = level.Lessons.Count == 0 ? 0 : done / (double)level.Lessons.Count;
        body.Children.Add(Ui.BarRow(progress, done + "/" + level.Lessons.Count));

        body.Children.Add(Ui.Ar(
            Text.Counted(level.Lessons.Count, "درس واحد", "درسين", "دروس", "درسًا") + " · "
            + Text.Counted(level.VideoCount, "فيديو واحد", "فيديوهين", "فيديوهات", "فيديو") + " · "
            + Text.Counted(level.WordCount, "كلمة واحدة", "كلمتين", "كلمات", "كلمة"),
            11.5, null, palette.Faint));

        body.Children.Add(Ui.Btn(
            done > 0 ? "كمّل المستوى" : "ابدأ المستوى",
            () =>
            {
                store.SetActiveLevel(level.Code);
                ctx.Nav.Push(level.Title, () => LevelView.Build(ctx, level));
            },
            active ? BtnKind.Primary : BtnKind.Ghost,
            expand: true));

        return Ui.Card(body);
    }
}
