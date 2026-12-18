using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>What his own mistakes say: the lessons he misses most, and the patterns behind them.</summary>
public static class DiagnosisView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var lessons = store.WeakLessonsByMistakes();
        var patterns = store.WeakPatterns();
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader("تحليل الأخطاء",
            "كل سطر هنا جاي من سجل غلطاتك، مش من تقدير.",
            store.Mistakes.Count == 0 ? "مفيش غلطات مسجلة" : store.Mistakes.Count + " غلطة مسجلة"));

        stack.Children.Add(Ui.SectionHead("أضعف الدروس", "مرتبة بعدد الغلطات"));
        if (lessons.Count == 0)
            stack.Children.Add(Ui.Empty("مفيش غلطات لسه", "أول ما تغلط في كلمة، الدرس بتاعها هيظهر هنا."));
        foreach (var (lesson, count) in lessons.Take(10))
        {
            var card = Ui.Card(Ui.Row(10,
                Ui.Pill(count.ToString(), Tone.Warn, dense: true),
                Ui.Ar("الدرس " + lesson.Number + " — " + lesson.Title, 13.5, FontWeight.Bold),
                Ui.Spacer(0),
                Ui.Btn("افتح", () => ctx.Nav.Push("الدرس " + lesson.Number, () => LessonView.Build(ctx, lesson)), BtnKind.Ghost, small: true)));
            stack.Children.Add(card);
        }

        stack.Children.Add(Ui.SectionHead("المواضيع", "نمط الغلطة اللي بيتكرر"));
        if (patterns.Count == 0)
            stack.Children.Add(Ui.Empty("مفيش نمط واضح لسه", "الغلطات لسه قليلة عشان تتجمع في نمط."));
        foreach (var (pattern, count) in patterns)
        {
            var label = Grammar.RuleLabel(pattern) == pattern ? pattern : Grammar.RuleLabel(pattern);
            stack.Children.Add(Ui.Card(Ui.Row(10,
                Ui.Pill(count.ToString(), Tone.Accent, dense: true),
                Ui.Ar(label, 13, FontWeight.SemiBold),
                Ui.Spacer(0),
                Ui.Btn("تمرين", () => ctx.Nav.Push(label, () => RulePracticeView.Build(ctx, pattern)), BtnKind.Ghost, small: true)),
                padding: new Thickness(12, 10)));
        }

        return Ui.PageFrom(stack);
    }
}
