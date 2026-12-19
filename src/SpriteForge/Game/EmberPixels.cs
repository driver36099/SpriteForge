using SpriteForge.Core.Games;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static SpriteForge.Core.Games.EmberRun;

namespace SpriteForge.Game;

// A fixed 288 × 80 back buffer. Only the optional game allocates these pixels.
// All sprites and scenery are drawn here, with no files to open or network calls.
internal sealed class EmberPixels
{
    const int Ink = 0x1B132D, Gold = 0xFFBD43, Light = 0xFFF3AC;
    readonly int[] pixels = new int[Width * Height];
    readonly int[] night;
    public WriteableBitmap Image { get; } = new(Width, Height, 96, 96, PixelFormats.Bgr32, null);

    public EmberPixels()
    {
        DrawSkyline();
        night = (int[])pixels.Clone();
    }

    void Bar(int x, int y, int width, int color)
    {
        if ((uint)y >= Height) return;
        int left = Math.Max(0, x), right = Math.Min(Width, x + width);
        if (right > left) pixels.AsSpan(y * Width + left, right - left).Fill(color);
    }

    void Box(int x, int y, int w, int h, int color)
    {
        for (int i = 0; i < h; i++) Bar(x, y + i, w, color);
    }

    void Disc(int x, int y, int radius, int color)
    {
        for (int i = -radius; i <= radius; i++)
        {
            int r = (int)Math.Sqrt(radius * radius - i * i);
            Bar(x - r, y + i, 2 * r + 1, color);
        }
    }

    void DrawSkyline()
    {
        var random = new Random(231);
        int[] sky = [0x27214C, 0x312657, 0x402D66, 0x513472, 0x653C7B, 0x814981, 0xA45583, 0xD36B83, 0xF79082];
        for (int y = 0; y < Floor; y++) Bar(0, y, Width, sky[Math.Min(y / 6, sky.Length - 1)]);
        for (int n = 0; n < 93; n++)
            Bar(random.Next(Width), random.Next(34), 1, n % 6 == 0 ? 0xFFEACF : 0xA18ACC);
        Disc(213, 23, 21, 0x62437E);
        Disc(213, 23, 17, 0x8B598E);
        Disc(213, 23, 14, 0xF8A88D);
        Disc(213, 22, 13, 0xFFE4A9);
        Disc(209, 18, 8, 0xFFF2C8);
        Box(218, 16, 3, 2, 0xFFCD94);
        Box(216, 18, 3, 1, 0xFFCD94);
        for (int i = 0; i < 17; i++)
        {
            int x = random.Next(Width), y = random.Next(23, 40);
            Bar(x - 9, y, 25, 0x9E578D);
            Bar(x, y - 1, 13, 0x9E578D);
            Bar(x - 2, y + 1, 21, 0xE4869B);
        }
        // Distant ridges, then the forge towers on the far hillside.
        for (int x = 0; x < Width; x++)
        {
            int y = 28 + Math.Abs(x % 72 - 36) * 2 / 3 + random.Next(3);
            Box(x, y, 1, Floor - y, 0x633C75);
            if (x % 72 < 36 && y < 40) Box(x, y, 1, random.Next(1, 5), 0xAA6498);
        }
        for (int i = 0; i < 8; i++)
        {
            int x = 226 + i * 7, y = 29 + random.Next(13) - (i == 3 ? 13 : 0);
            Box(x - 4, y, 9, Floor - y, 0x302049);
            for (int h = 0; h < 12; h++) Bar(x - h / 3, y - 12 + h, 1 + h / 3 * 2, 0x302049);
            Bar(x - 5, y, 11, 0x231A38);
            for (int wy = y + 3; wy < 50; wy += 6)
                Box(x - 2, wy, 2, 3, random.Next(3) == 0 ? 0xFFB05F : 0x73456C);
        }
        for (int x = 0; x < Width; x++)
        {
            int y = (int)(47 + Math.Sin(x * .063) * 5 + Math.Cos(x * .027) * 4);
            Box(x, y, 1, Floor - y, 0x3E285E);
            if (x % 4 == 0) Pine(x, y + 4, random.Next(7, 17), 0x3E285E);
        }
        Box(0, Floor, Width, Height - Floor, Ink);
    }

    void Pine(int x, int y, int height, int color)
    {
        for (int i = 0; i < height; i++)
        {
            int half = (i + i % 5) / 4;
            Bar(x - half, y - height + i, half * 2 + 1, color);
        }
    }

