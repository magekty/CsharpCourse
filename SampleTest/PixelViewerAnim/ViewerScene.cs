using ConsoleEngine;

class ViewerScene : Scene
{
    public const int Width = 72;
    public const int Height = 36;
    private const int ImageTop = 2;
    private const int ImageRows = Height - 5;
    private const int BackLayer = 0, SpriteLayer = 1, EffectLayer = 2, TextLayer = 3;

    private readonly string _folder;
    private List<ImageEntry> _entries = new();
    private int _index;
    private int _scroll;

    private bool _animationMode = true;
    private bool _paused = false;
    private double _animTime = 0.0;

    private PixelImage? _bgImage;
    private PixelImage? _faceImage;
    private PixelImage? _heartImage;
    private PixelImage? _ratImage;

    public ViewerScene(string folder)
    {
        _folder = folder;
        Reload();
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Escape) { QuitGame(); return; }
        if (key == ConsoleKey.R) { Reload(); _animTime = 0.0; return; }
        if (key == ConsoleKey.M) { _animationMode = !_animationMode; return; }

        if (_animationMode)
        {
            if (key == ConsoleKey.Spacebar || key == ConsoleKey.Enter)
                _paused = !_paused;
            else if (key == ConsoleKey.RightArrow)
                _animTime = (_animTime + 0.5) % 8.0;
            else if (key == ConsoleKey.LeftArrow)
                _animTime = (_animTime - 0.5 + 8.0) % 8.0;
            return;
        }

