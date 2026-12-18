using Avalonia.Controls;
using Masar.Core;

namespace Masar.Desktop.Views;

public static class MockExamView
{
    public static Control Build(AppCtx ctx, Level level) => Stub.Build(ctx, "امتحان تجريبي");
}
