using SpriteForge.Core.Games;
using System.Windows.Media;

namespace SpriteForge.Game;

internal sealed class MinePixels : PixelBoard
{
    const int Tile = 16, Ink = 0x1C1833;
    static readonly int[] Colors = [0, 0x72D5FF, 0x78F5AD, 0xFF8491, 0xBFA0FF,
        0xFFBB65, 0x7BF4E6, 0xFFF4AE, 0xFFFFFF];
    static readonly string[] Digits = ["", "26227", "71747", "71717", "55711", "74717", "74757", "71122", "75757"];

    public MinePixels() : this(MineField.Columns, MineField.Rows) { }
    MinePixels(int columns, int rows) : base(columns * Tile, rows * Tile) { }

    void TileFace(int x, int y, bool open, bool hovered = false)
    {
        Box(x, y, Tile, Tile, Ink);
        if (open)
        {
            Box(x, y, 15, 15, hovered ? 0x423C64 : 0x2A2642);
            return;
        }
        Box(x, y, 15, 15, 0x413464);
        Box(x, y, 15, 13, hovered ? 0xDDC9FF : 0x998ACD);
        Box(x + 1, y + 2, 14, 11, hovered ? 0x9384CD : 0x64588F);
        Bar(x + 1, y + 13, 13, 0x514277);
        Bar(x + 2, y + 1, 4, 0xB4A3E6);
    }

    void Flag(int x, int y)
    {
        Box(x + 7, y + 3, 2, 9, Ink);
        Box(x + 4, y + 11, 8, 2, Ink);
        for (int i = 0; i < 6; i++)
            Bar(x + 8, y + 3 + i, 6 - i, i >= 3 ? 0xFF8A49 : 0xFFCE55);
        Bar(x + 8, y + 3, 4, 0xFFF7A2);
    }

    void Mine(int x, int y)
    {
        Box(x + 7, y + 1, 2, 13, Ink);
        Box(x + 1, y + 7, 13, 2, Ink);
        for (int i = 3; i <= 12; i++)
        {
            Bar(x + i, y + i, 1, Ink);
            Bar(x + i, y + 15 - i, 1, Ink);
        }
        Disc(x + 7, y + 7, 5, Ink);
        Disc(x + 6, y + 6, 3, 0x473C68);
        Box(x + 5, y + 5, 2, 2, 0xFFF2FF);
        Bar(x + 8, y + 9, 2, 0x785C92);
    }

    void Number(int x, int y, int n)
    {
        if (n == 0) return;
        for (int row = 0; row < 5; row++)
        for (int col = 0; col < 3; col++)
            if (((Digits[n][row] - '0') & (4 >> col)) != 0)
                Box(x + 5 + col * 2, y + 3 + row * 2, 2, 2, Colors[n]);
    }

    public static ImageSource Cover()
    {
        var scene = new MinePixels(8, 4);
        string[] map = ["1F..2..F", "112F2...", "  112*..", "    1..."];
        for (int row = 0; row < 4; row++)
        for (int col = 0; col < 8; col++)
        {
            int x = col * Tile, y = row * Tile;
            char token = map[row][col];
            scene.TileFace(x, y, token == ' ' || char.IsDigit(token));
            if (token == 'F') scene.Flag(x, y);
            if (token == '*') scene.Mine(x, y);
            if (char.IsDigit(token)) scene.Number(x, y, token - '0');
        }
        scene.Present();
        return scene.Image;
    }

    public void Draw(MineField field, int highlight)
    {
        for (int i = 0; i < MineField.Size; i++)
        {
            int x = i % MineField.Columns * Tile, y = i / MineField.Columns * Tile;
            TileFace(x, y, field.IsOpen(i), highlight == i && !field.Finished);
            if (field.IsOpen(i)) Number(x, y, field.Nearby(i));
            else if (field.IsMarked(i))
            {
                Flag(x, y);
                if (field.State == MineState.Lost && !field.IsMine(i))
                    for (int j = 1; j < Tile - 2; j++) Bar(x + j, y + j, 2, 0xFF6D82);
            }
            else if (field.State == MineState.Lost && field.IsMine(i))
            {
                if (field.Explosion == i) Box(x, y, 15, 15, 0xFF6D70);
                Mine(x, y);
            }
            if (highlight == i && !field.Finished)
            {
                Bar(x, y, Tile, 0xFFF3AC);
                Bar(x, y + Tile - 1, Tile, 0xFFF3AC);
                Box(x, y, 1, Tile, 0xFFF3AC);
                Box(x + Tile - 1, y, 1, Tile, 0xFFF3AC);
            }
        }
        Present();
    }
}
