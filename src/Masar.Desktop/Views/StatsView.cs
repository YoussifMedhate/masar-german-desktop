using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>What was measured and nothing else: XP, streak, words, and the week ahead.</summary>
public static class StatsView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        var next7 = Enumerable.Range(0, 7)
            .Select(offset => store.Now.Date.AddDays(offset))
            .Select(day => (Day: day, Count: store.Words.Values.Count(state => state.Due.Date == day)))
            .ToList();

        stack.Children.Add(Ui.PageHeader("الإحصائيات", "كل رقم هنا مقاس من شغلك، مش من وقت فتحك للتطبيق.", "XP والمستوى"));

        var cards = new (string Label, string Value)[]
        {
            ("إجمالي XP", store.Xp.ToString()),
            ("المستوى", store.XpLevel.ToString()),
            ("أيام شغل", store.StudyDays.Count.ToString()),
            ("أيام ورا بعض", store.Streak.ToString()),
            ("كلمات في المراجعة", store.TrackedWords.ToString()),
            ("كلمات ثبتت", store.SettledWords.ToString()),
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        for (var i = 0; i < cards.Length; i++)
        {
            var card = Ui.Card(Ui.Col(4, Ui.Ar(cards[i].Label, 11.5, null, palette.Muted), Ui.Num(cards[i].Value, 18)));
            Grid.SetColumn(card, (i % 3) * 2);
            Grid.SetRow(card, i / 3);
            grid.Children.Add(card);
        }
        grid.RowDefinitions = new RowDefinitions("Auto,10,Auto");
        stack.Children.Add(grid);

        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.Row(10, Ui.Pill("المستوى " + store.XpLevel, Tone.Accent), Ui.Num(store.Xp + " XP", 15), Ui.Spacer(0), Ui.Ar(Xp.NextLine(store.Xp), 11.5, null, palette.Muted)),
            Ui.Bar(Xp.Progress(store.Xp), 7),
            Ui.Ar(Xp.Rule, 11, null, palette.Muted))));

        stack.Children.Add(Ui.SectionHead("اللي جاي في 7 أيام", "عدد الكلمات المستحقة كل يوم"));
        foreach (var (day, count) in next7)
        {
            stack.Children.Add(Ui.Card(Ui.Row(10,
                Ui.Ar(Text.ArabicDate(day), 12.5, FontWeight.SemiBold),
                Ui.Spacer(0),
                Ui.Ar(Text.Counted(count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة"), 11.5, null, palette.Muted),
                Ui.Num(count, 12, FontWeight.Bold, count > 0 ? palette.Accent : palette.Faint)),
                padding: new Thickness(12, 8)));
        }

        stack.Children.Add(Ui.SectionHead("المهارات", "عدد المرات اللي اتدربت فيها"));
        foreach (var (name, label) in new[]
                 {
                     ("production", "إنتاج (تمارين)"),
                     ("listening", "استماع (إملاء)"),
                     ("writing", "كتابة (مهام)"),
                     ("speaking", "كلام (مهام)"),
                 })
            stack.Children.Add(Ui.Card(Ui.Row(10, Ui.Ar(label, 12.5), Ui.Spacer(0), Ui.Num(store.Skill(name), 13, FontWeight.Bold, palette.Accent)),
                padding: new Thickness(12, 8)));

        stack.Children.Add(Ui.Btn("النسخ الاحتياطي", () => ctx.Nav.Push("النسخ الاحتياطي", () => BackupView.Build(ctx)), BtnKind.Ghost, expand: true));
        return Ui.PageFrom(stack);
    }
}
