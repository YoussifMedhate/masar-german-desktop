using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Everything he can change, plus the export, the backup and the reminder.</summary>
public static class SettingsView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var lessons = store.Levels.SelectMany(level => level.Lessons).ToList();
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader("الإعدادات", "المظهر، المراجعة، تقدمك، والنسخ الاحتياطي.", "الإصدار " + Text.AppVersion));

        // Appearance.
        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("المظهر", "زي مسار: فاتح أو داكن أو حسب النظام"),
            Ui.Row(8,
                Choice("حسب النظام", store.Appearance == "system", () => SetAppearance(ctx, "system")),
                Choice("فاتح", store.Appearance == "light", () => SetAppearance(ctx, "light")),
                Choice("داكن", store.Appearance == "dark", () => SetAppearance(ctx, "dark"))))));

        // New cards and the session cap.
        var newRow = Ui.Row(6);
        foreach (var choice in Store.NewCardChoices)
            newRow.Children.Add(Choice(choice.ToString(), store.NewCardsPerDay == choice, () =>
            {
                store.SetNewCardsPerDay(choice);
                ctx.Nav.Refresh();
            }));
        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("كلمات جديدة في اليوم", "دلوقتي " + Text.Counted(store.NewCardsPerDay, "كلمة واحدة", "كلمتين", "كلمات", "كلمة")
                + " جديدة في اليوم. لو المستحق أكتر، الباقي بيستنى لبكرة."),
            newRow)));

        var capRow = Ui.Row(6);
        foreach (var choice in Store.SessionCapChoices)
            capRow.Children.Add(Choice(choice.ToString(), store.SessionCap == choice, () =>
            {
                store.SetSessionCap(choice);
                ctx.Nav.Refresh();
            }));
        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("حجم جلسة المراجعة", "دلوقتي " + store.SessionCap + " كارت في الجلسة. لو المستحق أكتر، الباقي بيستنى في جلسة تانية."),
            capRow)));

        // Shortcuts to his words.
        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.SectionHead("كلماتي", store.OwnWords.Count == 0 ? "لسه ما ضفتش كلمات" : Text.Counted(store.OwnWords.Count, "كلمة واحدة", "كلمتين", "كلمات", "كلمة") + " من عندك"),
            Ui.Row(8,
                Ui.Btn("كلماتي", () => ctx.Nav.Show("كلماتي", () => MyWordsView.Build(ctx)), BtnKind.Ghost, small: true),
                Ui.Btn("البحث", () => ctx.Nav.Show("البحث", () => SearchView.Build(ctx)), BtnKind.Ghost, small: true),
                Ui.Btn("المفضلة (" + store.FavouriteCount + ")", () => ctx.Nav.Push("المفضلة", () => FavouritesView.Build(ctx)), BtnKind.Ghost, small: true),
                Ui.Btn("كلماتي الضعيفة (" + store.WeakWords().Count + ")", () => ctx.Nav.Push("كلماتي الضعيفة", () => WeakWordsView.Build(ctx)), BtnKind.Ghost, small: true)))));

        // Progress.
        var progress = Ui.Col(6);
        foreach (var (label, value) in new (string, string)[]
                 {
                     ("دروس خلصتها", store.DoneCount(lessons) + "/" + lessons.Count),
                     ("كلمات في المراجعة", store.TrackedWords.ToString()),
                     ("كلمات ثابتة", store.SettledWords.ToString()),
                     ("أيام شغل", store.StudyDays.Count.ToString()),
                     ("XP", store.Xp + " · المستوى " + store.XpLevel),
                 })
            progress.Children.Add(Ui.Row(10, Ui.Ar(label, 12.5), Ui.Spacer(0), Ui.Num(value, 12.5, FontWeight.Bold, palette.Accent)));
        progress.Children.Add(Ui.Row(8,
            Ui.Btn("صدّر تقدمي لملف", () => ExportProgress(ctx), BtnKind.Ghost, small: true),
            Ui.Btn("انسخ تقدمي", () => CopyProgress(ctx), BtnKind.Ghost, small: true),
            Ui.Btn("استورد", () => ImportProgress(ctx), BtnKind.Ghost, small: true),
            Ui.Btn("صدّر الكلمات لـ Anki", () => ExportAnki(ctx), BtnKind.Ghost, small: true)));
        progress.Children.Add(Ui.Btn("امسح تقدمي", () => Reset(ctx), BtnKind.Danger, small: true));
        stack.Children.Add(Ui.Card(progress));

        // Backup.
        stack.Children.Add(Ui.Card(Ui.Col(6,
            Ui.SectionHead("النسخ الاحتياطي", store.LastBackupAt is null ? "لسه ما عملتش نسخة" : "آخر نسخة " + Text.ArabicDate(store.LastBackupAt.Value)),
            Ui.Btn("افتح النسخ الاحتياطي", () => ctx.Nav.Push("النسخ الاحتياطي", () => BackupView.Build(ctx)), BtnKind.Ghost, small: true))));

        // Reminder.
        var time = Ui.Field("19:00", ctx.Settings.ReminderTime);
        var installed = ctx.Services.ReminderInstalled();
        stack.Children.Add(Ui.Card(Ui.Col(6,
            Ui.SectionHead("تذكير يومي", "على ويندوز التذكير بيتسجل في Task Scheduler، فالبرنامج بيفتح لوحده في الميعاد."),
            Ui.Row(8, Ui.Ar("الميعاد", 12.5), time,
                Ui.Btn("فعّل", () =>
                {
                    // A typo in the time must say so, not take the screen down.
                    if (!Text.TryParseClock(time.Text, out var at))
                    {
                        ctx.Toast("الوقت مش مفهوم. اكتبه بالشكل 19:00.");
                        return;
                    }
                    var ok = ctx.Services.SetReminder(at, true);
                    ctx.Settings.ReminderTime = at.ToString(@"hh\:mm");
                    ctx.Settings.ReminderEnabled = ok;
                    ctx.Settings.Save();
                    ctx.Toast(ok ? "اتسجل تذكير يومي الساعة " + ctx.Settings.ReminderTime + "." : "مقدرناش نسجل التذكير على الجهاز ده.");
                    ctx.Nav.Refresh();
                }, BtnKind.Primary, small: true),
                Ui.Btn("شيل التذكير", () =>
                {
                    ctx.Services.SetReminder(TimeSpan.Zero, false);
                    ctx.Settings.ReminderEnabled = false;
                    ctx.Settings.Save();
                    ctx.Toast("اتشال التذكير.");
                    ctx.Nav.Refresh();
                }, BtnKind.Ghost, small: true)),
            Ui.Ar(installed ? "التذكير مسجل دلوقتي على الجهاز." : "التذكير مش مسجل على الجهاز دلوقتي.", 11.5, null, palette.Muted))));

        // Videos.
        stack.Children.Add(Ui.Card(Ui.Col(6,
            Ui.SectionHead("فيديوهات المستويات", "كل مستوى من بلاي ليست Shehata Deutsch الخاصة بيه — محمد شحاته، شرح عربي من الصفر."),
            Ui.Row(8,
                Ui.Btn("بلاي ليست A1", () => ctx.Services.OpenUrl("https://www.youtube.com/playlist?list=PLOLEcgfCxrf-_aFPd2gnBsHfA066_Ka0M"), BtnKind.Ghost, small: true)))));

        // About.
        stack.Children.Add(Ui.Card(Ui.Col(4,
            Ui.SectionHead("عن التطبيق", "مسار ألماني — تعلم الألمانية من الصفر بالعربي"),
            Ui.Ar("التطبيق فيه " + store.Levels.Count + " مستويات: " + string.Join(" / ", store.Levels.Select(level => level.Code))
                + ". كل مستوى دروسه وكلماته في ملف واحد، وتقدمك في ملف واحد على جهازك، ومفيش حساب ولا سيرفر.", 11.5, null, palette.Muted),
            Ui.Ar("الإصدار " + Text.AppVersion + " · رخصة MIT · يوسف مدحت", 11.5, null, palette.Faint))));

        return Ui.PageFrom(stack);
    }

    private static Control Choice(string label, bool selected, Action onClick) =>
        Ui.Btn(label, onClick, selected ? BtnKind.Primary : BtnKind.Ghost, small: true);

    private static void SetAppearance(AppCtx ctx, string value)
    {
        ctx.Store.SetAppearance(value);
        ctx.ApplyTheme();
    }

    private static async void ExportProgress(AppCtx ctx)
    {
        var path = await ctx.Services.SaveText("masar-german-progress.json", ctx.Store.ExportJson());
        ctx.Toast(path is null ? "اتلغى الحفظ." : "اتحفظ: " + Path.GetFileName(path));
    }

    private static void CopyProgress(AppCtx ctx)
    {
        ctx.Services.CopyToClipboard(ctx.Store.ExportJson());
        ctx.Toast("اتنسخ تقدمك. الصقه في أي مكان تحبه.");
    }

    private static async void ImportProgress(AppCtx ctx)
    {
        var picked = await ctx.Services.OpenText();
        if (picked is null) return;
        try
        {
            var peek = Store.Peek(picked.Value.Text);
            ctx.Store.ImportJson(picked.Value.Text);
            ctx.Toast("اتسجل تقدمك: " + peek.Words + " كلمة و" + peek.Lessons + " درس.");
            ctx.Nav.Refresh();
        }
        catch (Exception error)
        {
            ctx.Toast("النص مش صالح: " + error.Message);
        }
    }

    private static async void ExportAnki(AppCtx ctx)
    {
        var count = Export.AnkiNoteCount(ctx.Store);
        if (count == 0)
        {
            ctx.Toast("مفيش كلمات تتصدّر لسه.");
            return;
        }
        var path = await ctx.Services.SaveText(Export.AnkiFileName, Export.AnkiExport(ctx.Store));
        ctx.Toast(path is null ? "اتلغى الحفظ." : "اتحفظ " + count + " كارت في: " + Path.GetFileName(path));
    }

    private static void Reset(AppCtx ctx)
    {
        var now = ctx.Store.Now;
        Backup.WriteCopy(Backup.Build(ctx.Store.ExportJson(), now, Text.AppVersion), now);
        ctx.Store.Reset();
        ctx.Toast("اتمسح. خدت نسخة من اللي كان عندك الأول، فتقدمك مش ضايع.");
        ctx.Nav.Refresh();
    }
}
