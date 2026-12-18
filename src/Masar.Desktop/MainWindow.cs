using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Masar.Core;
using Masar.Desktop.Views;

namespace Masar.Desktop;

/// <summary>
/// The window: a dark sidebar on the right with the app's sections, and the
/// page area beside it. The phone puts the same sections in a bottom bar; a
/// desktop has the room to keep them all in view.
/// </summary>
public sealed class MainWindow : Window
{
    private readonly Store _store;
    private readonly AppCtx _context;
    private readonly ContentControl _host = new();
    private readonly TextBlock _title = new();
    private readonly Button _back;
    private readonly Border _toast;
    private readonly TextBlock _toastText = new();
    private readonly DispatcherTimer _toastTimer = new();
    private readonly List<(string Key, string Label, Func<AppCtx, Control> Build)> _sections;
    private readonly DesktopSettings _settings = new();
    private readonly StackPanel _navList = new();
    private string _current = "home";

    public MainWindow(Store store, Dictionary<string, List<ReadingText>> readingTexts, string contentDirectory)
    {
        _store = store;
        Title = "مسار ألماني";
        Width = 1280;
        Height = 820;
        MinWidth = 900;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FlowDirection = FlowDirection.RightToLeft;
        FontFamily = Fonts.Cairo;
        Background = new SolidColorBrush(Palette.Current.Canvas);
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Masar.Desktop/Assets/masar.ico")));

        _sections = new List<(string, string, Func<AppCtx, Control>)>
        {
            ("home", "الرئيسية", HomeView.Build),
            ("plan", "خطة النهاردة", DailyPlanView.Build),
            ("levels", "المستويات", LevelsView.Build),
            ("review", "المراجعة", ReviewView.Build),
            ("grammar", "القواعد", GrammarView.Build),
            ("passport", "جواز التقدم", ctx => PassportView.Build(ctx)),
            ("reading", "القراية والسمع", ReadingView.Build),
            ("words", "كلماتي", MyWordsView.Build),
            ("search", "البحث", SearchView.Build),
            ("shadow", "الترديد", ctx => ShadowView.Build(ctx)),
            ("pairs", "أزواج متشابهة", PairsView.Build),
            ("stats", "الإحصائيات", StatsView.Build),
            ("settings", "الإعدادات", SettingsView.Build),
        };

        var navigator = new Navigator(_host);
        navigator.Changed += () =>
        {
            _title.Text = navigator.Title;
            _back.IsVisible = navigator.CanGoBack;
        };

        _context = new AppCtx
        {
            Store = store,
            Nav = navigator,
            Services = new Services(() => this),
            Settings = _settings,
            ReadingTexts = readingTexts,
            ContentDirectory = contentDirectory,
            Toast = ShowToast,
            Rebuild = () => { BuildNav(); navigator.Refresh(); },
            ApplyTheme = ApplyAppearance,
        };

        navigator.StackChanged += () => _context.ScreenCache.Clear();

        _back = Ui.Btn("رجوع", () => navigator.Back(), BtnKind.Quiet, small: true);
        _back.IsVisible = false;

        _toastText.FontFamily = Fonts.Cairo;
        _toastText.FontSize = 13;
        _toastText.Foreground = new SolidColorBrush(Palette.Current.SidebarText);
        _toastText.TextWrapping = TextWrapping.Wrap;
        _toast = new Border
        {
            Background = new SolidColorBrush(Palette.Current.Sidebar),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 11),
            Child = _toastText,
            IsVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 22),
            MaxWidth = 640,
        };
        _toastTimer.Interval = TimeSpan.FromSeconds(3.4);
        _toastTimer.Tick += (_, _) =>
        {
            _toast.IsVisible = false;
            _toastTimer.Stop();
        };

        Content = BuildLayout();
        BuildNav();
        Select("home");
        _store.Changed += () => { };
    }

    /// <summary>Switches the palette and rebuilds the whole window, sidebar included.</summary>
    public void ApplyAppearance()
    {
        var dark = _store.Appearance switch
        {
            "dark" => true,
            "light" => false,
            _ => PlatformSettings?.GetColorValues().ThemeVariant == Avalonia.Platform.PlatformThemeVariant.Dark,
        };
        Palette.Current = dark ? Palette.Dark : Palette.Light;
        RequestedThemeVariant = dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        Background = new SolidColorBrush(Palette.Current.Canvas);
        Content = BuildLayout();
        BuildNav();
        Select(_current);
    }

    private Control BuildLayout()
    {
        var palette = Palette.Current;
        var sidebar = new Border
        {
            Background = new SolidColorBrush(palette.Sidebar),
            Width = 232,
            Padding = new Thickness(14, 16, 14, 12),
            Child = new DockPanel
            {
                LastChildFill = true,
                Children =
                {
                    BuildBrand(palette),
                    BuildFooter(palette),
                    new ScrollViewer
                    {
                        Content = _navList,
                        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                    },
                },
            },
        };
        DockPanel.SetDock((Control)((DockPanel)sidebar.Child!).Children[0], Dock.Top);
        DockPanel.SetDock((Control)((DockPanel)sidebar.Child!).Children[1], Dock.Bottom);

        _title.FontFamily = Fonts.Cairo;
        _title.FontSize = 17;
        _title.FontWeight = FontWeight.Bold;
        _title.Foreground = new SolidColorBrush(palette.Ink);
        _title.VerticalAlignment = VerticalAlignment.Center;

        var topBar = new Border
        {
            Background = new SolidColorBrush(palette.Canvas),
            BorderBrush = new SolidColorBrush(palette.Border),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 10),
            Child = Ui.Row(12, _back, _title),
        };

        var page = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(topBar, Dock.Top);
        page.Children.Add(topBar);
        page.Children.Add(_host);

        // The window flows right-to-left, so column 0 is the right-hand edge:
        // the sidebar sits there and the page fills the rest.
        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(sidebar, 0);
        Grid.SetColumn(page, 1);
        root.Children.Add(sidebar);
        root.Children.Add(page);

        var overlay = new Panel();
        overlay.Children.Add(root);
        overlay.Children.Add(_toast);
        return overlay;
    }

    private Control BuildBrand(Palette palette)
    {
        var mark = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(palette.Mint),
            Child = new TextBlock
            {
                Text = "م",
                FontFamily = Fonts.Cairo,
                FontSize = 19,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(Color.Parse("#0B1F1A")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        var stack = Ui.Col(2,
            Ui.Ar("مسار ألماني", 15, FontWeight.Bold, palette.SidebarText),
            Ui.Ar("A1 · A2 · B1", 10.5, null, palette.SidebarMuted));
        var brand = new Border
        {
            Padding = new Thickness(6, 0, 6, 8),
            Child = Ui.Row(10, mark, stack),
        };
        return brand;
    }

    private Control BuildFooter(Palette palette)
    {
        return new Border
        {
            Padding = new Thickness(8, 10, 8, 0),
            Child = Ui.Ar("الإصدار " + Text.AppVersion, 10.5, null, palette.SidebarMuted),
        };
    }

    private void BuildNav()
    {
        var palette = Palette.Current;
        _navList.Children.Clear();
        _navList.Spacing = 0;
        foreach (var (key, label, build) in _sections)
        {
            var selected = key == _current;
            var button = new Button
            {
                Content = new TextBlock
                {
                    Text = label,
                    FontFamily = Fonts.Cairo,
                    FontSize = 13,
                    FontWeight = selected ? FontWeight.Bold : FontWeight.Normal,
                    Foreground = new SolidColorBrush(selected ? palette.SidebarText : palette.SidebarMuted),
                    FlowDirection = FlowDirection.RightToLeft,
                },
                Background = new SolidColorBrush(selected ? palette.SidebarActive : Colors.Transparent),
                HorizontalContentAlignment = HorizontalAlignment.Right,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(12, 4),
                MinHeight = 30,
                CornerRadius = new CornerRadius(8),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            };
            var captured = key;
            button.Click += (_, _) => Select(captured);
            _navList.Children.Add(button);
        }
    }

    /// <summary>The context a screen needs, for the layout tests.</summary>
    public AppCtx ContextForTests => _context;

    /// <summary>Opens a pushed screen from the screenshot tool.</summary>
    public void PushForShot(string title, Func<AppCtx, Control> build) => _context.Nav.Push(title, () => build(_context));

    public void Select(string key)
    {
        _current = key;
        BuildNav();
        var section = _sections.First(entry => entry.Key == key);
        _context.Nav.Show(section.Label, () => section.Build(_context));
    }

    private void ShowToast(string message)
    {
        _toastText.Text = message;
        _toast.IsVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}
