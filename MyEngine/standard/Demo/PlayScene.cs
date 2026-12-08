using ConsoleEngine;

// 플레이 — 엔진 v0.6.0: 돌과 플레이어가 컴포넌트를 붙인 GameObject가 되었다
// 플레이 — 엔진 v0.10.0: 3칸짜리 우주선과 빙글빙글 도는 돌 (문자 스프라이트 애니메이션)
class PlayScene : Scene
{
    private const float SpawnInterval = 0.3f; // 규칙 3
    private const float RockSpeed = 10f;
    private const float GoalSeconds = 60f;    // 최종 목표
    private const int ShipWidth = 3;

    // 프레임을 옆으로 이어 그린 시트를 잘라 쓴다
    private static readonly SpriteAnimation ShipIdle =
        new SpriteAnimation(SpriteSheet.Cut(ShipWidth, "<@><o>"), 0.4f);
    private static readonly SpriteAnimation RockSpin =
        new SpriteAnimation(SpriteSheet.Cut(1, "+x"), 0.1f);   // 역슬래시는 한글 글꼴에서 ₩로 보여 쓰지 않는다
    private readonly GameObject _player;
    private readonly Pool<GameObject> _rockPool = new Pool<GameObject>();
    private int _created;                     // new로 만든 돌의 수
    private float _spawnTimer;
    private float _time;

    public PlayScene()
    {
        _player = World.Add(new GameObject("player", Arena.Width / 2 - 1, Arena.Height - 1));
        _player.AddComponent(new Animator(ShipIdle, ConsoleColor.Cyan, 2));
        _player.AddComponent(new BoxCollider(ShipWidth, 1));          // 그림 크기에 맞춘 상자
        _player.AddComponent(new PlayerHit(this));
        AddPillar(6);                                     // 새 규칙: 기둥 두 개
        AddPillar(23);
        Keys.Bind(ConsoleKey.LeftArrow, new MoveCommand(this, -1));
        Keys.Bind(ConsoleKey.RightArrow, new MoveCommand(this, +1));
    }

    private void AddPillar(int x)
    {
        GameObject wall = World.Add(new GameObject("wall", x, Arena.Height - 1));
        wall.AddComponent(new CharRenderer('#', ConsoleColor.DarkGray, 1));
        wall.AddComponent(new BoxCollider { IsSolid = true });
    }

    public void MovePlayer(int dx)
    {
        float x = _player.X + dx;
        if (x >= 0 && x <= Arena.Width - ShipWidth) _player.X = x;   // 오른쪽 끝은 너비만큼 안쪽
    }

    public void GameOver()
    {
        ChangeTo(new ResultScene(false, _time, new PlayScene()));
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
            ChangeTo(new ResultScene(true, _time, new PlayScene()));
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
                ChangeTo(new ResultScene(false, _time, new PlayScene()));  // 규칙 4
        }
    }
    private void SpawnRock(int x)
    {
        GameObject rock = _rockPool.Get() ?? CreateRock();   // 쉬는 돌이 없을 때만 new
        rock.Revive(x, 0);
        World.Add(rock);
    }
    private GameObject CreateRock()
    {
        _created++;
        var rock = new GameObject("rock");
        rock.AddComponent(new CharRenderer('*', ConsoleColor.Yellow, 1));
        rock.AddComponent(new Mover(0f, RockSpeed));
        rock.AddComponent(new DestroyBelow(Arena.Height));
        rock.AddComponent(new BoxCollider());
        rock.AddComponent(new RockHit());
        rock.AddComponent(new ReturnToPool(_rockPool));
        rock.AddComponent(new Animator(RockSpin, ConsoleColor.Yellow, 1));// 빠질 때 풀로
        return rock;
    }

    public override void Render(Screen screen)            // 오브젝트는 World가 이미 그렸다
    {
        const int Hud = 10;                                // 글자판은 맨 위 레이어
        screen.DrawText(0, 0, $"TIME {(int)_time}/{(int)GoalSeconds}", ConsoleColor.White, Hud);
        screen.DrawText(0, 1, $"P: pause  OBJ {World.Count}", ConsoleColor.DarkGray, Hud);
        screen.DrawText(0, 2, $"NEW {_created} REUSE {_rockPool.ReuseCount}", ConsoleColor.DarkGray, Hud);
    }
}