using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpriteForge.Controls;

public sealed class PixelSurface : Decorator
{
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(PixelSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    static void Plate(DrawingContext dc, double w, double h, double y, Brush brush)
    {
        dc.DrawRectangle(brush, null, new Rect(4, y, w - 8, h));
        dc.DrawRectangle(brush, null, new Rect(2, y + 2, 2, h - 4));
        dc.DrawRectangle(brush, null, new Rect(w - 4, y + 2, 2, h - 4));
        dc.DrawRectangle(brush, null, new Rect(0, y + 4, 2, h - 8));
        dc.DrawRectangle(brush, null, new Rect(w - 2, y + 4, 2, h - 8));
    }
    static readonly SolidColorBrush Top = new(Color.FromArgb(72, 255, 255, 255)), Bottom = new(Color.FromArgb(75, 35, 12, 51)), Shadow = new(Color.FromRgb(15, 13, 26));
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || h < 13) return;
        Plate(dc, w, h - 3, 3, Shadow);
        Plate(dc, w, h - 3, 0, Fill);
        dc.DrawRectangle(Top, null, new Rect(4, 0, w - 8, 2));
        dc.DrawRectangle(Bottom, null, new Rect(4, h - 6, w - 8, 3));
    }
}
public sealed class PixelMeter : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(PixelMeter), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));
    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    protected override void OnRender(DrawingContext d)
    {
        int count = Math.Max(1, (int)ActualWidth / 12);
        double width = ActualWidth / count;
        Brush off = new SolidColorBrush(Color.FromRgb(59, 51, 84)), on = new SolidColorBrush(Color.FromRgb(255, 154, 64));
        for (int i = 0; i < count; i++)
        {
            double x = Math.Floor(i * width), w = Math.Max(1, Math.Floor((i + 1) * width) - x - 2), t = Math.Clamp(Value * count / 100d - i, 0, 1);
            d.DrawRectangle(off, null, new Rect(x, 0, w, ActualHeight));
            if (t <= 0) continue;
            d.DrawRectangle(on, null, new Rect(x, 0, w * t, ActualHeight));
            d.DrawRectangle(Brushes.Moccasin, null, new Rect(x, 0, w * t, 2));
        }
    }
}
