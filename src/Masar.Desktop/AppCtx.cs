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

    /// <summary>
    /// The live instance of each stateful screen. A screen that keeps state —
    /// a checkpoint's score, an exercise's place, a sitting's index — must be
    /// the same object after a redraw, or the redraw would start it over. The
    /// cache is emptied whenever the navigation stack changes.
    /// </summary>
    public Dictionary<string, object> ScreenCache { get; } = new();

    public T Cached<T>(string key, Func<T> create) where T : class
    {
        if (ScreenCache.TryGetValue(key, out var existing) && existing is T typed) return typed;
        var created = create();
        ScreenCache[key] = created;
        return created;
    }
}
