namespace ConsoleEngine;

public static class GameConfig
{
    public const int Width = 120;
    public const int Height = 38;
    public const int Fps = 18;
}

public class TitleScene : Scene
{
    private readonly Shape _banner = AsciiArtLibrary.CreateTitleBanner();
    private readonly Shape _previewShip = AsciiArtLibrary.CreatePlayerShip();
    private readonly Shape _previewBoss = AsciiArtLibrary.CreateDreadnoughtBoss();
    private float _elapsed;
    private int _selectedIndex;
    private readonly string[] _menuItems = { "START MISSION", "CONTROLS & SHAPE LAB", "QUIT" };

    public override void Enter()
    {
        _elapsed = 0f;
        _selectedIndex = 0;
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
        {
            _selectedIndex = (_selectedIndex - 1 + _menuItems.Length) % _menuItems.Length;
        }
        else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
        {
            _selectedIndex = (_selectedIndex + 1) % _menuItems.Length;
        }
        else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
        {
            if (_selectedIndex == 0) ChangeTo(new GameplayScene());
            else if (_selectedIndex == 1) PushScene(new ShapeShowcaseScene());
            else if (_selectedIndex == 2) QuitGame();
        }
        else if (key == ConsoleKey.Escape)
        {
            QuitGame();
        }
    }

    public override void Update(float deltaTime)
    {
        _elapsed += deltaTime;
    }

    public override void Render(Screen screen)
    {
        for (int i = 0; i < 45; i++)
        {
            int sx = (i * 29 + (int)(_elapsed * 6f)) % GameConfig.Width;
            int sy = (i * 13 + (int)(_elapsed * 2.5f)) % GameConfig.Height;
            screen.Draw(sx, sy, (i + (int)(_elapsed * 3f)) % 2 == 0 ? '.' : '+');
        }

        int bannerX = Math.Max(2, (GameConfig.Width - _banner.Width) / 2);
        _banner.Draw(screen, bannerX, 2, (ch, col, row) =>
        {
            if (ch == ' ') return ' ';
            int wave = (int)(_elapsed * 8f) + col + row;
            return (wave % 14 == 0) ? '*' : ch;
        });

        int bob = (int)MathF.Sin(_elapsed * 2.5f);
        _previewBoss.Draw(screen, 8, 13 + bob);
        _previewShip.Draw(screen, GameConfig.Width - _previewShip.Width - 10, 15 - bob);

        int menuY = 25;
        for (int i = 0; i < _menuItems.Length; i++)
        {
            string prefix = i == _selectedIndex ? ">> " : "   ";
            string label = $"{prefix}{_menuItems[i]}";
            int mx = (GameConfig.Width - label.Length) / 2;
            screen.DrawText(mx, menuY + i * 2, label);
        }

        string footer = "[W/S or Up/Down] Select   [ENTER] Confirm   [ESC] Exit";
        screen.DrawText((GameConfig.Width - footer.Length) / 2, GameConfig.Height - 2, footer);
    }
}

public class ShapeShowcaseScene : Scene
{
    private Shape _currentShape = AsciiArtLibrary.CreatePlayerShip();
    private string _shapeName = "PLAYER WARSHIP";
    private int _shapeIdx;
    private int _x = 45;
    private int _y = 14;
    private int _rotationCount;
    private bool _mirrored;

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Escape || key == ConsoleKey.B)
        {
            PopScene();
            return;
        }

        if (key == ConsoleKey.Tab || key == ConsoleKey.N)
        {
            _shapeIdx = (_shapeIdx + 1) % 4;
            _rotationCount = 0;
            _mirrored = false;
            (_currentShape, _shapeName) = _shapeIdx switch
            {
                0 => (AsciiArtLibrary.CreatePlayerShip(), "PLAYER WARSHIP"),
                1 => (AsciiArtLibrary.CreateCorvetteEnemy(), "CORVETTE"),
                2 => (AsciiArtLibrary.CreateHeavyCruiserEnemy(), "HEAVY CRUISER"),
                _ => (AsciiArtLibrary.CreateDreadnoughtBoss(), "DREADNOUGHT BOSS")
            };
        }
        else if (key == ConsoleKey.R)
        {
            _currentShape = _currentShape.RotateClockwise();
            _rotationCount = (_rotationCount + 1) % 4;
        }
        else if (key == ConsoleKey.M)
        {
            _currentShape = _currentShape.MirrorHorizontal();
            _mirrored = !_mirrored;
        }
        else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _x = Math.Max(2, _x - 3);
        else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _x = Math.Min(GameConfig.Width - _currentShape.Width - 2, _x + 3);
        else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _y = Math.Max(3, _y - 2);
        else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _y = Math.Min(GameConfig.Height - _currentShape.Height - 4, _y + 2);
    }

    public override void Render(Screen screen)
    {
        screen.DrawText(3, 1, $"SHAPE LAB | {_shapeName} | Size: {_currentShape.Width}x{_currentShape.Height} | Rot: {_rotationCount * 90} deg | MirrorH: {_mirrored}");
        screen.DrawText(3, 2, "[WASD/Arrows] Move   [R] Rotate 90 CW   [M] Mirror H   [TAB] Next Shape   [ESC/B] Back");

        for (int gx = 10; gx < GameConfig.Width - 10; gx += 10)
            for (int gy = 4; gy < GameConfig.Height - 3; gy += 4)
                screen.Draw(gx, gy, '+');

        _currentShape.Draw(screen, _x, _y);
    }
}

