using ConsoleEngine;

namespace EngineTests;

/// <summary>Reset이 불린 횟수를 센다.</summary>
class CountResets : Component
{
    public int Count;

    public override void Reset() { Count++; }
}

public class PoolTests
{
    [Fact]
    public void Get_FromEmptyPool_ReturnsNull()
    {
        var pool = new Pool<GameObject>();

        Assert.Null(pool.Get());
    }
    [Fact]
    public void ReleaseThenGet_ReturnsSameObject()
    {
        var pool = new Pool<GameObject>();
        var rock = new GameObject("rock");

        pool.Release(rock);
        GameObject? again = pool.Get();

        Assert.Same(rock, again);
        Assert.Equal(1, pool.ReuseCount);
    }
    [Fact]
    public void ReleaseTwice_KeepsOneCopy()
    {
        var pool = new Pool<GameObject>();
        var rock = new GameObject("rock");

        pool.Release(rock);
        pool.Release(rock);

        Assert.Equal(1, pool.FreeCount);
    }
    [Fact]
    public void Revive_ClearsDestroyAndResetsComponents()
    {
        var rock = new GameObject("rock", 3, 18);
        var resets = rock.AddComponent(new CountResets());
        rock.Destroy();

        rock.Revive(7, 0);

        Assert.False(rock.IsDestroyed);
        Assert.Equal(7f, rock.X);
        Assert.Equal(1, resets.Count);
    }
    [Fact]
    public void RemovedFromWorld_GoesBackToPool()
    {
        var pool = new Pool<GameObject>();
        var world = new World();
        var rock = world.Add(new GameObject("rock"));
        rock.AddComponent(new ReturnToPool(pool));
        world.Update(0.05f);

        rock.Destroy();
        world.Update(0.05f);

        Assert.Equal(0, world.Count);
        Assert.Equal(1, pool.FreeCount);
    }
    [Fact]
    public void SecondWave_CreatesNothingNew()
    {
        var pool = new Pool<GameObject>();
        var world = new World();
        int created = 0;
        for (int wave = 0; wave < 2; wave++)
        {
            for (int i = 0; i < 3; i++)            // 돌 3개 생성 (풀에 있으면 재사용)
            {
                GameObject? rock = pool.Get();
                if (rock == null)
                {
                    rock = new GameObject("rock");
                    rock.AddComponent(new ReturnToPool(pool));
                    created++;
                }
                rock.Revive(i, 0);
                world.Add(rock);
            }
            world.Update(0.05f);
            foreach (GameObject obj in world) obj.Destroy();   // 모두 화면 밖으로
            world.Update(0.05f);
        }

        Assert.Equal(3, created);                  // 두 번째 물결은 전부 재사용
        Assert.Equal(3, pool.ReuseCount);
    }
}