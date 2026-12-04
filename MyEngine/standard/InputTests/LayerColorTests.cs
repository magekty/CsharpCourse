using ConsoleEngine;

namespace EngineTests;

public class LayerColorTests
{
    [Fact]
    public void LowerLayer_CannotCoverHigherLayer()
    {
        var screen = new Screen(5, 5);
        screen.Draw(1, 1, '@', ConsoleColor.Cyan, 2);    // 플레이어 (레이어 2)

        screen.Draw(1, 1, '*', ConsoleColor.Yellow, 1);  // 나중에 그린 돌 (레이어 1)

        Assert.Equal('@', screen.GetChar(1, 1));
        Assert.Equal(ConsoleColor.Cyan, screen.GetColor(1, 1));
    }
    [Fact]
    public void SameLayer_LaterDrawWins()
    {
        var screen = new Screen(5, 5);
        screen.Draw(1, 1, 'A');

        screen.Draw(1, 1, 'B');

        Assert.Equal('B', screen.GetChar(1, 1));
    }

    [Fact]
    public void Clear_LetsAnyLayerDrawAgain()
    {
        var screen = new Screen(5, 5);
        screen.Draw(1, 1, '@', ConsoleColor.Cyan, 2);

        screen.Clear();                                   // 다음 프레임
        screen.Draw(1, 1, '*', ConsoleColor.Yellow, 1);

        Assert.Equal('*', screen.GetChar(1, 1));
    }
    [Fact]
    public void CountColorChanges_SkipsSpaces()
    {
        var screen = new Screen(5, 1);
        screen.Draw(0, 0, '*', ConsoleColor.Yellow);
        screen.Draw(2, 0, '*', ConsoleColor.Yellow);      // 사이의 공백은 색을 안 바꾼다
        screen.Draw(4, 0, '@', ConsoleColor.Cyan);

        Assert.Equal(2, screen.CountColorChanges());      // 기본 → 노랑, 노랑 → 하늘
    }
}