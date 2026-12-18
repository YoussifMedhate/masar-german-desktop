using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

/// <summary>A screen that is not built yet, so navigation never dead-ends.</summary>
public static class Stub
{
    public static Control Build(AppCtx ctx, string title) => Ui.Page(
        Ui.PageHeader(title),
        Ui.Empty("الشاشة دي لسه بتتبني", "هتيجي في المرحلة الجاية من الشغل."));
}