    void Terrain(int scroll)
    {
        for (int i = 0; i < 34; i++)
        {
            int x = (i * 43 - scroll / 4 % 340 + 340) % 340 - 25;
            Pine(x, Floor, 12 + (i * 17 % 20), 0x251A40);
        }
        Box(0, Floor - 4, Width, 4, 0x251A40);
        Bar(0, Floor, Width, 0xFFB879);
        Bar(0, Floor + 1, Width, 0xCD6768);
        for (int i = 0; i < 20; i++)
        {
            int x = i * 16 - scroll % 16;
            Bar(x, Floor, 2, 0x90395A);
            Box(x, Floor + 2, 15, 5, 0x553051);
            Bar(x + 1, Floor + 2, 13, 0x8C475C);
            Bar(x + 2, Floor + 3, 4, 0xB55B62);
            Box(x - 6, Floor + 8, 15, 4, 0x352042);
            Bar(x - 5, Floor + 8, 13, 0x49294B);
        }
        for (int i = 0; i < 14; i++)
        {
            int x = (i * 71 - scroll / 2 % Width + Width) % Width;
            int y = Floor - 4 - (i * 29 + scroll / 8) % 21;
            Bar(x, y, 1, i % 2 == 0 ? 0xF48357 : 0xB76464);
        }
    }

    void Spike(int x, int height, int radius)
    {
        for (int y = 0; y < height; y++)
        {
            int w = radius * y / height;
            int row = Floor - height + y;
            Bar(x - w - 1, row, 2 * w + 3, Ink);
            Bar(x - w, row, 2 * w + 1, 0x8547CF);
            Bar(x - w, row, w + 1, 0xD596FF);
            Bar(x - w, row, 1, 0xFBD7FF);
            if (y > height / 2) Bar(x + w - 1, row, 2, 0x5E34AC);
        }
    }

    void Star(int x, int y, int phase)
    {
        int reach = 4 + phase % 2;
        Disc(x, y, reach, 0xAE524D);
        for (int i = -reach; i <= reach; i++)
        {
            int r = Math.Abs(i) switch { 0 => reach, 1 => 2, 2 => 1, _ => 0 };
            Bar(x - r, y + i, r * 2 + 1, Gold);
        }
        Box(x - 1, y - 1, 3, 3, Light);
        Bar(x + 5, y - 3 - phase % 3, 1, Light);
        Bar(x - 6, y + 3 + phase % 2, 1, Gold);
    }

    static readonly string[] Hero =
    [
        "   ##      ##     ",
        "   #r#    #y#     ",
        "    #or###yo#     ",
        "   ##ooooooo##    ",
        " #rooooooyyooo#   ",
        "  #ooyyyyyyyyo#   ",
        "  #oyyyyyyyyyyo#  ",
        " #royywwwyywwyo#  ",
        " #oyyyww##ww##y#  ",
        " #oyyyww##ww##y#  ",
        " #oryyywwwwwwwy#  ",
        "  #royywwwwwwy#   ",
        "   #rooyyyyyor#   ",
        "    ##rrrrrr##    ",
        "      ######      "
    ];

    void Runner(EmberRun run)
    {
        int step = (int)(run.Distance / 5);
        int feet = Floor - (int)Math.Round(run.Lift);
        int top = feet - 17 - (!run.Airborne ? step % 2 : 0);
        Bar(PlayerX - 7, Floor - 1, 14, Ink);
        for (int i = 0; i < 5; i++)
        {
            int age = (step + i * 3) % 11;
            Bar(PlayerX - 9 - age, top + 8 - (i * 3 + step) % 9, age < 4 ? 2 : 1, age < 4 ? Gold : 0xE76732);
        }
        for (int row = 0; row < Hero.Length; row++)
        for (int col = 0; col < Hero[row].Length; col++)
        {
            int color = Hero[row][col] switch
            {
                '#' => Ink, 'r' => 0xDC4B2D, 'o' => 0xFF832A, 'y' => 0xFFCA48, 'w' => 0xFFFAD1, _ => -1
            };
            if (color >= 0) Bar(PlayerX - 9 + col, top + row, 1, color);
        }
        int stride = run.Airborne ? 2 : (step % 4 == 1 ? 1 : 0);
        Bar(PlayerX - 4, feet - 4, 3, Ink);
        Bar(PlayerX + 2, feet - 4, 3, Ink);
        Box(PlayerX - 4 - stride, feet - 3, 4, 3, Ink);
        Box(PlayerX + 2 + stride, feet - 3, 4, 3, Ink);
        Bar(PlayerX - 4 - stride, feet - 2, 3, Gold);
        Bar(PlayerX + 3 + stride, feet - 2, 3, Gold);
        if (run.SinceStar < .27)
        {
            int d = 8 + (int)(run.SinceStar * 42);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                Box(PlayerX + (int)(d * Math.Cos(angle)), feet - 9 + (int)(d * Math.Sin(angle)), 2, 2, Light);
            }
        }
    }

    public void Draw(EmberRun run)
    {
        night.CopyTo(pixels, 0);
        Terrain((int)run.Distance);
        foreach (var c in run.Course)
        {
            int x = (int)Math.Round(c.X);
            if (x > Width + 12) continue;
            if (c.Radius > 5) Spike(x + 4, c.Height - 3, 5);
            Spike(c.Radius > 5 ? x - 4 : x, c.Height, 6);
            if (!c.Taken) Star(x, Floor - c.StarHeight, (int)(run.Seconds * 6));
        }
        Runner(run);
        Image.WritePixels(new Int32Rect(0, 0, Width, Height), pixels, Width * 4, 0);
    }
}
