using Masar.Core;

namespace Masar.Desktop;

/// <summary>Everything a screen needs: the store, navigation, speech and the desktop services.</summary>
public sealed class AppCtx
{
    public required Store Store { get; init; }
    public required Navigator Nav { get; init; }
    public required Services Services { get; init; }
    public required DesktopSettings Settings { get; init; }
    public required Dictionary<string, List<ReadingText>> ReadingTexts { get; init; }
    public required string ContentDirectory { get; init; }
    public required Action<string> Toast { get; init; }
    public required Action Rebuild { get; init; }
    public required Action ApplyTheme { get; init; }
}
