using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Themed vocabulary packs: reviewable words that belong to no lesson.</summary>
public static class ThemesView
{
    public static Control Build(AppCtx ctx, Level level)
    {
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("مواضيع الكلمات",
            "كلمات مش مربوطة بدرس: بتدخل المراجعة والتمرين، ومش بتتحسب في تقدم الدروس.",
            level.Code + " · " + level.Packs.Sum(pack => pack.Words.Count) + " كلمة"));

        if (level.Packs.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش مواضيع", "ملف الكلمات الإضافية مفيهوش مواضيع للمستوى ده."));
            return Ui.PageFrom(stack);
        }

        foreach (var pack in level.Packs)
        {
            var known = pack.Words.Count(word => ctx.Store.Words.ContainsKey(Store.WordKey(word)));
            var body = Ui.Col(6,
                Ui.Row(10,
                    Ui.Ar(pack.Title, 14.5, FontWeight.Bold),
                    Ui.Spacer(0),
                    Ui.Pill(pack.Words.Count + " كلمة", Tone.Plain, dense: true)),
                Ui.Ar(known == 0 ? "لسه ما دخلتش المراجعة" : known + " كلمة دخلت المراجعة", 11.5, null, palette.Muted),
                Ui.Row(8,
                    Ui.Btn("افتح الكلمات", () => ctx.Nav.Push(pack.Title, () => PackView.Build(ctx, pack)), BtnKind.Ghost, small: true),
                    Ui.Btn("تمرين", () => ctx.Nav.Push(pack.Title + " · تمرين",
                        () => new ExerciseRunner(ctx, pack.Title, Practice.Build(pack, new Random()), "خلصت")), BtnKind.Ghost, small: true)));
            stack.Children.Add(Ui.Card(body));
        }

        return Ui.PageFrom(stack);
    }
}

/// <summary>One themed pack's words.</summary>
public static class PackView
{
    public static Control Build(AppCtx ctx, Lesson pack)
    {
        var stack = Ui.Col(10);
        stack.Children.Add(Ui.PageHeader(pack.Title, pack.Goal, pack.Words.Count + " كلمة"));
        stack.Children.Add(Ui.Btn("تمرين إنتاج على الكلمات دي",
            () => ctx.Nav.Push(pack.Title, () => new ExerciseRunner(ctx, pack.Title, Practice.Build(pack, new Random()), "خلصت")),
            expand: true));
        foreach (var word in pack.Words) stack.Children.Add(WordCard.Build(ctx, word));
        return Ui.PageFrom(stack);
    }
}
