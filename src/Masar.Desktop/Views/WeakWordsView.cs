using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Words he has got wrong at least once, worst first, from the schedule itself.</summary>
public static class WeakWordsView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var words = store.WeakWords();
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("كلماتي الضعيفة",
            "مرتبة بعدد الغلطات. المصدر هو جدول المراجعة، فالصفحة دي ما بتختلفش معاه.",
            words.Count == 0 ? "مفيش كلمات ضعيفة" : Text.Counted(words.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")));

        if (words.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش كلمات ضعيفة", "أول ما تغلط في كلمة، هتظهر هنا."));
            return Ui.PageFrom(stack);
        }

        foreach (var entry in words)
        {
            stack.Children.Add(Ui.Card(Ui.Col(4,
                WordCard.Build(ctx, entry.Word, showFavourite: false),
                Ui.Row(10,
                    Ui.Ar("غلط " + entry.State.Wrong + " مرة · صح " + entry.State.Right + " مرة", 11.5, null, palette.Muted),
                    Ui.Spacer(0),
                    Ui.Ar("من: " + entry.Lesson.Title, 11, null, palette.Faint))), padding: new Thickness(10)));
        }
        return Ui.PageFrom(stack);
    }
}