        if (_entries.Count == 0) return;
        if (key == ConsoleKey.RightArrow) Show(_index + 1);
        if (key == ConsoleKey.LeftArrow) Show(_index - 1);
        if (key == ConsoleKey.DownArrow) _scroll = Math.Min(_scroll + 1, MaxScroll());
        if (key == ConsoleKey.UpArrow) _scroll = Math.Max(_scroll - 1, 0);
    }

    public override void Update(float deltaTime)
    {
        if (_animationMode && !_paused)
        {
            _animTime = (_animTime + deltaTime) % 8.0; // double + float는 자동으로 double이 됩니다.
        }
    }

    private void Reload()
    {
        _entries = ImageFolder.Load(_folder);
        _index = Math.Clamp(_index, 0, Math.Max(0, _entries.Count - 1));
        _scroll = 0;

        _bgImage = FindByName("background.bmp") ?? (_entries.Count > 0 ? _entries[0].Image : null);
        _faceImage = FindByName("face.bmp");
        _heartImage = FindByName("heart.bmp");
        _ratImage = FindByName("rat.bmp");
    }

    private PixelImage? FindByName(string targetName)
    {
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.FileName, targetName, StringComparison.OrdinalIgnoreCase))
                return entry.Image;
        }
        return null;
    }

    private void Show(int index)
    {
        _index = (index + _entries.Count) % _entries.Count;
        _scroll = 0;
    }

    private int MaxScroll()
    {
        PixelImage? image = _entries[_index].Image;
        return image == null ? 0 : Math.Max(0, image.Height - ImageRows);
    }

    public override void Render(Screen screen)
    {
        screen.DrawText(0, Height - 1,
            "M: mode(Anim/View)  Space: pause  <- ->: seek/prev-next  R: reload  Esc: quit",
            ConsoleColor.DarkGray, TextLayer);

        if (_entries.Count == 0)
        {
            screen.DrawText(0, 0, "No .bmp files in the Images folder", ConsoleColor.Yellow, TextLayer);
            screen.DrawText(0, ImageTop, "Place background.bmp, face.bmp, heart.bmp, rat.bmp in Images and press R", ConsoleColor.Gray, TextLayer);
            return;
        }

        if (_animationMode)
        {
            RenderAnimation(screen);
        }
        else
        {
            RenderViewer(screen);
        }
    }

    private void RenderAnimation(Screen screen)
    {
        string status = _paused ? "PAUSED" : "PLAYING";
        screen.DrawText(0, 0, $"[ANIMATION - {status}] t={_animTime:0.0}s / 8.0s  (Press M for single BMP viewer)",
            ConsoleColor.Cyan, TextLayer);

        // 32x32 배경을 콘솔 64x32 영역에 배치
        int bgW = _bgImage?.Width ?? 32;
        int bgH = _bgImage?.Height ?? 32;
        int canvasW = bgW * 2;
        int canvasH = bgH;
        int baseLeft = Math.Max(0, (Width - canvasW) / 2);
        int baseTop = 2;

        if (_bgImage != null)
        {
            _bgImage.DrawFull(screen, baseLeft, baseTop, BackLayer);
        }

        // 육지(오른쪽 밭/풀밭 구역)에 위치한 쥐(rat.bmp)
        int ratLeft = baseLeft + (bgW - 14) * 2;
        int ratTop = baseTop + (bgH - 15);
        if (_ratImage != null)
        {
            _ratImage.DrawFull(screen, ratLeft, ratTop, SpriteLayer);
        }

        // 0.0s ~ 4.2s: 바다 위를 건너 육지 쪽 쥐에게 이동하는 사람 얼굴(face.bmp)
        double moveProgress = Math.Clamp(_animTime / 4.2, 0.0, 1.0);
        int startFaceX = baseLeft + 2;
        int endFaceX = ratLeft - 24;
        int faceX = (int)Math.Round(startFaceX + (endFaceX - startFaceX) * moveProgress);

        // 바다 건널 때 출렁이는 파도/보행 효과
        double bobOffset = (_animTime < 4.5)
            ? Math.Sin(_animTime * 7.0) * 1.3
            : Math.Sin(_animTime * 4.0) * 0.4;
        int baseFaceY = baseTop + (bgH - 16);
        int faceY = (int)Math.Round(baseFaceY + bobOffset);

        if (_faceImage != null)
        {
            _faceImage.DrawFull(screen, faceX, faceY, SpriteLayer);
        }

        // 3.5s 이후: 쥐에게 다가가 하트(heart.bmp)와 "사랑해" 전달
        if (_animTime >= 3.5)
        {
            double loveT = _animTime - 3.5;
            int heartFloat = (int)Math.Round(Math.Sin(loveT * 3.5) * 1.5);
            int heartX = (faceX + ratLeft) / 2;
            int heartY = Math.Max(baseTop, faceY - 12 + heartFloat);

            if (_heartImage != null)
            {
                _heartImage.DrawFull(screen, heartX, heartY, EffectLayer);
            }

            screen.DrawText(Math.Max(0, faceX), Math.Max(1, faceY - 2),
                "사랑해 ♥", ConsoleColor.Magenta, TextLayer);
        }

        string caption = _animTime < 4.2
            ? "얼굴이 바다를 건너 육지의 쥐에게 다가가고 있어요..."
            : "쥐에게 다가가 \"사랑해\"라고 마음을 전해요!";
        screen.DrawText(baseLeft, baseTop + canvasH, caption, ConsoleColor.Yellow, TextLayer);
    }

    private void RenderViewer(Screen screen)
    {
        ImageEntry entry = _entries[_index];
        string title = $"[VIEWER {_index + 1}/{_entries.Count}] {Ascii(entry.FileName)}";
        PixelImage? image = entry.Image;
        if (image == null)
        {
            screen.DrawText(0, 0, title, ConsoleColor.White, TextLayer);
            screen.DrawText(0, ImageTop, "cannot read: " + entry.Error, ConsoleColor.Red, TextLayer);
            return;
        }
        int rows = Math.Min(image.Height, ImageRows);
        int left = (Width - image.Width * 2) / 2;
        int top = ImageTop + (ImageRows - rows) / 2;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < image.Width; x++)
                screen.Draw(left + x * 2, top + y, '.', ConsoleColor.DarkGray, BackLayer);
        image.Draw(screen, left, top, _scroll, rows, SpriteLayer);
        title += $"  {image.Width}x{image.Height}";
        if (MaxScroll() > 0) title += $"  rows {_scroll + 1}-{_scroll + rows} of {image.Height}";
        screen.DrawText(0, 0, title, ConsoleColor.White, TextLayer);
    }

    private static string Ascii(string text)
    {
        char[] chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] > '~') chars[i] = '?';
        return new string(chars);
    }
}