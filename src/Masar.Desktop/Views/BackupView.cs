using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// One backup file with the date, the version, the counts and a checksum, the
/// last five copies kept beside the progress file, and a restore that writes a
/// copy of the current state first.
/// </summary>
public static class BackupView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var copies = Backup.Copies();
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader("النسخ الاحتياطي",
            "ملف واحد فيه تقدمك كله، والتاريخ، والإصدار، والأعداد، وتوقيع بيتأكد إن الملف سليم.",
            store.LastBackupAt is null ? "لسه ما عملتش نسخة" : "آخر نسخة " + Text.ArabicDate(store.LastBackupAt.Value)));

        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.Ar("نسخة كاملة", 14.5, FontWeight.Bold),
            Ui.Ar("الملف بيتحفظ في المكان اللي تختاره، ونسخة بتتحفظ جنب تقدمك على الجهاز.", 12, null, palette.Muted),
            Ui.Row(8,
                Ui.Btn("اعمل نسخة واحفظها", () => SaveBackup(ctx), BtnKind.Primary),
                Ui.Btn("انسخ للحافظة", () => CopyBackup(ctx), BtnKind.Ghost)))));

        stack.Children.Add(Ui.Card(Ui.Col(8,
            Ui.Ar("استرجاع", 14.5, FontWeight.Bold),
            Ui.Ar("قبل أي استرجاع، التطبيق بيكتب نسخة من اللي عندك دلوقتي، فأي غلطة ترجع منها.", 12, null, palette.Muted),
            Ui.Btn("استرجع من ملف", () => RestoreFromFile(ctx), BtnKind.Ghost))));

        stack.Children.Add(Ui.SectionHead("النسخ اللي على الجهاز", "آخر " + Backup.KeepCopies + " نسخ، والأقدم بيتشال لوحده"));
        if (copies.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش نسخ محفوظة", "أول نسخة تعملها هتظهر هنا."));
        }
        foreach (var copy in copies)
        {
            stack.Children.Add(Ui.Card(Ui.Row(10,
                Ui.Col(2,
                    Ui.Ar(copy.At.ToString("yyyy-MM-dd HH:mm"), 12.5, FontWeight.SemiBold),
                    Ui.Ar(copy.Words + " كلمة · " + copy.Lessons + " درس · " + (copy.Bytes / 1024) + " كيلوبايت", 11, null, palette.Faint)),
                Ui.Spacer(0),
                Ui.Btn("استرجع النسخة دي", () => RestoreCopy(ctx, copy.Name), BtnKind.Ghost, small: true)),
                padding: new Thickness(12, 10)));
        }

        stack.Children.Add(Ui.Card(Ui.Ar(
            "الملف اللي اتغيّر أو ناقص بيترفض برسالة واضحة بدل ما يتطبق نصه، وملفات التقدم القديمة من زرار التصدير لسه بتسترجع.",
            11.5, null, palette.Muted)));

        return Ui.PageFrom(stack);
    }

    private static async void SaveBackup(AppCtx ctx)
    {
        var store = ctx.Store;
        var now = store.Now;
        var text = Backup.Build(store.ExportJson(), now, Text.AppVersion);
        Backup.WriteCopy(text, now);
        store.MarkBackup(now);
        var path = await ctx.Services.SaveText(Backup.FileName(now), text);
        if (path is not null)
        {
            ctx.Services.RevealInExplorer(path);
            ctx.Toast("اتحفظت: " + Path.GetFileName(path));
        }
        else
        {
            ctx.Toast("اتحفظت نسخة على الجهاز. الحفظ في مكان تاني اتلغى.");
        }
        ctx.Nav.Refresh();
    }

    private static void CopyBackup(AppCtx ctx)
    {
        var now = ctx.Store.Now;
        var text = Backup.Build(ctx.Store.ExportJson(), now, Text.AppVersion);
        Backup.WriteCopy(text, now);
        ctx.Store.MarkBackup(now);
        ctx.Services.CopyToClipboard(text);
        ctx.Toast("اتنسخت للحافظة، واتحفظت نسخة على الجهاز.");
        ctx.Nav.Refresh();
    }

    private static async void RestoreFromFile(AppCtx ctx)
    {
        var picked = await ctx.Services.OpenText();
        if (picked is null) return;
        Restore(ctx, picked.Value.Text, Path.GetFileName(picked.Value.Path));
    }

    private static void RestoreCopy(AppCtx ctx, string name) => Restore(ctx, Backup.ReadCopy(name), name);

    private static void Restore(AppCtx ctx, string raw, string label)
    {
        try
        {
            var info = BackupInfo.Parse(raw);
            // A copy of the current state goes down first, so a wrong pick is undoable.
            var now = ctx.Store.Now;
            Backup.WriteCopy(Backup.Build(ctx.Store.ExportJson(), now, Text.AppVersion), now);
            ctx.Store.ImportJson(info.Progress);
            ctx.Toast("اترجع من " + label + " · " + info.Words + " كلمة و" + info.Lessons + " درس.");
            ctx.Nav.Refresh();
        }
        catch (Exception error)
        {
            ctx.Toast("مش هيفتح: " + error.Message);
        }
    }
}
