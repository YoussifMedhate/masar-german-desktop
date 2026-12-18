using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Masar.Desktop;

namespace Masar.Shots;

/// <summary>Renders the app icon with the app's own font, so the Arabic shapes correctly.</summary>
public static class IconShot
{
    public static void Render(string path)
    {
        var window = new Window
        {
            Width = 512,
            Height = 512,
            SystemDecorations = SystemDecorations.None,
            CanResize = false,
            Background = new SolidColorBrush(Color.Parse("#127A5B")),
        };
        var inner = new Border
        {
            Margin = new Thickness(26),
            CornerRadius = new CornerRadius(88),
            Background = new SolidColorBrush(Color.Parse("#0B1F1A")),
            Child = new TextBlock
            {
                Text = "م",
                FontFamily = Fonts.Cairo,
                FontSize = 300,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(Color.Parse("#7BE0B6")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 40),
            },
        };
        window.Content = inner;
        window.Show();
        var frame = window.CaptureRenderedFrame();
        frame?.Save(path);
    }
}
