using Avalonia;
using Avalonia.Media;

namespace Masar.Desktop;

/// <summary>
/// The same design tokens as the Android app: same greens, same greys, same
/// status colours, so the desktop build looks like the same product.
/// </summary>
public sealed class Palette
{
    public required Color Canvas { get; init; }
    public required Color Sidebar { get; init; }
    public required Color SidebarText { get; init; }
    public required Color SidebarMuted { get; init; }
    public required Color SidebarActive { get; init; }
    public required Color Card { get; init; }
    public required Color CardAlt { get; init; }
    public required Color Border { get; init; }
    public required Color BorderStrong { get; init; }
    public required Color Ink { get; init; }
    public required Color Muted { get; init; }
    public required Color Faint { get; init; }
    public required Color Accent { get; init; }
    public required Color OnAccent { get; init; }
    public required Color AccentSoft { get; init; }
    public required Color AccentInk { get; init; }
    public required Color Mint { get; init; }
    public required Color Warn { get; init; }
    public required Color WarnSoft { get; init; }
    public required Color Danger { get; init; }
    public required Color TrackBar { get; init; }
    public required Color Hover { get; init; }
    public required Color DoneBg { get; init; }
    public required Color DoneFg { get; init; }
    public required Color HeroFrom { get; init; }
    public required Color HeroTo { get; init; }
    public bool IsDark { get; init; }

    public static readonly Palette Light = new()
    {
        Canvas = Color.Parse("#F2F3F2"),
        Sidebar = Color.Parse("#1A1D1F"),
        SidebarText = Color.Parse("#E8EAE8"),
        SidebarMuted = Color.Parse("#9AA1A7"),
        SidebarActive = Color.Parse("#2B3033"),
        Card = Color.Parse("#FFFFFF"),
        CardAlt = Color.Parse("#F6F7F6"),
        Border = Color.Parse("#E2E4E2"),
        BorderStrong = Color.Parse("#CDD1CE"),
        Ink = Color.Parse("#16191B"),
        Muted = Color.Parse("#5A6167"),
        Faint = Color.Parse("#868D93"),
        Accent = Color.Parse("#127A5B"),
        OnAccent = Colors.White,
        AccentSoft = Color.Parse("#E3F2EC"),
        AccentInk = Color.Parse("#0A4A38"),
        Mint = Color.Parse("#7BE0B6"),
        Warn = Color.Parse("#8A5510"),
        WarnSoft = Color.Parse("#FAF0DE"),
        Danger = Color.Parse("#B23A31"),
        TrackBar = Color.Parse("#E6E8E6"),
        Hover = Color.Parse("#F2F4F3"),
        DoneBg = Color.Parse("#DCF0E7"),
        DoneFg = Color.Parse("#0B5540"),
        HeroFrom = Color.Parse("#1C2022"),
        HeroTo = Color.Parse("#2E3437"),
    };

    public static readonly Palette Dark = new()
    {
        Canvas = Color.Parse("#16181A"),
        Sidebar = Color.Parse("#111314"),
        SidebarText = Color.Parse("#DDE1E0"),
        SidebarMuted = Color.Parse("#868D93"),
        SidebarActive = Color.Parse("#24282B"),
        Card = Color.Parse("#202325"),
        CardAlt = Color.Parse("#262A2C"),
        Border = Color.Parse("#303538"),
        BorderStrong = Color.Parse("#3C4245"),
        Ink = Color.Parse("#ECEEEF"),
        Muted = Color.Parse("#9BA2A8"),
        Faint = Color.Parse("#787F85"),
        Accent = Color.Parse("#4FD3A2"),
        OnAccent = Color.Parse("#06231D"),
        AccentSoft = Color.Parse("#1D3831"),
        AccentInk = Color.Parse("#B6F0D8"),
        Mint = Color.Parse("#7BE0B6"),
        Warn = Color.Parse("#E0A356"),
        WarnSoft = Color.Parse("#33281A"),
        Danger = Color.Parse("#F07A70"),
        TrackBar = Color.Parse("#2A2F31"),
        Hover = Color.Parse("#23272A"),
        DoneBg = Color.Parse("#123529"),
        DoneFg = Color.Parse("#74E3B6"),
        HeroFrom = Color.Parse("#062B26"),
        HeroTo = Color.Parse("#0F5A4B"),
        IsDark = true,
    };

    private static Palette _current = Light;

    public static Palette Current
    {
        get => _current;
        set
        {
            _current = value;
            Brushes.Clear();
        }
    }

    private static readonly Dictionary<string, IBrush> Brushes = new();

    public IBrush B(Color color)
    {
        var key = color.ToString();
        if (Brushes.TryGetValue(key, out var brush)) return brush;
        brush = new SolidColorBrush(color);
        Brushes[key] = brush;
        return brush;
    }
}

/// <summary>Fonts and the shared brushes the helpers draw with.</summary>
public static class Fonts
{
    public const string CairoPath = "avares://Masar.Desktop/Assets/Fonts#Cairo";
    public const string IpaPath = "avares://Masar.Desktop/Assets/Fonts#DejaVu Sans";

    public static readonly FontFamily Cairo = new(CairoPath);
    public static readonly FontFamily Ipa = new(IpaPath);
}
