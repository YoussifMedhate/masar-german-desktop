using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop;

/// <summary>One word as every screen shows it: German, meaning, IPA, the example, the grammar facts.</summary>
public static class WordCard
{
    public static Control Build(AppCtx ctx, Word word, bool showFavourite = true, bool showSpeak = true, Control? footer = null)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var stack = Ui.Col(3);

        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        var german = Ui.De(word.De, 14.5, FontWeight.Bold);
        head.Children.Add(german);
        if (showSpeak)
        {
            var speak = Ui.Btn("اسمع", () =>
            {
                if (!ctx.Services.Say(word.Speakable)) ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
            }, BtnKind.Quiet, small: true);
            Grid.SetColumn(speak, 1);
            head.Children.Add(speak);
        }
        if (showFavourite)
        {
            var favourite = store.IsFavourite(word);
            var star = Ui.Btn(favourite ? "★" : "☆", () =>
            {
                store.ToggleFavourite(word);
                ctx.Nav.Refresh();
            }, BtnKind.Quiet, small: true);
            Grid.SetColumn(star, 2);
            head.Children.Add(star);
        }
        stack.Children.Add(head);

        stack.Children.Add(Ui.Ar(word.Ar, 13, null, palette.Muted));
        if (!string.IsNullOrWhiteSpace(word.Ipa)) stack.Children.Add(Ui.Ipa(word.Ipa));
        if (!string.IsNullOrEmpty(word.Example))
        {
            stack.Children.Add(Ui.De(word.Example, 12, null, palette.AccentInk));
            if (!string.IsNullOrEmpty(word.ExampleAr)) stack.Children.Add(Ui.Ar(word.ExampleAr, 11.5, null, palette.Faint));
        }
        foreach (var detail in word.Details) stack.Children.Add(Ui.Ar(detail, 11.5, null, palette.Muted));
        foreach (var phrase in word.Redemittel) stack.Children.Add(Ui.De(phrase, 11.5, null, palette.Faint));
        if (footer is not null)
        {
            stack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(palette.Border) });
            stack.Children.Add(footer);
        }

        return Ui.Card(stack, padding: new Thickness(12, 10));
    }
}
