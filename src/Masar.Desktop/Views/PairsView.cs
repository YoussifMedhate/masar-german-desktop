using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>
/// Minimal pairs: eight word pairs that differ by one sound. One is played, he
/// picks which he heard, and the difference is explained either way.
/// </summary>
public static class PairsView
{
    public static Control Build(AppCtx ctx) => ctx.Cached("pairs", () => new PairsScreen(ctx)).Build();
}

internal sealed class PairsScreen
{
    private readonly AppCtx _ctx;
    private readonly List<(MinimalPair Pair, bool IsA)> _rounds;
    private int _index;
    private bool? _pickedA;
    private int _right;

    public PairsScreen(AppCtx ctx)
    {
        _ctx = ctx;
        var random = new Random();
        _rounds = Pairs.Minimal.OrderBy(_ => random.Next()).Select(pair => (pair, random.Next(2) == 0)).ToList();
    }

    private MinimalPair Current => _rounds[_index].Pair;

    public Control Build()
    {
        var palette = Palette.Current;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("أزواج متشابهة",
            "كلمتين بينهم صوت واحد. اسمع واحدة، واختار اللي سمعته.",
            "الجولة " + (_index + 1) + " من " + _rounds.Count));

        if (_pickedA is not null)
        {
            var isA = _rounds[_index].IsA;
            var heard = isA ? Current.A : Current.B;
            var got = (_pickedA.Value == isA);
            stack.Children.Add(Ui.Card(Ui.Col(4,
                Ui.Ar(got ? "صح، اللي سمعته " + heard + "." : "لأ، اللي سمعته " + heard + ".",
                    13.5, FontWeight.Bold, got ? palette.DoneFg : palette.Warn),
                Ui.Ar(Current.Why, 12.5, null, palette.Muted)),
                background: got ? palette.DoneBg : palette.WarnSoft));
            stack.Children.Add(Ui.Btn(_index + 1 >= _rounds.Count ? "شوف النتيجة" : "الجولة اللي بعدها", Next, expand: true));
        }
        else
        {
            stack.Children.Add(Ui.Card(Ui.Col(8,
                Ui.Ar("اسمع الكلمة، وبعدين اختار", 12.5, null, palette.Muted),
                Ui.Btn("اسمع", () =>
                {
                    var word = _rounds[_index].IsA ? Current.A : Current.B;
                    if (!_ctx.Services.Say(word)) _ctx.Toast("مفيش صوت ألماني على الجهاز ده.");
                }, BtnKind.Primary))));
            stack.Children.Add(Pick(Current.A, Current.AAr, true));
            stack.Children.Add(Pick(Current.B, Current.BAr, false));
        }

        if (_index + 1 >= _rounds.Count && _pickedA is not null)
        {
            stack.Children.Add(Ui.Ar("جبت " + _right + " من " + _rounds.Count, 12.5, FontWeight.Bold, palette.Accent));
        }

        return Ui.PageFrom(stack);
    }

    private Control Pick(string word, string meaning, bool isA)
    {
        var palette = Palette.Current;
        var card = new Border
        {
            Background = new SolidColorBrush(palette.Card),
            BorderBrush = new SolidColorBrush(palette.Border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 13),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            Child = Ui.Row(10, Ui.De(word, 15, FontWeight.Bold), Ui.Spacer(0), Ui.Ar(meaning, 12.5, null, palette.Muted)),
        };
        card.PointerPressed += (_, _) =>
        {
            if (_pickedA is not null) return;
            _pickedA = isA;
            if (isA == _rounds[_index].IsA) _right++;
            _ctx.Nav.Refresh();
        };
        return card;
    }

    private void Next()
    {
        if (_index + 1 >= _rounds.Count)
        {
            _ctx.Toast("خلصت الجولات. جبت " + _right + " من " + _rounds.Count + ".");
            _ctx.Nav.Back();
            return;
        }
        _index++;
        _pickedA = null;
        _ctx.Nav.Refresh();
    }
}
