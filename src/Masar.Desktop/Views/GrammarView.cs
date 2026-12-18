using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// Grammar spaced repetition: one card per rule, with the reason it is due
/// printed under it, and a session of that rule's own items.
/// </summary>
public static class GrammarView
{
    public static Control Build(AppCtx ctx)
    {
        var store = ctx.Store;
        var palette = Palette.Current;
        var cards = Grammar.Cards(store);
        var due = Grammar.DueCards(store);
        var stack = Ui.Col(12);

        stack.Children.Add(Ui.PageHeader(
            "قواعد المراجعة",
            "كل قاعدة كارت بيتجدول من إجاباتك على تمارينها — مش من عدد الدروس",
            due.Count == 0 ? "مفيش قاعدة مستحقة"
                : Text.Counted(due.Count, "قاعدة واحدة مستحقة", "قاعدتين مستحقتين", "قواعد مستحقة", "قاعدة مستحقة")));

        if (cards.Count == 0)
        {
            stack.Children.Add(Ui.Empty("مفيش قواعد هنا", "المحتوى الحالي مفيهوش تمارين على القواعد."));
            return Ui.PageFrom(stack);
        }

        foreach (var card in cards)
        {
            var body = Ui.Col(6);
            body.Children.Add(Ui.Row(10,
                Ui.Ar(card.Label, 14.5, FontWeight.Bold),
                Ui.Spacer(0),
                Ui.Pill(card.Status, card.Due ? Tone.Accent : card.Measured ? Tone.Plain : Tone.Warn, dense: true)));
            body.Children.Add(Ui.Ar(card.Why, 11.5, null, palette.Muted));
            if (card.Card is not null && card.Measured)
                body.Children.Add(Ui.Ar(
                    "الميعاد الجاي: " + Text.ArabicDate(card.Card.Due)
                    + (card.AnswersCount > 0 ? " · " + card.AnswersCount + " إجابة" : string.Empty),
                    11.5, null, palette.Faint));
            body.Children.Add(Ui.Btn("تمرين على القاعدة دي",
                () => ctx.Nav.Push(card.Label, () => RulePracticeView.Build(ctx, card.Rule)),
                card.Due ? BtnKind.Primary : BtnKind.Ghost, small: true));
            stack.Children.Add(Ui.Card(body));
        }

        stack.Children.Add(Ui.Card(Ui.Ar(
            "الكارت بيتحرك بنفس جدول FSRS اللي الكلمات بتستخدمه: قاعدة بتغلط فيها بترجع قريب، "
            + "وقاعدة ماسكة نفسها بتتباعد. «لسه ما اتقاسش» معناها إنك ما جاوبتش على أي تمرين ليها.",
            12, null, palette.Muted)));

        return Ui.PageFrom(stack);
    }
}
