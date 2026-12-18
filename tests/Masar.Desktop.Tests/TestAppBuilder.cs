using Avalonia;
using Avalonia.Headless;
using Masar.Desktop;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Masar.Desktop.Tests.TestAppBuilder))]

namespace Masar.Desktop.Tests;

/// <summary>Starts the tests on the app's own Avalonia setup, fonts included.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
