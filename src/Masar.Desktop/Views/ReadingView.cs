using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Graded reading and listening texts, with the last result of each.</summary>
public static class ReadingView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        var all = ctx.ReadingTexts.SelectMany(entry => entry.Value).ToList();
        stack.Children.Add(Ui.PageHeader("القراية والسمع",
            "نصوص متدرجة وأسئلة فهم، والنجاح من 60% زي ورقة جوته.",
            all.Count + " نص"));

        foreach (var level in store.Levels)
        {
            if (!ctx.ReadingTexts.TryGetValue(level.Code, out var texts) || texts.Count == 0) continue;
            stack.Children.Add(Ui.SectionHead(level.Code + " — " + level.Title,
                Text.Counted(texts.Count, "نص واحد", "نصين", "نصوص", "نصًا")));
            foreach (var text in texts)
            {
                var result = store.Reading.TryGetValue(text.Id, out var found) ? found : null;
                var body = Ui.Col(4,
                    Ui.Row(10,
                        Ui.Pill(text.KindLabel, text.IsListening ? Tone.Warn : Tone.Accent, dense: true),
                        Ui.Ar(text.Title, 14.5, FontWeight.Bold),
                        Ui.Spacer(0),
                        result is null ? Ui.Spacer(0) : Ui.Pill(result.Label + (result.Passed ? " · نجحت" : " · لسه"), result.Passed ? Tone.Done : Tone.Plain, dense: true)),
                    Ui.De(text.TitleDe, 12, null, palette.Muted),
                    Ui.Ar(Text.Counted(text.Questions.Count, "سؤال واحد", "سؤالين", "أسئلة", "سؤال")
                         + (result is null ? " · لسه ما عملتوش" : " · آخر محاولة " + Text.ArabicDate(result.At)), 11.5, null, palette.Faint));
                var card = Ui.Card(body);
                stack.Children.Add(Ui.Clickable(card, () => ctx.Nav.Push(text.Title, () => ReadingTextView.Build(ctx, text))));
            }
        }

        stack.Children.Add(Ui.Card(Ui.Ar(ReadingCopy.PassRule, 11.5, null, palette.Muted)));
        return Ui.PageFrom(stack);
    }
}
