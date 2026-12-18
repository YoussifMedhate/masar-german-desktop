using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// The review tab: what is due, the grammar cards due beside it, the new words
/// the day allows, and how each word's date is worked out.
/// </summary>
public static class ReviewView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var dueAll = store.DueQueue(store.ReviewLessons);
        var due = dueAll.Count > store.SessionCap ? dueAll.GetRange(0, store.SessionCap) : dueAll;
        var fresh = store.NewQueue(store.ReviewLessons);
        var tracked = store.TrackedWords;
        var next = store.NextDue(store.ReviewLessons);
        var grammarDue = Grammar.DueCards(store);
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(
            "المراجعة",
            "الكلمات بترجعلك قبل ما تنساها",
            dueAll.Count == 0 ? "مفيش حاجة مستحقة"
                : Text.Counted(dueAll.Count, "كلمة واحدة مستحقة", "كلمتين مستحقين", "كلمات مستحقة", "كلمة مستحقة")));

        var head = Ui.Col(10);
        head.Children.Add(Ui.Ar(
            due.Count == 0 ? "كل حاجة في ميعادها"
            : due.Count == 1 ? "عندك كلمة واحدة مستحقة النهاردة"
            : due.Count == 2 ? "عندك كلمتين مستحقين النهاردة"
            : "عندك " + Text.Counted(due.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة") + " مستحقة النهاردة",
            15, FontWeight.Bold));
        head.Children.Add(Ui.Ar(
            due.Count == 0
                ? (tracked == 0 ? "خلص أول درس، وكلماته هتدخل الجدول." : "اللي جاي: " + (next is null ? "مفيش" : Text.When(next.Value, store.Now)))
                : "كل إجابة بتحدد ميعاد الكلمة الجاي.",
            12.5, null, palette.Muted));
        if (due.Count > 0)
            head.Children.Add(Ui.Btn("ابدأ المراجعة",
                () => ctx.Nav.Push("جلسة مراجعة", () => ReviewSessionView.Build(ctx, due)), expand: true));
        stack.Children.Add(Ui.Card(head));

        var grammar = Ui.Col(8,
            Ui.Row(10,
                Ui.Ar("قواعد مستحقة", 13.5, FontWeight.Bold),
                Ui.Spacer(0),
                Ui.Ar(grammarDue.Count == 0 ? "مفيش قاعدة مستحقة"
                    : Text.Counted(grammarDue.Count, "قاعدة واحدة", "قاعدتين", "قواعد", "قاعدة"), 12, null, palette.Muted)),
            Ui.Ar("كل قاعدة ليها كارت بيتجدول من إجاباتك على تمارينها، والكارت بيقول سبب استحقاقه.", 11.5, null, palette.Muted),
            Ui.Btn("افتح قواعد المراجعة", () => ctx.Nav.Show("القواعد", () => GrammarView.Build(ctx)), BtnKind.Ghost, expand: true));
        stack.Children.Add(Ui.Card(grammar));

        if (fresh.Count > 0)
        {
            var freshCard = Ui.Col(8,
                Ui.Row(10,
                    Ui.Ar("كلمات جديدة النهاردة", 13.5, FontWeight.Bold),
                    Ui.Spacer(0),
                    Ui.Ar(fresh.Count + " من " + store.NewCardsPerDay, 12, null, palette.Muted)),
                Ui.Ar("حد " + Text.Counted(store.NewCardsPerDay, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")
                      + " جديدة في اليوم، عشان الجلسة تفضل قصيرة. تقدر تغيّره من الإعدادات.", 11.5, null, palette.Muted));
            var all = new List<DueWord>(due);
            all.AddRange(fresh);
            freshCard.Children.Add(Ui.Btn("ابدأ بـ" + Text.Counted(fresh.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة") + " جديدة",
                () => ctx.Nav.Push("جلسة مراجعة", () => ReviewSessionView.Build(ctx, all)), BtnKind.Ghost, expand: true));
            stack.Children.Add(Ui.Card(freshCard));
        }

        if (due.Count > 0)
        {
            stack.Children.Add(Ui.SectionHead("المستحق النهاردة", "من غير ما تبانلك الإجابة"));
            foreach (var row in Grouped(due))
            {
                stack.Children.Add(Ui.Card(Ui.Row(10,
                    Ui.Pill(row.Count.ToString(), Tone.Plain, dense: true),
                    Ui.Ar("الدرس " + row.Number + " — " + row.Title, 13.5, FontWeight.Bold)),
                    padding: new Thickness(12, 10)));
            }
            stack.Children.Add(Ui.Ar("الكلمات نفسها مخفية لحد ما تبدأ الجلسة، عشان تفتكرها من دماغك مش من الشاشة.", 12, null, palette.Faint));
        }

        stack.Children.Add(Ui.SectionHead("إزاي ميعاد كل كلمة بيتحدد", "مفيش جدول واحد للكل — كل كلمة ليها ميعادها"));
        var rules = Ui.Col(8);
        foreach (var line in new[]
                 {
                     "كل كلمة بتاخد ميعادها لوحدها على حسب إجاباتك عليها.",
                     "كلمة بتجاوب عليها صح كل مرة بتبعد: بكرة، بعدين كام يوم، بعدين أسابيع.",
                     "كلمة صعبة عليك بتفضل قريبة، لحد ما تثبت.",
                     "لو غلطت في كلمة، بترجعلك في نفس الجلسة بعد 10 دقايق.",
                 })
            rules.Children.Add(Ui.Ar("• " + line, 12.5, null, palette.Muted));
        stack.Children.Add(Ui.Card(rules));

        return Ui.PageFrom(stack);
    }

    private static List<(int Number, string Title, int Count)> Grouped(IReadOnlyList<DueWord> due)
    {
        var byLesson = new Dictionary<string, (int Number, string Title, int Count)>();
        foreach (var entry in due)
        {
            var id = entry.Lesson.Id;
            byLesson[id] = byLesson.TryGetValue(id, out var existing)
                ? (existing.Number, existing.Title, existing.Count + 1)
                : (entry.Lesson.Number, entry.Lesson.Title, 1);
        }
        var list = byLesson.Values.ToList();
        list.Sort((a, b) => a.Number.CompareTo(b.Number));
        return list;
    }
}
