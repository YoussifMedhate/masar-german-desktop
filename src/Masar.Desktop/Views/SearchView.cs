using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// Search by Arabic meaning or by German, with the normalisation a learner
/// actually types: with or without diacritics, أ/إ/آ for ا, ى for ي, ة for ه,
/// and ä/ö/ü/ß typed as ae/oe/ue/ss.
/// </summary>
public static class SearchView
{
    public static Control Build(AppCtx ctx)
    {
        var palette = Palette.Current;
        var store = ctx.Store;
        var results = new StackPanel { Spacing = 8 };
        var field = Ui.Field("اكتب كلمة بالألماني أو بالعربي");

        void Refresh()
        {
            var query = (field.Text ?? string.Empty).Trim();
            results.Children.Clear();
            if (query.Length == 0)
            {
                results.Children.Add(Ui.Empty("اكتب حاجة فوق", "البحث بيدور في كل الكلمات: الدروس، المواضيع، وكلماتك."));
                return;
            }
            var found = new List<(Lesson Lesson, Word Word)>();
            var seen = new HashSet<string>();
            foreach (var lesson in store.ReviewLessons)
                foreach (var word in lesson.Words)
                {
                    if (!seen.Add(Store.WordKey(word))) continue;
                    if (Export.MatchesSearch(word.De, query) || Export.MatchesSearch(word.Ar, query)
                        || (!string.IsNullOrEmpty(word.Example) && Export.MatchesSearch(word.Example!, query)))
                        found.Add((lesson, word));
                }
            results.Children.Add(Ui.SectionHead(
                found.Count == 0 ? "مفيش نتايج" : Text.Counted(found.Count, "نتيجة واحدة", "نتيجتين", "نتايج", "نتيجة"),
                found.Count == 0 ? "جرّب كلمة أقصر، أو بالعربي بدل الألماني." : "من " + store.ReviewLessons.Count + " درس ومجموعة كلمات"));
            foreach (var (lesson, word) in found.Take(60))
                results.Children.Add(Ui.Card(Ui.Col(4,
                    WordCard.Build(ctx, word, showFavourite: false),
                    Ui.Ar("من: " + lesson.Title, 11, null, palette.Faint)), padding: new Thickness(10)));
        }

        field.TextChanged += (_, _) => Refresh();
        Refresh();

        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("البحث", "بالألماني أو بالعربي، بالتشكيل أو من غيره.", "كل كلمات المسار"));
        stack.Children.Add(Ui.Card(Ui.Col(6, field,
            Ui.Ar("مثال: Stadt، أو شارع، أو Strasse — كلهم بيلاقوا نفس الكلمة.", 11.5, null, palette.Faint))));
        stack.Children.Add(results);
        return Ui.PageFrom(stack);
    }
}
