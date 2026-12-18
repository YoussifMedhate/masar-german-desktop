using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Styling;
using Masar.Core;

namespace Masar.Desktop;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            base.OnFrameworkInitializationCompleted();
            return;
        }

        var contentDirectory = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "content");
        var levels = Content.LoadLevels(contentDirectory, message => System.Diagnostics.Debug.WriteLine(message));
        var store = new Store(new FileStorage(), levels);
        store.Load();

        var dark = store.Appearance switch
        {
            "dark" => true,
            "light" => false,
            _ => PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark,
        };
        Palette.Current = dark ? Palette.Dark : Palette.Light;
        RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;

        var reading = Content.LoadReadingTexts(System.IO.Path.Combine(contentDirectory, Content.ReadingFile));
        desktop.MainWindow = new MainWindow(store, reading, contentDirectory);
        base.OnFrameworkInitializationCompleted();
    }
}
