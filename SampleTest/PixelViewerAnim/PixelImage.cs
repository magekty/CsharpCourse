using ConsoleEngine;

class PixelImage
{
    public const char Block = '█';

    private readonly ConsoleColor?[,] _colors;

    public PixelImage(Rgb[,] pixels)
    {
        Height = pixels.GetLength(0);
        Width = pixels.GetLength(1);
        _colors = new ConsoleColor?[Height, Width];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                _colors[y, x] = ConsolePalette.Match(pixels[y, x]);
    }

    public int Width { get; }
    public int Height { get; }

    public ConsoleColor? GetColor(int x, int y) => _colors[y, x];

    public void Draw(Screen screen, int left, int top, int firstRow, int rowCount, int layer)
    {
        int lastRow = Math.Min(Height, firstRow + rowCount);
        for (int y = firstRow; y < lastRow; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                ConsoleColor? color = _colors[y, x];
                if (color == null) continue;
                int row = top + y - firstRow;
                screen.Draw(left + x * 2, row, Block, color.Value, layer);
                screen.Draw(left + x * 2 + 1, row, Block, color.Value, layer);
            }
        }
    }

    public void DrawFull(Screen screen, int left, int top, int layer)
    {
        Draw(screen, left, top, 0, Height, layer);
    }
}