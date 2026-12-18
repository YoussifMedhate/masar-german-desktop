using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>The words he starred, in lesson order.</summary>
public static class FavouritesView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var words = store.FavouriteWords();
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("المفضلة",
            "الكلمات اللي علّمتها بنجمة، في ترتيب الدروس.",
            words.Count == 0 ? "لسه مفيش كلمات" : Text.Counted(words.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")));
        if (words.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش مفضلة", "دوس النجمة جنب أي كلمة في الدرس وهتظهر هنا."));
            return Ui.PageFrom(stack);
        }
        foreach (var entry in words) stack.Children.Add(WordCard.Build(ctx, entry.Word));
        return Ui.PageFrom(stack);
    }
}
