using ConsoleEngine;

namespace EngineTests;

public class SpriteTests
{
    [Fact]
    public void Size_IsLongestRowByRowCount()
    {
        var ship = new Sprite(" ^ ", "<=>", " v");     // 마지막 줄이 짧다

        Assert.Equal(3, ship.Width);
        Assert.Equal(3, ship.Height);
        Assert.Equal(' ', ship[2, 2]);                 // 없는 칸은 투명
    }
    [Fact]
    public void DrawSprite_SkipsTransparentCells()
    {
        var screen = new Screen(5, 3);
        screen.DrawText(0, 0, "#####");                // 배경
        var arrow = new Sprite("> >");

        screen.DrawSprite(1, 0, arrow);

        Assert.Equal('>', screen.GetChar(1, 0));
        Assert.Equal('#', screen.GetChar(2, 0));       // 공백 칸 뒤로 배경이 보인다
        Assert.Equal('>', screen.GetChar(3, 0));
    }

    [Fact]
    public void Cut_SplitsSheetIntoFrames()
    {
        Sprite[] frames = SpriteSheet.Cut(3, "<@><o>");

        Assert.Equal(2, frames.Length);
        Assert.Equal('o', frames[1][1, 0]);
    }
}
public class AnimationTests
{
    private static SpriteAnimation Count(bool loop)
    {
        return new SpriteAnimation(SpriteSheet.Cut(1, "0123"), 0.1f, loop);   // 글자 = 프레임 번호
    }

    [Theory]
    [InlineData(0.05f, 0)]
    [InlineData(0.25f, 2)]
    [InlineData(0.45f, 0)]                             // 4프레임 = 0.4초, 한 바퀴 돌아 처음
    public void Loop_WrapsAround(float time, int expected)
    {
        Assert.Equal(expected, Count(true).FrameIndexAt(time));
    }

    [Fact]
    public void Once_StopsOnLastFrame()
    {
        var once = Count(false);

        Assert.Equal(3, once.FrameIndexAt(0.95f));
        Assert.True(once.IsFinishedAt(0.95f));
    }
    [Fact]
    public void Animator_AdvancesWithDeltaTime()
    {
        var rock = new GameObject("rock");
        var animator = rock.AddComponent(new Animator(Count(true)));
        var world = new World();
        world.Add(rock);

        world.Update(0.05f);
        world.Update(0.1f);                            // 0.15초 → 1번 프레임

        Assert.Equal(1, animator.Animation.FrameIndexAt(animator.Time));
    }
}