using ConsoleEngine;

// STARFORGE: ASCII SIEGE - 깜빡임 개선(차분 렌더링 + 콘솔 버퍼 정렬) 적용판 (.NET 9)
TryConfigureConsole(GameConfig.Width, GameConfig.Height);

var game = new AsciiSiegeGame();
game.ShowStats = true;
game.Run();

static void TryConfigureConsole(int width, int height)
{
    try
    {
        if (OperatingSystem.IsWindows())
        {
            int targetW = Math.Min(width, Console.LargestWindowWidth);
            int targetH = Math.Min(height + 1, Console.LargestWindowHeight);
            if (targetW > 0 && targetH > 0)
            {
                if (Console.BufferWidth < targetW) Console.BufferWidth = targetW;
                Console.SetWindowSize(targetW, targetH);
                if (Console.BufferHeight < targetH) Console.BufferHeight = targetH;
            }
        }
    }
    catch
    {
        // 일부 호스트 터미널에서 창/버퍼 크기 변경이 제한된 경우 무시하고 진행
    }
}

internal sealed class AsciiSiegeGame : SceneGame
{
    private readonly InputState _mirrorInput = new InputState();

    public AsciiSiegeGame()
        : base(GameConfig.Width, GameConfig.Height, new TitleScene(), GameConfig.Fps)
    {
    }

    protected override void Input(ConsoleKey key)
    {
        _mirrorInput.Add(key);
        if (Scenes.Current is GameplayScene gameplay)
        {
            gameplay.AttachInputState(_mirrorInput);
        }
        base.Input(key);
    }

    protected override void Update(float deltaTime)
    {
        if (Scenes.Current is GameplayScene gameplay)
        {
            gameplay.AttachInputState(_mirrorInput);
        }
        base.Update(deltaTime);
        _mirrorInput.BeginFrame();
    }
}
