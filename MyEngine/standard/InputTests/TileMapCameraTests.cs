using ConsoleEngine;

namespace EngineTests;

public class TileMapTests
{
    private static TileMap Room()
    {
        return new TileMap(
            "#####",
            "#S  #",
            "#  $",                    // 짧은 줄 → 나머지는 빈칸
            "#####");
    }

    [Fact]
    public void Size_FromLongestRow()
    {
        TileMap map = Room();

        Assert.Equal(5, map.Width);
        Assert.Equal(4, map.Height);
        Assert.Equal(' ', map.GetTile(4, 2));
    }
    [Fact]
    public void OutsideTheMap_IsSolid()
    {
        Assert.True(Room().IsSolid(-1, 1));
        Assert.True(Room().IsSolid(2, 99));
    }

    [Fact]
    public void Overlaps_TrueWhenBoxTouchesAWall()
    {
        TileMap map = Room();

        Assert.False(map.Overlaps(new Box(1, 1, 2, 1)));   // (1,1)–(2,1) 바닥
        Assert.True(map.Overlaps(new Box(3, 1, 2, 1)));    // (4,1)이 벽
    }

    [Fact]
    public void Find_ReturnsFirstPosition()
    {
        Assert.Equal((1, 1), Room().Find('S'));
        Assert.Equal((-1, -1), Room().Find('E'));
    }
}
public class CameraTests
{
    [Fact]
    public void Follow_InsideDeadZone_DoesNotMove()
    {
        var camera = new Camera(30, 20);                    // 가운데 = (15, 10)

        camera.Follow(17f, 11f);                            // 데드존 8×4 안

        Assert.Equal(0f, camera.X);
        Assert.Equal(0f, camera.Y);
    }

    [Fact]
    public void Follow_OutsideDeadZone_MovesByExcess()
    {
        var camera = new Camera(30, 20);

        camera.Follow(25f, 10f);                            // 가운데보다 10칸 오른쪽, 반폭 4

        Assert.Equal(6f, camera.X);
    }
    [Fact]
    public void ClampTo_StopsAtWorldEdges()
    {
        var camera = new Camera(30, 20);
        camera.X = -5f;
        camera.Y = 100f;

        camera.ClampTo(60, 30);

        Assert.Equal(0f, camera.X);
        Assert.Equal(10f, camera.Y);                        // 30 − 20
    }
    [Fact]
    public void DrawWorld_SubtractsCamera()
    {
        var screen = new Screen(10, 5);
        var camera = new Camera(10, 5);
        camera.X = 20.6f;                                   // 내림해서 20

        screen.SetView(camera);
        screen.DrawWorld(23, 2, '@');

        Assert.Equal('@', screen.GetChar(3, 2));
    }
    [Fact]
    public void TileMapRenderer_DrawsOnlyVisibleTiles()
    {
        var map = new TileMap(new string('.', 50) + "E");   // E는 x = 50
        var level = new GameObject("map");
        level.AddComponent(new TileMapRenderer(map));
        var screen = new Screen(10, 1);
        var camera = new Camera(10, 1);
        camera.X = 45f;

        screen.SetView(camera);
        level.GetComponent<TileMapRenderer>()?.Render(screen);

        Assert.Equal('E', screen.GetChar(5, 0));            // 50 − 45
    }
}