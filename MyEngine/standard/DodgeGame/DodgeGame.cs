using ConsoleEngine;

// 게임 v1.0 (태그 game-v1.0.0) — docs/system-plan.md의 규칙 ↔ 구현 대응표를 따른다
class DodgeGame : GameBase
{
    private const int Width = 30;               // 규칙 1: 30×20칸
    private const int Height = 20;
    private const float SpawnInterval = 0.3f;   // 규칙 3
    private const float RockSpeed = 10f;
    private const float GoalSeconds = 60f;      // 최종 목표

    // 차지 공격 설정
    private const float MinChargeSeconds = 0.35f;   // 최소 차지 시간
    private const float MaxChargeSeconds = 1.00f;   // 최대 차지 시간
    private const float ReleaseGraceSeconds = 0.14f;// 키 반복 끊김으로 '뗌' 판정할 유예 시간
    private const float AttackEffectSeconds = 0.18f;// 공격 이펙트 표시 시간

    private readonly List<Rock> _rocks = new List<Rock>();
    private int _playerX = Width / 2;           // 맨 아래 줄 가운데
    private float _spawnTimer;
    private float _time;
    private float _timeScale = 1.0f;            // 0.5f, 1.0f, 2.0f
    private GameState _state = GameState.Playing;

    private bool _heavy;                        // 실험: 무거운 프레임 흉내
    private bool _wasd;                         // 조작: 화살표 ↔ A/D

    // 차지 및 공격 이펙트 상태
    private bool _isCharging;
    private float _chargeTime;
    private float _releaseTimer;
    private float _attackEffectTimer;
    private int _attackHalfWidth;               // 발사된 공격의 좌우 반경(칸 수)

    public DodgeGame() : base(Width, Height)
    {
        ShowStats = true;
        Keys.Bind(ConsoleKey.LeftArrow, new MoveCommand(this, -1));   // v0.4.0
        Keys.Bind(ConsoleKey.RightArrow, new MoveCommand(this, +1));
        Keys.Bind(ConsoleKey.Spacebar, new ChargeAttackCommand(this));
    }

    /// <summary>MoveCommand가 부른다. 진행 중일 때만, 화면 안에서만 움직인다.</summary>
    public void MovePlayer(int dx)
    {
        if (_state != GameState.Playing) return;
        int x = _playerX + dx;
        if (x >= 0 && x < Width) _playerX = x;          // 규칙 2
    }

    /// <summary>ChargeAttackCommand가 부른다. 스페이스 입력을 받아 차지를 시작/유지한다.</summary>
    public void RegisterChargeInput()
    {
        if (_state != GameState.Playing) return;
        _isCharging = true;
        _releaseTimer = ReleaseGraceSeconds;
    }

    protected override void Input(ConsoleKey key)    // 묶이지 않은 키만 온다
    {
        if (key == ConsoleKey.Escape) Quit();            // 규칙 6
        if (key == ConsoleKey.K) SwapControls();
    }

    private void SwapControls()
    {
        if (_wasd)
        {
            Keys.Rebind(ConsoleKey.A, ConsoleKey.LeftArrow);
            Keys.Rebind(ConsoleKey.D, ConsoleKey.RightArrow);
        }
        else
        {
            Keys.Rebind(ConsoleKey.LeftArrow, ConsoleKey.A);
            Keys.Rebind(ConsoleKey.RightArrow, ConsoleKey.D);
        }
        _wasd = !_wasd;
    }

    private void Restart()
    {
        _rocks.Clear();
        _playerX = Width / 2;
        _spawnTimer = 0f;
        _time = 0f;
        _isCharging = false;
        _chargeTime = 0f;
        _releaseTimer = 0f;
        _attackEffectTimer = 0f;
        _attackHalfWidth = 0;
        _state = GameState.Playing;
    }

