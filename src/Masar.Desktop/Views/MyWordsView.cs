using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>His own words: added by hand, scheduled like any lesson word.</summary>
public static class MyWordsView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("كلماتي",
            "الكلمات اللي بتضيفها بنفسك بتدخل المراجعة زي أي كلمة، ومن غير حد يومي.",
            store.OwnWords.Count == 0 ? "لسه مفيش كلمات" : Text.Counted(store.OwnWords.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")));

        var german = Ui.Field("الكلمة بالألماني، ومعاها الأداة لو اسم: " + Text.Iso("die Übung"));
        var arabic = Ui.Field("المعنى بالعربي");
        var plural = Ui.Field("الجمع (اختياري): " + Text.Iso("die Übungen"));
        var example = Ui.Field("مثال بالألماني (اختياري)");
        var exampleAr = Ui.Field("ترجمة المثال (اختياري)");

        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("ضيف كلمة", "لو الكلمة موجودة بنفس المعنى مش هتتضاف تاني"),
            german, arabic, plural, example, exampleAr,
            Ui.Btn("ضيف الكلمة", () =>
            {
                var added = store.AddOwnWord(german.Text ?? string.Empty, arabic.Text ?? string.Empty,
                    plural.Text, example.Text, exampleAr.Text);
                ctx.Toast(added ? "اتضافت ودخلت المراجعة." : "مش اتضافت: الكلمة والمعنى موجودين، أو حقل فاضي.");
                ctx.Nav.Refresh();
            }, expand: true))));

        if (store.OwnWords.Count == 0)
        {
            stack.Children.Add(Ui.Empty("لسه مفيش كلمات من عندك", "أي كلمة تقابلها برة الدروس ضيفها هنا وهتدخل المراجعة."));
            return Ui.PageFrom(stack);
        }

        foreach (var word in store.OwnWords.ToList())
        {
            // WordCard is already a card; the remove button goes inside it
            // rather than around it, so the row is not a card in a card.
            stack.Children.Add(WordCard.Build(ctx, word, showFavourite: false, footer: Ui.Btn("شيل الكلمة", () =>
            {
                store.RemoveOwnWord(word);
                ctx.Toast("اتشالت، وجدولها معاها.");
                ctx.Nav.Refresh();
            }, BtnKind.Danger, small: true)));
        }

        return Ui.PageFrom(stack);
    }
}