public class PauseScene : Scene
{
    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.P || key == ConsoleKey.Escape)
        {
            PopScene();
        }
        else if (key == ConsoleKey.Q)
        {
            ChangeTo(new TitleScene());
        }
    }

    public override void Render(Screen screen)
    {
        int boxW = 44;
        int boxH = 9;
        int bx = (GameConfig.Width - boxW) / 2;
        int by = (GameConfig.Height - boxH) / 2;

        for (int y = by; y < by + boxH; y++)
        {
            for (int x = bx; x < bx + boxW; x++)
            {
                bool border = y == by || y == by + boxH - 1 || x == bx || x == bx + boxW - 1;
                screen.Draw(x, y, border ? '#' : ' ');
            }
        }

        string title = "=== PAUSED ===";
        string resume = "[P / ESC] Resume Mission";
        string quit = "[Q] Abort to Title";
        screen.DrawText(bx + (boxW - title.Length) / 2, by + 2, title);
        screen.DrawText(bx + (boxW - resume.Length) / 2, by + 4, resume);
        screen.DrawText(bx + (boxW - quit.Length) / 2, by + 6, quit);
    }
}

public class GameOverScene : Scene
{
    private readonly int _score;
    private readonly int _wave;
    private readonly bool _victory;

    public GameOverScene(int score, int wave, bool victory)
    {
        _score = score;
        _wave = wave;
        _victory = victory;
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Enter || key == ConsoleKey.R)
        {
            ChangeTo(new GameplayScene());
        }
        else if (key == ConsoleKey.Escape || key == ConsoleKey.T)
        {
            ChangeTo(new TitleScene());
        }
    }

    public override void Render(Screen screen)
    {
        string banner = _victory ? "VICTORY! DREADNOUGHT DESTROYED!" : "MISSION FAILED - SHIP DOWN";
        string stats = $"FINAL SCORE: {_score}    REACHED WAVE: {_wave}";
        string actions = "[ENTER / R] Play Again     [ESC / T] Title Screen";

        screen.DrawText((GameConfig.Width - banner.Length) / 2, 12, banner);
        screen.DrawText((GameConfig.Width - stats.Length) / 2, 16, stats);
        screen.DrawText((GameConfig.Width - actions.Length) / 2, 21, actions);
    }
}

public class GameplayScene : Scene
{
    private readonly Random _rng = new Random();
    private GameObject _player = null!;
    private PlayerController _playerCtrl = null!;
    private int _score;
    private int _wave = 1;
    private float _spawnTimer;
    private float _elapsed;
    private bool _bossSpawnedForWave;
    private string _statusMessage = "DESTROY ENEMY FLEETS & DREADNOUGHT!";

