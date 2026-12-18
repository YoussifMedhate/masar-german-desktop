using Avalonia;
using Avalonia.Controls;

namespace Masar.Desktop;

/// <summary>
/// Frames a page: it takes the width it is given, up to a readable maximum, and
/// centres it, so a page of short cards does not collapse to the width of its
/// widest line.
/// </summary>
public sealed class PageFrame : Decorator
{
    public double MaxContentWidth { get; set; } = 1020;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width)
            ? MaxContentWidth
            : Math.Min(availableSize.Width, MaxContentWidth);
        Child?.Measure(new Size(width, availableSize.Height));
        return new Size(
            double.IsInfinity(availableSize.Width) ? width : availableSize.Width,
            Child?.DesiredSize.Height ?? 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = Math.Min(finalSize.Width, MaxContentWidth);
        var left = Math.Max(0, (finalSize.Width - width) / 2);
        Child?.Arrange(new Rect(left, 0, width, finalSize.Height));
        return finalSize;
    }
}
