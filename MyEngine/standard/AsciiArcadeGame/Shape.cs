using System.Text;

namespace ConsoleEngine;

/// <summary>
/// 대형 멀티라인 ASCII 아트를 감싸고 회전/반전/오프셋/충돌 영역/렌더링을 제공하는 도형 클래스.
/// </summary>
public class Shape
{
    private readonly string[] _rows;

    public Shape(IEnumerable<string> rows, char transparentChar = ' ')
    {
        string[] raw = rows.ToArray();
        if (raw.Length == 0)
        {
            _rows = new[] { "" };
        }
        else
        {
            int maxLen = raw.Max(r => r.Length);
            _rows = raw.Select(r => r.PadRight(maxLen, transparentChar)).ToArray();
        }
        TransparentChar = transparentChar;
    }

    public Shape(string multilineText, char transparentChar = ' ')
        : this(multilineText.Replace("\r\n", "\n").Split('\n'), transparentChar)
    {
    }

    public char TransparentChar { get; }
    public int Width => _rows.Length > 0 ? _rows[0].Length : 0;
    public int Height => _rows.Length;
    public string[] Rows => (string[])_rows.Clone();

    public char GetCell(int col, int row)
    {
        if (col < 0 || col >= Width || row < 0 || row >= Height) return TransparentChar;
        return _rows[row][col];
    }

    public bool IsSolidCell(int col, int row)
    {
        char c = GetCell(col, row);
        return c != TransparentChar && c != '\0';
    }

    /// <summary>시계방향 90도 회전한 새 Shape를 반환한다.</summary>
    public Shape RotateClockwise()
    {
        int newW = Height;
        int newH = Width;
        string[] rotated = new string[newH];

        for (int y = 0; y < newH; y++)
        {
            var sb = new StringBuilder(newW);
            for (int x = 0; x < newW; x++)
            {
                int srcRow = Height - 1 - x;
                int srcCol = y;
                sb.Append(_rows[srcRow][srcCol]);
            }
            rotated[y] = sb.ToString();
        }

        return new Shape(rotated, TransparentChar);
    }

    /// <summary>좌우 반전한 새 Shape를 반환한다.</summary>
    public Shape MirrorHorizontal()
    {
        string[] flipped = _rows
            .Select(r => new string(r.Reverse().ToArray()))
            .ToArray();
        return new Shape(flipped, TransparentChar);
    }

    /// <summary>상하 반전한 새 Shape를 반환한다.</summary>
    public Shape MirrorVertical()
    {
        string[] flipped = _rows.Reverse().ToArray();
        return new Shape(flipped, TransparentChar);
    }

    /// <summary>월드 좌표 (originX, originY)에 투명 문자를 제외하고 그린다.</summary>
    public void Draw(Screen screen, int originX, int originY, Func<char, int, int, char>? glyphTransform = null)
    {
        for (int r = 0; r < Height; r++)
        {
            string line = _rows[r];
            for (int c = 0; c < Width; c++)
            {
                char ch = line[c];
                if (ch == TransparentChar) continue;
                int drawX = originX + c;
                int drawY = originY + r;
                char finalChar = glyphTransform != null ? glyphTransform(ch, c, r) : ch;
                screen.Draw(drawX, drawY, finalChar);
            }
        }
    }

    /// <summary>특정 (worldX, worldY) 좌표가 Shape의 불투명 픽셀과 겹치는지 검사한다.</summary>
    public bool HitsWorldPoint(int worldX, int worldY, int originX, int originY)
    {
        int localX = worldX - originX;
        int localY = worldY - originY;
        return IsSolidCell(localX, localY);
    }

    /// <summary>다른 Shape와 월드 오프셋 기준으로 픽셀 단위 중첩 여부를 검사한다.</summary>
    public bool Overlaps(Shape other, int myOriginX, int myOriginY, int otherOriginX, int otherOriginY)
    {
        int overlapLeft = Math.Max(myOriginX, otherOriginX);
        int overlapTop = Math.Max(myOriginY, otherOriginY);
        int overlapRight = Math.Min(myOriginX + Width, otherOriginX + other.Width);
        int overlapBottom = Math.Min(myOriginY + Height, otherOriginY + other.Height);

        if (overlapLeft >= overlapRight || overlapTop >= overlapBottom)
            return false;

        for (int wy = overlapTop; wy < overlapBottom; wy++)
        {
            for (int wx = overlapLeft; wx < overlapRight; wx++)
            {
                if (IsSolidCell(wx - myOriginX, wy - myOriginY) &&
                    other.IsSolidCell(wx - otherOriginX, wy - otherOriginY))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>전체 외곽 박스(Box)를 생성한다.</summary>
    public Box ToBounds(float originX, float originY)
    {
        return new Box(originX, originY, Width, Height);
    }
}
