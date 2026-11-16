using SkiaSharp;
using TermRecall.Application.Services;

namespace TermRecall.Services;

public static class PdfReport
{
    public static byte[] FromText(string text)
    {
        using var stream = new MemoryStream();
        using var document = SKDocument.CreatePdf(stream);
        using var canvas = document.BeginPage(595, 842);
        using var typeface = SKTypeface.Default;
        using var font = new SKFont(typeface, 12);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        var y = 48f;
        foreach (var line in text.Replace("\r", string.Empty).Split('\n'))
        {
            canvas.DrawText(line, 40, y, font, paint);
            y += 20;
        }

        document.EndPage();
        document.Close();
        return stream.ToArray();
    }
}