    public override void Enter()
    {
        World.Clear();
        _score = 0;
        _wave = 1;
        _spawnTimer = 1.2f;
        _elapsed = 0f;
        _bossSpawnedForWave = false;
        _statusMessage = "WAVE 1 START!";

        Shape playerShape = AsciiArtLibrary.CreatePlayerShip();
        float startX = (GameConfig.Width - playerShape.Width) / 2f;
        float startY = GameConfig.Height - playerShape.Height - 4f;

        _player = new GameObject("Player", startX, startY);
        _player.AddComponent(new ShapeRenderer(playerShape, syncCollider: true, isSolid: false));
        _player.AddComponent(new BoxCollider(playerShape.Width, playerShape.Height) { IsSolid = false });

        _playerCtrl = _player.AddComponent(new PlayerController
        {
            MinX = 2,
            MaxX = GameConfig.Width - playerShape.Width - 2,
            MinY = 4,
            MaxY = GameConfig.Height - playerShape.Height - 2
        });
        _playerCtrl.OnFireRequested += SpawnPlayerProjectiles;

        World.Add(_player);
        SpawnWaveFormation(_wave);
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.P || key == ConsoleKey.Escape)
        {
            PushScene(new PauseScene());
        }
    }

    public override void Update(float deltaTime)
    {
        _elapsed += deltaTime;

        if (_player == null || _player.IsDestroyed || _playerCtrl.Hp <= 0)
        {
            ChangeTo(new GameOverScene(_score, _wave, victory: false));
            return;
        }

        var gameBaseInput = GetInputState();
        if (gameBaseInput != null)
        {
            _playerCtrl.UpdateInput(gameBaseInput, deltaTime);
        }

        int enemyCount = 0;
        foreach (GameObject obj in World)
        {
            if (!obj.IsDestroyed && obj.GetComponent<EnemyShip>() != null)
                enemyCount++;
        }

        if (enemyCount == 0)
        {
            _wave++;
            _bossSpawnedForWave = false;
            _score += 500;
            _statusMessage = $"WAVE {_wave} INCOMING! (+500 BONUS)";
            SpawnWaveFormation(_wave);
        }

        _spawnTimer -= deltaTime;
        if (_spawnTimer <= 0f)
        {
            SpawnDriftingHazardOrPod();
            _spawnTimer = Math.Max(1.4f, 3.2f - _wave * 0.2f);
        }

        EvaluateShapeCollisions();
    }

    private InputState? _cachedInput;
    internal void AttachInputState(InputState input) => _cachedInput = input;
    private InputState? GetInputState() => _cachedInput;

    private void SpawnWaveFormation(int wave)
    {
        if (wave % 2 == 0 && !_bossSpawnedForWave)
        {
            _bossSpawnedForWave = true;
            Shape bossShape = AsciiArtLibrary.CreateDreadnoughtBoss();
            var boss = new GameObject("Boss", (GameConfig.Width - bossShape.Width) / 2f, 3f);
            boss.AddComponent(new ShapeRenderer(bossShape, syncCollider: true));
            boss.AddComponent(new BoxCollider(bossShape.Width, bossShape.Height));
            var enemy = boss.AddComponent(new EnemyShip(180 + wave * 40, 1500, 14f + wave * 1.5f, 0f, isBoss: true));
            enemy.OnEnemyShoot += SpawnEnemyProjectile;
            World.Add(boss);
            _statusMessage = "WARNING: DREADNOUGHT BOSS DETECTED!";
            return;
        }

        Shape corvette = AsciiArtLibrary.CreateCorvetteEnemy();
        int cols = Math.Min(4, 2 + wave / 2);
        int spacing = 26;
        int startX = Math.Max(4, (GameConfig.Width - cols * spacing) / 2);

        for (int c = 0; c < cols; c++)
        {
            float ex = startX + c * spacing;
            float ey = 3f + (c % 2) * 3f;
            var go = new GameObject($"Enemy_{wave}_{c}", ex, ey);
            go.AddComponent(new ShapeRenderer(corvette, syncCollider: true));
            go.AddComponent(new BoxCollider(corvette.Width, corvette.Height));
            var enemy = go.AddComponent(new EnemyShip(40 + wave * 10, 250, (c % 2 == 0 ? 15f : -15f), 1.5f));
            enemy.OnEnemyShoot += SpawnEnemyProjectile;
            World.Add(go);
        }

        if (wave >= 2)
        {
            Shape cruiser = AsciiArtLibrary.CreateHeavyCruiserEnemy();
            var heavy = new GameObject($"Cruiser_{wave}", (GameConfig.Width - cruiser.Width) / 2f, 9f);
            heavy.AddComponent(new ShapeRenderer(cruiser, syncCollider: true));
            heavy.AddComponent(new BoxCollider(cruiser.Width, cruiser.Height));
            var enemy = heavy.AddComponent(new EnemyShip(80 + wave * 15, 500, 18f, 1.0f));
            enemy.OnEnemyShoot += SpawnEnemyProjectile;
            World.Add(heavy);
        }
    }

    private void SpawnPlayerProjectiles(float x, float y, int weaponLevel)
    {
        int dmg = 20 + (weaponLevel - 1) * 10;
        AddBullet(x, y, 0f, -52f, dmg, true, '|');

        if (weaponLevel >= 2)
        {
            AddBullet(x - 6f, y + 2f, -4f, -50f, dmg / 2 + 5, true, '/');
            AddBullet(x + 6f, y + 2f, 4f, -50f, dmg / 2 + 5, true, '\\');
        }
    }

    private void SpawnEnemyProjectile(float x, float y, bool isBoss)
    {
        if (isBoss)
        {
            AddBullet(x - 8f, y, -6f, 24f, 15, false, 'v');
            AddBullet(x, y, 0f, 28f, 18, false, 'V');
            AddBullet(x + 8f, y, 6f, 24f, 15, false, 'v');
        }
        else
        {
            AddBullet(x, y, 0f, 22f, 12, false, '!');
        }
    }

    private void AddBullet(float x, float y, float vx, float vy, int dmg, bool fromPlayer, char glyph)
    {
        var bullet = new GameObject(fromPlayer ? "PlayerShot" : "EnemyShot", x, y);
        bullet.AddComponent(new Projectile(vx, vy, dmg, fromPlayer, glyph));
        bullet.AddComponent(new BoxCollider(1, 1));
        World.Add(bullet);
    }

    private void SpawnDriftingHazardOrPod()
    {
        bool makePod = _rng.Next(0, 100) < 30;
        if (makePod)
        {
            Shape podShape = AsciiArtLibrary.CreateEnergyPod();
            float px = _rng.Next(10, GameConfig.Width - podShape.Width - 10);
            var pod = new GameObject("EnergyPod", px, 2f);
            pod.AddComponent(new ShapeRenderer(podShape, syncCollider: true));
            pod.AddComponent(new BoxCollider(podShape.Width, podShape.Height));
            pod.AddComponent(new DriftingEntity(_rng.Next(-6, 7), 11f, hp: 999, scoreValue: 200, isPickup: true));
            World.Add(pod);
        }
        else
        {
            Shape astShape = AsciiArtLibrary.CreateAsteroidLarge();
            float ax = _rng.Next(5, GameConfig.Width - astShape.Width - 5);
            var ast = new GameObject("Asteroid", ax, 2f);
            ast.AddComponent(new ShapeRenderer(astShape, syncCollider: true));
            ast.AddComponent(new BoxCollider(astShape.Width, astShape.Height));
            ast.AddComponent(new DriftingEntity(_rng.Next(-10, 11), 13f, hp: 35, scoreValue: 150, isPickup: false));
            World.Add(ast);
        }
    }

    private void SpawnExplosion(float centerX, float centerY)
    {
        Shape burst = AsciiArtLibrary.CreateExplosionBurst();
        float x = Math.Clamp(centerX - burst.Width / 2f, 1f, GameConfig.Width - burst.Width - 1f);
        float y = Math.Clamp(centerY - burst.Height / 2f, 1f, GameConfig.Height - burst.Height - 2f);

        var fx = new GameObject("Explosion", x, y);
        fx.AddComponent(new ShapeRenderer(burst, syncCollider: false));
        fx.AddComponent(new ExplosionEffect(0.4f));
        World.Add(fx);
    }

    private void EvaluateShapeCollisions()
    {
        if (_player == null || _player.IsDestroyed) return;
        var playerRenderer = _player.GetComponent<ShapeRenderer>();
        if (playerRenderer == null) return;

        int px = (int)MathF.Floor(_player.X);
        int py = (int)MathF.Floor(_player.Y);

        var shots = new List<GameObject>();
        var targets = new List<GameObject>();

        foreach (GameObject obj in World)
        {
            if (obj.IsDestroyed) continue;
            if (obj.GetComponent<Projectile>() != null) shots.Add(obj);
            else if (obj.GetComponent<EnemyShip>() != null || obj.GetComponent<DriftingEntity>() != null) targets.Add(obj);
        }

        foreach (GameObject shotObj in shots)
        {
            if (shotObj.IsDestroyed) continue;
            var proj = shotObj.GetComponent<Projectile>()!;
            int sx = (int)MathF.Floor(shotObj.X);
            int sy = (int)MathF.Floor(shotObj.Y);

            if (proj.FromPlayer)
            {
                foreach (GameObject target in targets)
                {
                    if (target.IsDestroyed) continue;
                    var tRenderer = target.GetComponent<ShapeRenderer>();
                    if (tRenderer == null) continue;

                    int tx = (int)MathF.Floor(target.X);
                    int ty = (int)MathF.Floor(target.Y);

                    if (tRenderer.Shape.HitsWorldPoint(sx, sy, tx, ty))
                    {
                        shotObj.Destroy();
                        var enemy = target.GetComponent<EnemyShip>();
                        if (enemy != null)
                        {
                            if (enemy.TakeDamage(proj.Damage))
                            {
                                _score += enemy.ScoreValue;
                                SpawnExplosion(tx + tRenderer.Shape.Width / 2f, ty + tRenderer.Shape.Height / 2f);
                                if (enemy.IsBoss)
                                {
                                    _score += 2000;
                                }
                            }
                        }
                        else
                        {
                            var drift = target.GetComponent<DriftingEntity>()!;
                            if (!drift.IsPickup)
                            {
                                drift.Hp -= proj.Damage;
                                if (drift.Hp <= 0)
                                {
                                    target.Destroy();
                                    _score += drift.ScoreValue;
                                    SpawnExplosion(tx + tRenderer.Shape.Width / 2f, ty + tRenderer.Shape.Height / 2f);
                                }
                            }
                        }
                        break;
                    }
                }
            }
            else
            {
                if (playerRenderer.Shape.HitsWorldPoint(sx, sy, px, py))
                {
                    shotObj.Destroy();
                    _playerCtrl.TakeDamage(proj.Damage);
                }
            }
        }

        foreach (GameObject target in targets)
        {
            if (target.IsDestroyed) continue;
            var tRenderer = target.GetComponent<ShapeRenderer>();
            if (tRenderer == null) continue;

            int tx = (int)MathF.Floor(target.X);
            int ty = (int)MathF.Floor(target.Y);

            if (playerRenderer.Shape.Overlaps(tRenderer.Shape, px, py, tx, ty))
            {
                var drift = target.GetComponent<DriftingEntity>();
                if (drift != null && drift.IsPickup)
                {
                    target.Destroy();
                    _playerCtrl.HealOrUpgrade();
                    _score += drift.ScoreValue;
                    _statusMessage = $"POWER POD COLLECTED! WEAPON LV.{_playerCtrl.WeaponLevel}";
                }
                else
                {
                    _playerCtrl.TakeDamage(25);
                    if (drift != null)
                    {
                        target.Destroy();
                        SpawnExplosion(tx + tRenderer.Shape.Width / 2f, ty + tRenderer.Shape.Height / 2f);
                    }
                }
            }
        }
    }

    public override void Render(Screen screen)
    {
        int hpBarLen = 20;
        int filled = Math.Clamp((int)MathF.Round((float)_playerCtrl.Hp / _playerCtrl.MaxHp * hpBarLen), 0, hpBarLen);
        string hpBar = "[" + new string('#', filled) + new string('-', hpBarLen - filled) + "]";
        string hud = $"SCORE: {_score,6} | WAVE: {_wave,2} | WPN: LV.{_playerCtrl.WeaponLevel} | HP: {hpBar} {_playerCtrl.Hp,3}/{_playerCtrl.MaxHp}";
        screen.DrawText(2, 0, hud);
        screen.DrawText(2, 1, _statusMessage);

        string bottomBar = "[WASD/Arrows] Move   [SPACE/Z] Fire   [P] Pause";
        screen.DrawText(2, GameConfig.Height - 1, bottomBar);
    }
}
