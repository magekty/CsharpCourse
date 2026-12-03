using ConsoleEngine;

namespace EngineTests;

/// <summary>부딪힌 상대의 이름을 적어 둔다.</summary>
class HitLog : Component, ICollisionListener
{
    public readonly List<string> Hits = new List<string>();

    public void OnCollision(GameObject other) { Hits.Add(other.Name); }
}

public class BoxTests
{
    [Fact]
    public void Overlaps_WhenSharingACell()
    {
        var a = new Box(2, 3, 1, 1);
        var b = new Box(2, 3, 1, 1);

        Assert.True(a.Overlaps(b));
    }
    [Fact]
    public void Overlaps_FalseForNeighbourCells()
    {
        var a = new Box(2, 3, 1, 1);       // 칸 [2, 3)
        var b = new Box(3, 3, 1, 1);       // 칸 [3, 4) — 맞닿기만 한다

        Assert.False(a.Overlaps(b));
    }

    [Fact]
    public void Bounds_UsesTheDrawnCell()
    {
        var rock = new GameObject("rock", 2.7f, 3.2f);
        var collider = rock.AddComponent(new BoxCollider());

        Assert.Equal(2f, collider.Bounds.X);   // 그림처럼 내림한 칸
        Assert.Equal(3f, collider.Bounds.Y);
    }
}
public class WorldCollisionTests
{
    private static GameObject Make(World world, string name, float x, float y)
    {
        var obj = world.Add(new GameObject(name, x, y));
        obj.AddComponent(new BoxCollider());
        return obj;
    }

    [Fact]
    public void Overlap_NotifiesBothListeners()
    {
        var world = new World();
        var player = Make(world, "player", 5, 9);
        var rock = Make(world, "rock", 5, 9);
        var playerLog = player.AddComponent(new HitLog());
        var rockLog = rock.AddComponent(new HitLog());

        world.Update(0.05f);

        Assert.Equal(new[] { "rock" }, playerLog.Hits);
        Assert.Equal(new[] { "player" }, rockLog.Hits);
    }
    [Fact]
    public void Solid_UndoesMoveIntoWall()
    {
        var world = new World();
        var player = Make(world, "player", 5, 0);
        var wall = world.Add(new GameObject("wall", 6, 0));
        wall.AddComponent(new BoxCollider { IsSolid = true });
        world.Update(0.05f);                   // 지금 위치를 기억시킨다

        player.X = 6;                          // 벽 칸으로 한 칸 이동
        world.Update(0.05f);

        Assert.Equal(5f, player.X);            // 이동 취소
    }
    [Fact]
    public void WithoutCollider_NoNotification()
    {
        var world = new World();
        var player = Make(world, "player", 5, 9);
        var log = player.AddComponent(new HitLog());
        world.Add(new GameObject("ghost", 5, 9));   // 충돌 상자 없음

        world.Update(0.05f);

        Assert.Empty(log.Hits);
    }
}