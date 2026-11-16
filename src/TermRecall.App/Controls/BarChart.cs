using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TermRecall.Controls;

public class BarChart : Control
{
    public static readonly StyledProperty<IEnumerable<ChartPoint>?> PointsProperty =
        AvaloniaProperty.Register<BarChart, IEnumerable<ChartPoint>?>(nameof(Points));

    public static readonly StyledProperty<IBrush?> BarBrushProperty =
        AvaloniaProperty.Register<BarChart, IBrush?>(nameof(BarBrush));

    static BarChart()
    {
        AffectsRender<BarChart>(PointsProperty, BarBrushProperty);
    }

    public IEnumerable<ChartPoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public IBrush? BarBrush
    {
        get => GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var points = Points?.ToList();
        if (points is null || points.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var max = Math.Max(1d, points.Max(point => point.Value));
        var labelHeight = 16d;
        var gap = points.Count > 20 ? 2d : 8d;
        var barWidth = Math.Max(2, (Bounds.Width - gap * (points.Count - 1)) / points.Count);
        var brush = BarBrush ?? Brushes.MediumPurple;
        var muted = new SolidColorBrush(Color.Parse("#85889B"));
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Normal);
        for (var i = 0; i < points.Count; i++)
        {
            var height = points[i].Value <= 0 ? 3 : (points[i].Value / max) * (Bounds.Height - labelHeight - 4);
            var x = i * (barWidth + gap);
            var y = Bounds.Height - labelHeight - height;
            context.DrawRectangle(brush, null, new RoundedRect(new Rect(x, y, barWidth, height), 6));
            if (points.Count <= 12)
            {
                var text = new FormattedText(points[i].Label, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, muted);
                context.DrawText(text, new Point(x, Bounds.Height - 14));
            }
        }
    }
}

public class Meter : Control
{
    public static readonly StyledProperty<double> PercentProperty =
        AvaloniaProperty.Register<Meter, double>(nameof(Percent));

    public static readonly StyledProperty<IBrush?> FillBrushProperty =
        AvaloniaProperty.Register<Meter, IBrush?>(nameof(FillBrush));

    static Meter()
    {
        AffectsRender<Meter>(PercentProperty, FillBrushProperty);
    }

    public double Percent
    {
        get => GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public IBrush? FillBrush
    {
        get => GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var track = new SolidColorBrush(Color.Parse("#3385889B"));
        var fill = FillBrush ?? Brushes.MediumPurple;
        var bounds = new Rect(0, 0, Bounds.Width, Math.Max(8, Bounds.Height));
        context.DrawRectangle(track, null, new RoundedRect(bounds, 6));
        var width = Math.Clamp(Percent, 0, 100) / 100d * bounds.Width;
        if (width > 0)
        {
            context.DrawRectangle(fill, null, new RoundedRect(new Rect(0, 0, width, bounds.Height), 6));
        }
    }
}
