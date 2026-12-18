using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Masar.Core;
using PDFtoImage;
using SkiaSharp;

namespace Masar.Desktop.Views;

/// <summary>
/// The lesson's pages in the printed book of its level. The app does not carry
/// the PDFs: he points it at the copy he has, once per level, and the pages are
/// rendered from that file.
/// </summary>
public static class BookPagesView
{
    public static Control Build(AppCtx ctx, string levelCode, BookRange range) => new BookScreen(ctx, levelCode, range).Build();
}

internal sealed class BookScreen
{
    private readonly AppCtx _ctx;
    private readonly string _levelCode;
    private readonly BookRange _range;
    private readonly List<(int Number, Bitmap Image)> _pages = new();
    private string? _error;

    public BookScreen(AppCtx ctx, string levelCode, BookRange range)
    {
        _ctx = ctx;
        _levelCode = levelCode;
        _range = range;
        Render();
    }

    private string FileName => "masar-german-" + _levelCode.ToLowerInvariant() + "-lessons-exercises.pdf";

    private void Render()
    {
        var settings = _ctx.Settings;
        if (!settings.BookPaths.TryGetValue(_levelCode, out var path) || !File.Exists(path))
        {
            _error = "مفيش كتاب متظبط للمستوى ده. اختار ملف الـPDF من الزرار اللي تحت.";
            return;
        }
        try
        {
            var bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes);
            for (var page = _range.Start; page <= _range.End; page++)
            {
                var index = page - 1;
                var bitmap = Conversion.ToImage(stream, page: index, options: new PDFtoImage.RenderOptions { Dpi = 120 });
                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 92);
                using var png = new MemoryStream(data.ToArray());
                _pages.Add((page, new Bitmap(png)));
                stream.Position = 0;
            }
        }
        catch (Exception error)
        {
            _error = "مقدرناش نقرا الملف: " + error.Message;
        }
    }

    public Control Build()
    {
        var palette = Palette.Current;
        var settings = _ctx.Settings;
        var stack = Ui.Col(12);
        stack.Children.Add(Ui.PageHeader("كتاب " + _levelCode + " المطبوع",
            _range.Label + " · " + FileName,
            "الصفحات بتترسم من الملف اللي اختارته، مش من نسخة جوّه التطبيق"));

        if (_error is not null)
            stack.Children.Add(Ui.Card(Ui.Ar(_error, 12.5, null, palette.Warn), background: palette.WarnSoft));

        if (settings.BookPaths.TryGetValue(_levelCode, out var path) && File.Exists(path))
        {
            stack.Children.Add(Ui.Card(Ui.Col(6,
                Ui.Ar("الملف المختار", 12.5, FontWeight.Bold),
                Ui.De(Path.GetFileName(path), 12, null, palette.Muted),
                Ui.Row(8,
                    Ui.Btn("افتحه في برنامج الـPDF", () => _ctx.Services.OpenFile(path), BtnKind.Ghost, small: true),
                    Ui.Btn("اختار ملف تاني", Pick, BtnKind.Quiet, small: true)))));
        }
        else
        {
            stack.Children.Add(Ui.Btn("اختار ملف الـPDF للمستوى ده", Pick, expand: true));
        }

        foreach (var (number, image) in _pages)
        {
            stack.Children.Add(Ui.Card(Ui.Col(6,
                Ui.Ar("صفحة " + number, 12, FontWeight.Bold, palette.Muted),
                new Image
                {
                    Source = image,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                })));
        }

        return Ui.PageFrom(stack);
    }

    private async void Pick()
    {
        var path = await _ctx.Services.PickPdf();
        if (path is null) return;
        _ctx.Settings.BookPaths[_levelCode] = path;
        _ctx.Settings.Save();
        _ctx.Nav.Back();
        _ctx.Nav.Push("كتاب " + _levelCode, () => BookPagesView.Build(_ctx, _levelCode, _range));
    }
}
