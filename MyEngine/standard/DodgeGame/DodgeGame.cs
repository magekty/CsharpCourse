using ConsoleEngine;

// 게임 v1.0 (태그 game-v1.0.0) — docs/system-plan.md의 규칙 ↔ 구현 대응표를 따른다
class DodgeGame : GameBase
{
    private const int Width = 30;             // 규칙 1: 30×20칸
    private const int Height = 20;
    private const float SpawnInterval = 0.3f; // 규칙 3
    private const float RockSpeed = 10f;
    private const float GoalSeconds = 60f;    // 최종 목표

    private readonly List<Rock> _rocks = new List<Rock>();
    private int _playerX = Width / 2;         // 맨 아래 줄 가운데
    private float _spawnTimer;
    private float _time;
    private float _timeScale = 1.0f;          // 0.5f, 1.0f, 2.0f
    private GameState _state = GameState.Playing;

    private bool _heavy;                      // 실험: 무거운 프레임 흉내

    public DodgeGame() : base(Width, Height)
    {
        ShowStats = true;                     // v0.3.0: FPS 보기
    }

    protected override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Escape) Quit();            // 규칙 6
        if (key == ConsoleKey.H) _heavy = !_heavy;       // 실험 켜고 끄기

        if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1) _timeScale = 1.0f;
        if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2) _timeScale = 2.0f;
        if (key == ConsoleKey.D3 || key == ConsoleKey.NumPad3) _timeScale = 0.5f;

        if (_state != GameState.Playing)
        {
            if (key == ConsoleKey.R) Restart();
            return;
        }
        if (key == ConsoleKey.LeftArrow && _playerX > 0) _playerX--;
        if (key == ConsoleKey.RightArrow && _playerX < Width - 1)
            _playerX++;                                   // 규칙 2
    }

    private void Restart()
    {
        _rocks.Clear();
        _playerX = Width / 2;
        _spawnTimer = 0f;
        _time = 0f;
        _state = GameState.Playing;
    }

    protected override void Update(float deltaTime)
    {
        if (_heavy) Thread.Sleep(70);         // 프레임마다 70ms 더 걸리게
        if (_state != GameState.Playing) return;

        float scaledDelta = deltaTime * _timeScale;

        _time += scaledDelta;
        if (_time >= GoalSeconds)
        {
            _state = GameState.Clear;
            return;
        }
        _spawnTimer -= scaledDelta;
        if (_spawnTimer <= 0f)
        {
            _rocks.Add(new Rock(Random.Shared.Next(Width)));
            _spawnTimer = SpawnInterval;
        }
        for (int i = _rocks.Count - 1; i >= 0; i--)
        {
            Rock rock = _rocks[i];
            rock.Y += RockSpeed * scaledDelta;           // 배속 반영 낙하
            if ((int)rock.Y == Height - 1 && rock.X == _playerX)
                _state = GameState.GameOver;              // 규칙 4
            if (rock.Y >= Height) _rocks.RemoveAt(i);
        }
    }

    protected override void Render(Screen screen)
    {
        foreach (Rock rock in _rocks)
            screen.Draw(rock.X, (int)rock.Y, '*');
        screen.Draw(_playerX, Height - 1, '@');
        screen.DrawText(0, 0, $"TIME {(int)_time}/{(int)GoalSeconds}");
        screen.DrawText(0, 1, $"SPD {_timeScale:0.0}x [1/2/3]");
        screen.DrawText(0, 2, _heavy ? "HEAVY ON (H)" : "H: heavy test");
        if (_state == GameState.GameOver)
            screen.DrawText(5, 9, "GAME OVER - R: retry");
        if (_state == GameState.Clear)
            screen.DrawText(6, 9, "CLEAR! - R: retry");
    }
}