    protected override void Update(float deltaTime)
    {
        if (_heavy) Thread.Sleep(70);         // 프레임마다 70ms 더 걸리게
        if (_state != GameState.Playing)
        {
            if (Keyboard.WasPressed(ConsoleKey.R)) Restart();   // 이번 프레임에 R?
            return;
        }

        float scaledDelta = deltaTime * _timeScale;

        UpdateChargeAndAttack(deltaTime, scaledDelta);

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
            {
                _state = GameState.GameOver;              // 규칙 4
                return;
            }
            if (rock.Y >= Height) _rocks.RemoveAt(i);
        }
    }

    private void UpdateChargeAndAttack(float rawDelta, float scaledDelta)
    {
        if (_attackEffectTimer > 0f)
        {
            _attackEffectTimer -= rawDelta;
            if (_attackEffectTimer <= 0f)
            {
                _attackEffectTimer = 0f;
                _attackHalfWidth = 0;
            }
        }

        if (!_isCharging) return;

        // 차지 시간은 실제 경과 시간(rawDelta) 기준으로 누적해 배속 변경과 무관하게 조작감 유지
        _chargeTime = MathF.Min(_chargeTime + rawDelta, MaxChargeSeconds);
        _releaseTimer -= rawDelta;

        if (_releaseTimer <= 0f)
        {
            bool chargedEnough = _chargeTime >= MinChargeSeconds;
            float ratio = Math.Clamp(
                (_chargeTime - MinChargeSeconds) / MathF.Max(0.01f, MaxChargeSeconds - MinChargeSeconds),
                0f,
                1f
            );

            _isCharging = false;
            _chargeTime = 0f;
            _releaseTimer = 0f;

            if (chargedEnough)
            {
                // 최소 차지: 좌우 1칸(총 3칸), 최대 차지: 좌우 3칸(총 7칸) 수직 차지 빔
                int halfWidth = 1 + (int)MathF.Round(ratio * 2f);
                FireChargeAttack(halfWidth);
            }
        }
    }

    private void FireChargeAttack(int halfWidth)
    {
        int minX = Math.Max(0, _playerX - halfWidth);
        int maxX = Math.Min(Width - 1, _playerX + halfWidth);

        for (int i = _rocks.Count - 1; i >= 0; i--)
        {
            int rockX = _rocks[i].X;
            if (rockX >= minX && rockX <= maxX)
            {
                _rocks.RemoveAt(i);
            }
        }

        _attackHalfWidth = halfWidth;
        _attackEffectTimer = AttackEffectSeconds;
    }

    protected override void Render(Screen screen)
    {
        if (_attackEffectTimer > 0f)
        {
            int minX = Math.Max(0, _playerX - _attackHalfWidth);
            int maxX = Math.Min(Width - 1, _playerX + _attackHalfWidth);
            char beamChar = _attackHalfWidth >= 3 ? '#' : '|';

            for (int y = 0; y < Height - 1; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    screen.Draw(x, y, beamChar);
                }
            }
        }

        foreach (Rock rock in _rocks)
            screen.Draw(rock.X, (int)rock.Y, '*');

        screen.Draw(_playerX, Height - 1, '@');

        screen.DrawText(0, 0, $"TIME {(int)_time}/{(int)GoalSeconds}");
        screen.DrawText(0, 1, $"SPD {_timeScale:0.0}x [1/2/3]");
        screen.DrawText(0, 2, _heavy ? "HEAVY ON (H)" : "H: heavy test");
        screen.DrawText(0, 3, _wasd ? "MOVE A/D (K)" : "MOVE <-/-> (K)");

        if (_isCharging)
        {
            int pct = (int)((_chargeTime / MaxChargeSeconds) * 100f);
            string readyTag = _chargeTime >= MinChargeSeconds ? "READY" : "CHARGING";
            screen.DrawText(0, 4, $"CHG {pct,3}% ({readyTag})");
        }

        if (_state == GameState.GameOver)
            screen.DrawText(5, 9, "GAME OVER - R: retry");
        if (_state == GameState.Clear)
            screen.DrawText(6, 9, "CLEAR! - R: retry");
    }

    private sealed class ChargeAttackCommand : ICommand
    {
        private readonly DodgeGame _game;
        public ChargeAttackCommand(DodgeGame game) => _game = game;
        public void Execute() => _game.RegisterChargeInput();
    }
}