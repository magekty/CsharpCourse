using ConsoleEngine;

namespace EngineTests;

/// <summary>Update가 불린 횟수를 센다.</summary>
class CountUpdates : Component
{
    public int Count;

    public override void Update(float deltaTime) { Count++; }
}

/// <summary>첫 Update에서 다른 오브젝트를 지운다.</summary>
class DestroyOther : Component
{
    private readonly GameObject _target;

    public DestroyOther(GameObject target) { _target = target; }

    public override void Update(float deltaTime) { _target.Destroy(); }
}

/// <summary>Update마다 오브젝트를 하나 더하는 장면.</summary>
class SpawnScene : Scene
{
    public override void Update(float deltaTime) { World.Add(new GameObject("rock")); }
}
public class GameObjectTests
{
    [Fact]
    public void AddComponent_SetsOwner()
    {
        var player = new GameObject("player");

        var renderer = player.AddComponent(new CharRenderer('@'));

        Assert.Same(player, renderer.Owner);
    }

    [Fact]
    public void GetComponent_FindsByType_OrNull()
    {
        var rock = new GameObject("rock");
        rock.AddComponent(new CharRenderer('*'));
        var mover = rock.AddComponent(new Mover(0f, 10f));

        Assert.Same(mover, rock.GetComponent<Mover>());
        Assert.Null(rock.GetComponent<CountUpdates>());
    }
    [Fact]
    public void Mover_MovesByVelocityTimesDeltaTime()
    {
        var rock = new GameObject("rock", 3f, 0f);
        rock.AddComponent(new Mover(0f, 10f));
        var world = new World();
        world.Add(rock);

        world.Update(0.05f);

        Assert.Equal(0.5f, rock.Y, 0.0001f);
    }
}

public class WorldTests
{
    [Fact]
    public void Add_JoinsOnNextUpdate()
    {
        var world = new World();

        world.Add(new GameObject("rock"));
        Assert.Equal(0, world.Count);             // 아직 대기 중

        world.Update(0.05f);
        Assert.Equal(1, world.Count);
    }
    [Fact]
    public void Destroy_RemovedAtEndOfUpdate()
    {
        var world = new World();
        var rock = world.Add(new GameObject("rock"));
        world.Update(0.05f);

        rock.Destroy();
        world.Update(0.05f);

        Assert.Equal(0, world.Count);
        Assert.Null(world.Find("rock"));
    }

    [Fact]
    public void DestroyedDuringUpdate_IsNotUpdatedAfterwards()
    {
        var world = new World();
        var target = new GameObject("target");
        var counter = target.AddComponent(new CountUpdates());
        var killer = new GameObject("killer");
        killer.AddComponent(new DestroyOther(target));
        world.Add(killer);                        // killer가 먼저 갱신된다
        world.Add(target);

        world.Update(0.05f);

        Assert.Equal(0, counter.Count);
        Assert.Equal(1, world.Count);             // killer만 남는다
    }
    [Fact]
    public void SceneManager_UpdatesWorldAfterScene()
    {
        var scenes = new SceneManager();
        var scene = new SpawnScene();
        scenes.Push(scene);

        scenes.Update(0.05f);                     // 장면이 Add → 같은 프레임에 World가 합류시킨다

        Assert.Equal(1, scene.World.Count);
    }
}