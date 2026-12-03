using ConsoleEngine;

// 플레이 — 엔진 v0.6.0: 돌과 플레이어가 컴포넌트를 붙인 GameObject가 되었다
class PlayScene : Scene
{
    private const float SpawnInterval = 0.3f; // 규칙 3
    private const float RockSpeed = 10f;
    private const float GoalSeconds = 60f;    // 최종 목표

    private readonly GameObject _player;
    private float _spawnTimer;
    private float _time;

    public PlayScene()
    {
        _player = World.Add(new GameObject("player", Arena.Width / 2, Arena.Height - 1));
        _player.AddComponent(new CharRenderer('@'));
        Keys.Bind(ConsoleKey.LeftArrow, new MoveCommand(this, -1));
        Keys.Bind(ConsoleKey.RightArrow, new MoveCommand(this, +1));
    }

    public void MovePlayer(int dx)
    {
        float x = _player.X + dx;
        if (x >= 0 && x < Arena.Width) _player.X = x;    // 규칙 2
    }
    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.P) PushScene(new PauseScene());
        if (key == ConsoleKey.Escape) ChangeTo(new TitleScene());
    }

    public override void Update(float deltaTime)
    {
        _time += deltaTime;
        if (_time >= GoalSeconds)
        {
            ChangeTo(new ResultScene(true, _time));
            return;
        }
        _spawnTimer -= deltaTime;
        if (_spawnTimer <= 0f)
        {
            SpawnRock(Random.Shared.Next(Arena.Width));
            _spawnTimer = SpawnInterval;
        }
        foreach (GameObject obj in World)                // 충돌은 아직 직접 (v0.7.0에서 바뀐다)
        {
            if (obj.Name == "rock" && (int)obj.Y == (int)_player.Y && (int)obj.X == (int)_player.X)
                ChangeTo(new ResultScene(false, _time));  // 규칙 4
        }
    }
    private void SpawnRock(int x)
    {
        GameObject rock = World.Add(new GameObject("rock", x, 0));
        rock.AddComponent(new CharRenderer('*'));
        rock.AddComponent(new Mover(0f, RockSpeed));      // 초당 10칸 아래로
        rock.AddComponent(new DestroyBelow(Arena.Height));
    }

    public override void Render(Screen screen)            // 오브젝트는 World가 이미 그렸다
    {
        screen.DrawText(0, 0, $"TIME {(int)_time}/{(int)GoalSeconds}");
        screen.DrawText(0, 1, $"P: pause  OBJ {World.Count}");
    }
}