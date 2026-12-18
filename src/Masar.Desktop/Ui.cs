using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Masar.Core;

namespace Masar.Desktop;

public enum BtnKind
{
    Primary,
    Ghost,
    Quiet,
    Danger,
}

public enum Tone
{
    Plain,
    Accent,
    Done,
    Warn,
}

/// <summary>
/// The shared widgets every screen draws with: cards, bars, pills, buttons and
/// the two text styles (Arabic right-to-left, German left-to-right inside it).
/// </summary>
public static class Ui
{
    public static Palette P => Palette.Current;

    public static readonly FontWeight Bold = FontWeight.Bold;
    public static readonly FontWeight Semi = FontWeight.SemiBold;

    // ---- text -------------------------------------------------------------

    public static TextBlock Ar(
        string? text,
        double size = 13.5,
        FontWeight? weight = null,
        Color? color = null,
        TextWrapping wrap = TextWrapping.Wrap,
        TextAlignment align = TextAlignment.Right)
    {
        var block = new TextBlock
        {
            Text = text ?? string.Empty,
            FontSize = size,
            FontFamily = Fonts.Cairo,
            Foreground = new SolidColorBrush(color ?? P.Ink),
            TextWrapping = wrap,
            TextAlignment = align,
            FlowDirection = FlowDirection.RightToLeft,
            LineHeight = size * 1.65,
        };
        if (weight is not null) block.FontWeight = weight.Value;
        return block;
    }

    /// <summary>A German run: left-to-right, isolated so it keeps its order inside an Arabic line.</summary>
    public static TextBlock De(
        string? text,
        double size = 13.5,
        FontWeight? weight = null,
        Color? color = null,
        TextWrapping wrap = TextWrapping.Wrap)
    {
        var block = new TextBlock
        {
            Text = Text.Iso(text),
            FontSize = size,
            FontFamily = Fonts.Cairo,
            Foreground = new SolidColorBrush(color ?? P.Ink),
            TextWrapping = wrap,
            TextAlignment = TextAlignment.Left,
            FlowDirection = FlowDirection.LeftToRight,
            LineHeight = size * 1.55,
        };
        if (weight is not null) block.FontWeight = weight.Value;
        return block;
    }

    public static TextBlock Ipa(string? ipa)
    {
        return new TextBlock
        {
            Text = Text.Iso(ipa ?? string.Empty),
            FontSize = 11,
            FontFamily = Fonts.Ipa,
            Foreground = new SolidColorBrush(P.Faint),
            FlowDirection = FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left,
            IsVisible = !string.IsNullOrWhiteSpace(ipa),
        };
    }

    public static TextBlock Num(object? value, double size = 13, FontWeight? weight = null, Color? color = null)
    {
        var block = new TextBlock
        {
            Text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
            FontSize = size,
            FontFamily = Fonts.Cairo,
            Foreground = new SolidColorBrush(color ?? P.Ink),
            FlowDirection = FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left,
        };
        block.FontWeight = weight ?? Bold;
        return block;
    }

    // ---- layout -----------------------------------------------------------

    public static StackPanel Row(double spacing = 8, params Control[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static StackPanel Col(double spacing = 8, params Control[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Vertical, Spacing = spacing };
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static Grid Split(double left, double right, double spacing = 10, GridLength? leftWidth = null)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions() };
        grid.ColumnDefinitions.Add(new ColumnDefinition(leftWidth ?? new GridLength(left, GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(spacing)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(right, GridUnitType.Star)));
        return grid;
    }

    public static void Place(Grid grid, Control child, int column) => Grid.SetColumn(child, column);

    public static Border Card(Control child, bool alt = false, Thickness? padding = null, Color? background = null)
    {
        var card = new Border
        {
            Background = new SolidColorBrush(background ?? (alt ? P.CardAlt : P.Card)),
            BorderBrush = new SolidColorBrush(P.Border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = padding ?? new Thickness(14),
            Child = child,
        };
        card.Classes.Add("card");
        return card;
    }

    public static Border Clickable(Border card, Action onClick)
    {
        card.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
        card.PointerPressed += (_, _) => onClick();
        return card;
    }

    /// <summary>A progress bar drawn from two grid columns, so it needs no layout pass.</summary>
    public static Border Bar(double value, double height = 8, Color? color = null)
    {
        var clamped = Math.Clamp(value, 0, 1);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Math.Max(clamped, 0.0001), GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Math.Max(1 - clamped, 0.0001), GridUnitType.Star)));
        var fill = new Border
        {
            Background = new SolidColorBrush(color ?? P.Accent),
            CornerRadius = new CornerRadius(height / 2),
        };
        grid.Children.Add(fill);
        return new Border
        {
            Background = new SolidColorBrush(P.TrackBar),
            CornerRadius = new CornerRadius(height / 2),
            Height = height,
            Child = grid,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
    }

    /// <summary>A bar with its figure beside it, on a grid so the bar keeps its width.</summary>
    public static Control BarRow(double value, string label, Color? color = null)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,Auto") };
        var bar = Bar(value, 7, color);
        bar.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(bar);
        var text = Num(label, 12, Bold, P.Accent);
        Grid.SetColumn(text, 2);
        grid.Children.Add(text);
        return grid;
    }

