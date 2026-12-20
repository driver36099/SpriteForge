using SpriteForge.Core.Games;
using System.Windows.Media;

namespace SpriteForge.Game;

internal sealed class SnakePixels : PixelBoard
{
    const int Tile = 12;
    const int Night = 0x12313E, Shade = 0x0B222F, Scale = 0x26B78D, Green = 0x62E693, Light = 0xD6FF92;
    public SnakePixels() : this(SnakeRun.Columns, SnakeRun.Rows) { }
    SnakePixels(int columns, int rows) : base(columns * Tile, rows * Tile) { }

    void Grass(int width, int height)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int left = x * Tile, top = y * Tile;
            Box(left, top, Tile, Tile, (x + y) % 2 == 0 ? Night : 0x163A43);
            if ((x * 41 + y * 17) % 13 == 0)
            {
                Box(left + 3, top + 5, 1, 2, 0x245459);
                Box(left + 5, top + 4, 1, 3, 0x245459);
            }
        }
    }

    void Fruit(int x, int y)
    {
        Box(x + 3, y + 9, 7, 2, Shade);
        Box(x + 5, y, 2, 4, 0xA35A46);
        Bar(x + 7, y, 3, Light);
        Bar(x + 6, y + 1, 3, Green);
        Disc(x + 6, y + 7, 4, 0xAE3254);
        Disc(x + 4, y + 6, 3, 0xF9455D);
        Disc(x + 8, y + 6, 3, 0xF9455D);
        Bar(x + 3, y + 4, 2, 0xFFF9B2);
        Bar(x + 3, y + 5, 1, 0xFFAB91);
        Bar(x + 6, y + 9, 3, 0xFE784F);
    }

    void DrawSnake(IReadOnlyList<Cell> trail, Direction facing)
    {
        for (int i = trail.Count - 1; i > 0; i--)
        {
            Cell a = trail[i - 1], b = trail[i];
            int x = Math.Min(a.X, b.X) * Tile + 3;
            int y = Math.Min(a.Y, b.Y) * Tile + 3;
            Box(x, y, a.X == b.X ? 6 : Tile + 6, a.Y == b.Y ? 6 : Tile + 6, Scale);
        }
        for (int i = trail.Count - 1; i >= 0; i--) Segment(trail[i].X * Tile, trail[i].Y * Tile, i, facing);
    }

    void Segment(int x, int y, int index, Direction facing)
    {
        bool head = index == 0;
        Box(x + 1, y + 2, 10, 10, Shade);
        Box(x + 1, y + 1, 10, 10, Scale);
        Box(x + 1, y + 1, 10, 8, head ? Light : index % 2 == 0 ? Green : 0x4FDA94);
        Bar(x + 2, y + 1, 8, head ? 0xF2FFB4 : 0xADFA93);
        if (!head)
        {
            Box(x + 3, y + 3, 2, 2, 0x96F490);
            Bar(x + 7, y + 7, 2, 0x3CC68B);
            return;
        }
        // Rotate the face with the direction of travel.
        void Dot(int a, int b, int color)
        {
            var (dx, dy) = facing switch {
                Direction.Left => (11 - a, 11 - b), Direction.Up => (b, 11 - a),
                Direction.Down => (11 - b, a), _ => (a, b)
            };
            Bar(x + dx, y + dy, 1, color);
        }
        foreach (int i in new[] { 2, 7 })
        {
            for (int b = i; b < i + 3; b++)
            for (int a = 6; a <= 8; a++) Dot(a, b, 0x131936);
            Dot(7, i, 0xFFFFFF);
        }
        Dot(11, 5, 0xFF7465); Dot(11, 6, 0xFF7465);
    }

    public static ImageSource Cover()
    {
        var scene = new SnakePixels(10, 5);
        scene.Grass(10, 5);
        Cell[] trail = [new(6, 2), new(5, 2), new(4, 2), new(4, 3), new(3, 3), new(2, 3), new(2, 2), new(2, 1), new(1, 1)];
        scene.DrawSnake(trail, Direction.Right);
        scene.Fruit(8 * Tile, 2 * Tile);
        scene.Present();
        return scene.Image;
    }

    public void Draw(SnakeRun run)
    {
        Grass(SnakeRun.Columns, SnakeRun.Rows);
        if (run.State != SnakeState.Won) Fruit(run.Apple.X * Tile, run.Apple.Y * Tile);
        DrawSnake(run.Body, run.Heading);
        Present();
    }
}
