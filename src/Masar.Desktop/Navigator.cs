using Avalonia.Controls;

namespace Masar.Desktop;

/// <summary>
/// The content area and its back stack. A screen is a factory, so it is rebuilt
/// from the store whenever it is shown again and always shows current numbers.
/// </summary>
public sealed class Navigator
{
    private readonly ContentControl _host;
    private readonly List<(string Title, Func<Control> Build)> _stack = new();

    public Navigator(ContentControl host) => _host = host;

    public event Action? Changed;

    /// <summary>Raised when a screen is opened or closed, not when it redraws.</summary>
    public event Action? StackChanged;

    public bool CanGoBack => _stack.Count > 1;

    public string Title => _stack.Count == 0 ? string.Empty : _stack[^1].Title;

    public void Show(string title, Func<Control> build)
    {
        _stack.Clear();
        _stack.Add((title, build));
        StackChanged?.Invoke();
        Render();
    }

    public void Push(string title, Func<Control> build)
    {
        _stack.Add((title, build));
        StackChanged?.Invoke();
        Render();
    }

    public void Back()
    {
        if (_stack.Count <= 1) return;
        _stack.RemoveAt(_stack.Count - 1);
        StackChanged?.Invoke();
        Render();
    }

    public void Refresh() => Render();

    private void Render()
    {
        if (_stack.Count == 0) return;
        _host.Content = _stack[^1].Build();
        Changed?.Invoke();
    }
}