    public static Border Pill(string text, Tone tone = Tone.Plain, bool dense = false)
    {
        Color background;
        Color foreground;
        switch (tone)
        {
            case Tone.Accent:
                background = P.AccentSoft;
                foreground = P.AccentInk;
                break;
            case Tone.Done:
                background = P.DoneBg;
                foreground = P.DoneFg;
                break;
            case Tone.Warn:
                background = P.WarnSoft;
                foreground = P.Warn;
                break;
            default:
                background = P.CardAlt;
                foreground = P.Muted;
                break;
        }
        return new Border
        {
            Background = new SolidColorBrush(background),
            CornerRadius = new CornerRadius(6),
            Padding = dense ? new Thickness(7, 2) : new Thickness(9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = text,
                FontFamily = Fonts.Cairo,
                FontSize = dense ? 11 : 12,
                FontWeight = Semi,
                Foreground = new SolidColorBrush(foreground),
                FlowDirection = FlowDirection.RightToLeft,
            },
        };
    }

    public static Button Btn(string text, Action? onClick, BtnKind kind = BtnKind.Primary, bool small = false, bool expand = false)
    {
        var button = new Button
        {
            Content = new TextBlock
            {
                Text = text,
                FontFamily = Fonts.Cairo,
                FontSize = small ? 12.5 : 14,
                FontWeight = Bold,
                FlowDirection = FlowDirection.RightToLeft,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
            },
            Padding = small ? new Thickness(12, 7) : new Thickness(18, 11),
            CornerRadius = new CornerRadius(8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = expand ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            IsEnabled = onClick is not null,
        };
        switch (kind)
        {
            case BtnKind.Primary:
                button.Background = new SolidColorBrush(P.Accent);
                button.Foreground = new SolidColorBrush(P.OnAccent);
                break;
            case BtnKind.Ghost:
                button.Background = new SolidColorBrush(P.Card);
                button.BorderBrush = new SolidColorBrush(P.BorderStrong);
                button.BorderThickness = new Thickness(1);
                button.Foreground = new SolidColorBrush(P.Ink);
                break;
            case BtnKind.Quiet:
                button.Background = new SolidColorBrush(Colors.Transparent);
                button.Foreground = new SolidColorBrush(P.Muted);
                break;
            case BtnKind.Danger:
                button.Background = new SolidColorBrush(P.Card);
                button.BorderBrush = new SolidColorBrush(P.Danger);
                button.BorderThickness = new Thickness(1);
                button.Foreground = new SolidColorBrush(P.Danger);
                break;
        }
        if (onClick is not null) button.Click += (_, _) => onClick();
        return button;
    }

    // ---- headings ---------------------------------------------------------

    public static Control PageHeader(string title, string? line = null, string? eyebrow = null)
    {
        var stack = Col(4);
        if (!string.IsNullOrEmpty(eyebrow)) stack.Children.Add(Ar(eyebrow, 12, Bold, P.Accent));
        stack.Children.Add(Ar(title, 25, Bold));
        if (!string.IsNullOrEmpty(line)) stack.Children.Add(Ar(line, 13, null, P.Muted));
        return stack;
    }

    public static Control SectionHead(string title, string? caption = null, Control? action = null)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var stack = Col(2);
        stack.Children.Add(Ar(title, 15.5, Bold));
        if (!string.IsNullOrEmpty(caption)) stack.Children.Add(Ar(caption, 11.5, null, P.Muted));
        grid.Children.Add(stack);
        if (action is not null)
        {
            Grid.SetColumn(action, 1);
            grid.Children.Add(action);
        }
        return grid;
    }

    public static Control Empty(string title, string line)
    {
        var stack = Col(6);
        stack.Children.Add(Ar(title, 15, Bold));
        stack.Children.Add(Ar(line, 12.5, null, P.Muted));
        return Card(stack, alt: true);
    }

    // ---- page frame -------------------------------------------------------

    public static ScrollViewer Page(params Control[] children)
    {
        var stack = Col(12);
        foreach (var child in children) stack.Children.Add(child);
        return PageFrom(stack);
    }

    /// <summary>Frames a page stack: centred, capped at a readable width, and scrollable.</summary>
    public static ScrollViewer PageFrom(StackPanel stack)
    {
        stack.HorizontalAlignment = HorizontalAlignment.Stretch;
        stack.Margin = new Thickness(26, 22, 26, 34);
        return new ScrollViewer
        {
            Content = new PageFrame { Child = stack },
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Padding = new Thickness(0),
        };
    }

    public static TextBox Field(string? watermark = null, string? text = null, bool multiline = false)
    {
        return new TextBox
        {
            Watermark = watermark,
            Text = text ?? string.Empty,
            FontFamily = Fonts.Cairo,
            FontSize = 13.5,
            MinHeight = multiline ? 110 : 42,
            AcceptsReturn = multiline,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            FlowDirection = FlowDirection.RightToLeft,
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(P.Card),
            BorderBrush = new SolidColorBrush(P.Border),
            Padding = new Thickness(12, 10),
        };
    }

    public static TextBlock Label(string text) => Ar(text, 12, Semi, P.Muted);

    public static Control Divider() => new Border
    {
        Height = 1,
        Background = new SolidColorBrush(P.Border),
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    public static Control Spacer(double height = 4) => new Panel { Height = height };
}
