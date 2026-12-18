using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>Shadowing: sentences with their Arabic beside them, read aloud to repeat after.</summary>
public static class ShadowView
{
    public static Control Build(AppCtx ctx, string? levelCode = null)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var level = levelCode is null ? store.ActiveLevelData : store.LevelByCode(levelCode);
        var sentences = (level?.Lessons ?? store.Lessons.ToList())
            .SelectMany(lesson => lesson.Words)
            .Where(word => !string.IsNullOrEmpty(word.Example) && !string.IsNullOrEmpty(word.ExampleAr))
            .GroupBy(word => word.Example)
            .Select(group => group.First())
            .Take(15)
            .ToList();

        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("الترديد",
            "اسمع الجملة، وقولها بصوت عالي بعدها. الترديد بيبني النطق من غير ما تفكر.",
            (level?.Code ?? "كل المستويات") + " · " + sentences.Count + " جملة"));

        if (sentences.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش جمل هنا", "اختار مستوى فيه كلمات بجُمل."));
            return Ui.PageFrom(stack);
        }

        foreach (var word in sentences)
        {
            var body = Ui.Col(6,
                Ui.De(word.Example, 14, FontWeight.SemiBold),
                Ui.Ar(word.ExampleAr, 12.5, null, palette.Muted),
                Ui.Row(8,
                    Ui.Btn("اسمع", () =>
                    {
                        if (!ctx.Services.Say(word.Example!)) ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
                    }, BtnKind.Ghost, small: true),
                    Ui.Btn("اسمع الكلمة", () =>
                    {
                        if (!ctx.Services.Say(word.De)) ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
                    }, BtnKind.Quiet, small: true)));
            stack.Children.Add(Ui.Card(body));
        }

        return Ui.PageFrom(stack);
    }
}
