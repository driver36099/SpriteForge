using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SpriteForge.Game;

// One reusable 32-bit bitmap per board, scaled by WPF with nearest-neighbor sampling.
internal abstract class PixelBoard(int width, int height)
{
    protected readonly int[] pixels = new int[width * height];
    public WriteableBitmap Image { get; } = new(width, height, 96, 96, PixelFormats.Bgr32, null);
    protected void Present() => Image.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);

    protected void Bar(int x, int y, int length, int color)
    {
        if ((uint)y >= height) return;
        int left = Math.Max(0, x), right = Math.Min(width, x + length);
        if (right > left) pixels.AsSpan(y * width + left, right - left).Fill(color);
    }

    protected void Box(int x, int y, int w, int h, int color)
    {
        for (int i = 0; i < h; i++) Bar(x, y + i, w, color);
    }

    protected void Disc(int x, int y, int radius, int color)
    {
        for (int i = -radius; i <= radius; i++)
        {
            int r = (int)Math.Sqrt(radius * radius - i * i);
            Bar(x - r, y + i, 2 * r + 1, color);
        }
    }
}
