using System;
using System.Collections.Generic;
using ConsoleEngine;

namespace StarSeekerGame;

#region 1. 이펙트 & 장면 전환(Transition) 시스템

public sealed class Particle
{
    public float X, Y, VX, VY;
    public char Symbol;
    public float Life;
    public string Text = "";
}

public sealed class EffectManager
{
    private readonly List<Particle> _particles = new();
    private readonly Random _rng = new();

    public float ShakeTimer { get; private set; }
    public int OffsetX { get; private set; }
    public int OffsetY { get; private set; }

    public void Shake(float duration) => ShakeTimer = Math.Max(ShakeTimer, duration);

    public void SpawnBurst(int x, int y, char[] symbols, int count = 12, float life = 0.35f)
    {
        for (int i = 0; i < count; i++)
        {
            double angle = _rng.NextDouble() * Math.PI * 2.0;
            float speed = (float)(_rng.NextDouble() * 4.5 + 1.0);
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                VX = (float)(Math.Cos(angle) * speed),
                VY = (float)(Math.Sin(angle) * speed),
                Symbol = symbols[_rng.Next(symbols.Length)],
                Life = life
            });
        }
    }

    public void SpawnPopup(int x, int y, string text, float life = 0.6f)
    {
        _particles.Add(new Particle { X = x, Y = y, VY = -1.2f, Text = text, Life = life });
    }

    // 장면 교체용 디졸브/페이드 렌더링 효과
    public void TriggerTransitionEffect(int width, int height)
    {
        char[] glyphs = { '*', '+', '.', '~', 'x' };
        for (int i = 0; i < 45; i++)
        {
            _particles.Add(new Particle
            {
                X = _rng.Next(0, width),
                Y = _rng.Next(0, height),
                VX = (float)(_rng.NextDouble() * 6 - 3),
                VY = (float)(_rng.NextDouble() * 6 - 3),
                Symbol = glyphs[_rng.Next(glyphs.Length)],
                Life = 0.45f
            });
        }
    }

    public void Update(float dt)
    {
        if (ShakeTimer > 0f)
        {
            ShakeTimer -= dt;
            OffsetX = _rng.Next(-1, 2);
            OffsetY = _rng.Next(-1, 2);
        }
        else { OffsetX = 0; OffsetY = 0; }

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Life -= dt;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            if (p.Life <= 0f) _particles.RemoveAt(i);
        }
    }

    public void Render(Screen screen)
    {
        foreach (var p in _particles)
        {
            int px = (int)Math.Round(p.X) + OffsetX;
            int py = (int)Math.Round(p.Y) + OffsetY;
            if (!string.IsNullOrEmpty(p.Text)) screen.DrawText(px, py, p.Text);
            else screen.Draw(px, py, p.Symbol);
        }
    }
}

#endregion

#region 2. 커맨드 객체 정의

public sealed class CommandMove : ICommand
{
    private readonly GameplayScene _scene;
    private readonly int _dx, _dy;
    public CommandMove(GameplayScene scene, int dx, int dy) { _scene = scene; _dx = dx; _dy = dy; }
    public void Execute() => _scene.SetDirection(_dx, _dy);
}

public sealed class CommandDash : ICommand
{
    private readonly GameplayScene _scene;
    public CommandDash(GameplayScene scene) => _scene = scene;
    public void Execute() => _scene.UseDash();
}

public sealed class CommandPulse : ICommand
{
    private readonly GameplayScene _scene;
    public CommandPulse(GameplayScene scene) => _scene = scene;
    public void Execute() => _scene.UsePulse();
}

#endregion

#region 3. 타이틀 씬 (TitleScene)

public sealed class TitleScene : Scene
{
    private readonly EffectManager _effects = new();
    private float _timer;

    public override void Enter()
    {
        _effects.TriggerTransitionEffect(46, 16);
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1)
        {
            ChangeTo(new GameplayScene()); // 본 게임 시작
        }
        else if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2)
        {
            PushScene(new ShopOverlayScene(null)); // 상점 열기
        }
        else if (key == ConsoleKey.D3 || key == ConsoleKey.NumPad3)
        {
            PushScene(new KeyRebindOverlayScene(null)); // 키 설정
        }
        else if (key == ConsoleKey.Escape)
        {
            QuitGame(); // 게임 종료
        }
    }

    public override void Update(float deltaTime)
    {
        _timer += deltaTime;
        _effects.Update(deltaTime);
    }

    public override void Render(Screen screen)
    {
        // 아스키 타이틀 로고
        screen.DrawText(8, 2, "=== S T A R  S E E K E R ===");
        screen.DrawText(6, 4, "* Seek Stars. Outrun Hunters. Upgrade. *");

        char blink = ((int)(_timer * 3) % 2 == 0) ? '>' : ' ';
        screen.DrawText(10, 7, $"{blink} [1] START GAME");
        screen.DrawText(12, 8, "[2] ITEM SHOP");
        screen.DrawText(12, 9, "[3] KEY SETTINGS");
        screen.DrawText(12, 10, "[ESC] QUIT GAME");

        screen.DrawText(4, 13, "Use [1~3] or [ESC] to select options.");
        _effects.Render(screen);
    }
}

#endregion

#region 4. 메인 게임플레이 씬 (GameplayScene)

public sealed class Hunter
{
    public int X, Y;
    public float Cooldown, Interval;
    public bool Stunned;
    public Hunter(int x, int y, float interval) { X = x; Y = y; Interval = interval; Cooldown = interval; }
}

public sealed class StarItem
{
    public int X, Y;
    public bool IsSuper;
}

public sealed class GameplayScene : Scene
{
    public const int Width = 46;
    public const int TopWall = 2;
    public const int BottomWall = 14;

    private readonly bool[,] _walls = new bool[Width, 16];
    private readonly List<Hunter> _hunters = new();
    private readonly List<StarItem> _stars = new();
    private readonly EffectManager _effects = new();
    private readonly Random _rng = new();

    private int _px = 5, _py = 8, _dirX = 1, _dirY = 0;
    private float _stepTimer;
    private const float BaseStepInterval = 0.14f;

    // 인게임 능력치 및 플레이어 재화
    public int HP { get; set; } = 3;
    public int Gold { get; set; } = 100;
    public int Score { get; private set; }
    public int Stage { get; private set; } = 1;
    public float DashCooldownMax { get; set; } = 1.6f;
    public float PulseRange { get; set; } = 4.0f;

    private float _overclockTimer;
    private float _dashCdTimer;
    private float _pulseCdTimer;
    private float _invulnTimer;
    private string _banner = "Collect [*] Stars & defeat Hunters!";

    public GameplayScene(int stage = 1, int score = 0, int hp = 3, int gold = 100)
    {
        Stage = stage; Score = score; HP = hp; Gold = gold;
    }

    public override void Enter()
    {
        Keys.Bind(ConsoleKey.UpArrow, new CommandMove(this, 0, -1));
        Keys.Bind(ConsoleKey.DownArrow, new CommandMove(this, 0, 1));
        Keys.Bind(ConsoleKey.LeftArrow, new CommandMove(this, -1, 0));
        Keys.Bind(ConsoleKey.RightArrow, new CommandMove(this, 1, 0));
        Keys.Bind(ConsoleKey.Spacebar, new CommandDash(this));
        Keys.Bind(ConsoleKey.F, new CommandPulse(this));

        _effects.TriggerTransitionEffect(Width, 16);
        BuildMap();
        SpawnStage();
    }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.S || key == ConsoleKey.I)
        {
            PushScene(new ShopOverlayScene(this)); // 인게임 상점 팝업
        }
        else if (key == ConsoleKey.Escape)
        {
            ChangeTo(new TitleScene()); // 메인 메뉴로 복귀
        }
    }

    public void SetDirection(int dx, int dy) { _dirX = dx; _dirY = dy; }

    public void UseDash()
    {
        if (_dashCdTimer > 0f) return;
        _dashCdTimer = DashCooldownMax;
        _invulnTimer = 0.35f;
        _effects.SpawnBurst(_px, _py, new[] { '>', '*', '=' }, 8, 0.25f);

        for (int i = 0; i < 4; i++)
        {
            int nx = _px + _dirX, ny = _py + _dirY;
            if (!CanWalk(nx, ny)) break;
            _px = nx; _py = ny;
            CheckCollect();
            CheckHunterCollision();
        }
    }

    public void UsePulse()
    {
        if (_pulseCdTimer > 0f) return;
        _pulseCdTimer = 3.0f;
        _effects.Shake(0.2f);
        _effects.SpawnBurst(_px, _py, new[] { 'O', '*', '+' }, 16, 0.35f);

        foreach (var h in _hunters)
        {
            if (Math.Abs(h.X - _px) + Math.Abs(h.Y - _py) <= PulseRange)
            {
                h.X = Math.Clamp(h.X + Math.Sign(h.X - _px) * 2, 1, Width - 2);
                h.Y = Math.Clamp(h.Y + Math.Sign(h.Y - _py) * 2, TopWall + 1, BottomWall - 1);
                h.Stunned = true;
                h.Cooldown = 0.8f;
                _effects.SpawnPopup(h.X, h.Y - 1, "STUN!");
            }
        }
    }

    private void BuildMap()
    {
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < Width; x++)
                _walls[x, y] = y == TopWall || y == BottomWall || x == 0 || x == Width - 1;

        int[] pillars = { 12, 23, 34 };
        foreach (int cx in pillars) { _walls[cx, 5] = true; _walls[cx, 11] = true; }
    }

    private void SpawnStage()
    {
        _hunters.Clear(); _stars.Clear();
        _px = 5; _py = 8; _dirX = 1; _dirY = 0;

        int hunterCount = Math.Min(6, 1 + Stage);
        float speed = Math.Max(0.14f, 0.28f - Stage * 0.02f);
        for (int i = 0; i < hunterCount; i++) _hunters.Add(new Hunter(_rng.Next(25, Width - 2), _rng.Next(TopWall + 1, BottomWall), speed));

        for (int i = 0; i < 8 + Stage * 2; i++)
            _stars.Add(new StarItem { X = _rng.Next(3, Width - 2), Y = _rng.Next(TopWall + 1, BottomWall), IsSuper = i % 4 == 0 });
    }

    private bool CanWalk(int x, int y) => x > 0 && x < Width - 1 && y > TopWall && y < BottomWall && !_walls[x, y];

    public override void Update(float dt)
    {
        _effects.Update(dt);
        if (_overclockTimer > 0f) _overclockTimer -= dt;
        if (_dashCdTimer > 0f) _dashCdTimer -= dt;
        if (_pulseCdTimer > 0f) _pulseCdTimer -= dt;
        if (_invulnTimer > 0f) _invulnTimer -= dt;

        _stepTimer += dt;
        if (_stepTimer >= BaseStepInterval)
        {
            _stepTimer = 0f;
            int nx = _px + _dirX, ny = _py + _dirY;
            if (CanWalk(nx, ny)) { _px = nx; _py = ny; CheckCollect(); }
            CheckHunterCollision();
        }

        UpdateHunters(dt);
        CheckHunterCollision();

        if (HP <= 0) ChangeTo(new GameOverScene(Score, Stage));
        else if (_stars.Count == 0) ChangeTo(new GameplayScene(Stage + 1, Score + 300, HP, Gold + 50));
    }

    private void CheckCollect()
    {
        for (int i = _stars.Count - 1; i >= 0; i--)
        {
            var s = _stars[i];
            if (s.X == _px && s.Y == _py)
            {
                _stars.RemoveAt(i);
                Gold += s.IsSuper ? 25 : 10;
                Score += s.IsSuper ? 100 : 30;

                if (s.IsSuper)
                {
                    _overclockTimer = 4.5f;
                    _effects.Shake(0.15f);
                    _effects.SpawnPopup(_px, _py - 1, "OVERCLOCK!");
                }
                else _effects.SpawnPopup(_px, _py - 1, "+10G");
            }
        }
    }

    private void UpdateHunters(float dt)
    {
        foreach (var h in _hunters)
        {
            h.Cooldown -= dt;
            if (h.Cooldown > 0f) continue;
            h.Cooldown = h.Interval;

            int targetX = _overclockTimer > 0f ? -Math.Sign(_px - h.X) : Math.Sign(_px - h.X);
            int targetY = _overclockTimer > 0f ? -Math.Sign(_py - h.Y) : Math.Sign(_py - h.Y);

            int tx = h.X + targetX, ty = h.Y + targetY;
            if (CanWalk(tx, ty)) { h.X = tx; h.Y = ty; }
        }
    }

    private void CheckHunterCollision()
    {
        for (int i = _hunters.Count - 1; i >= 0; i--)
        {
            var h = _hunters[i];
            if (h.X != _px || h.Y != _py) continue;

            if (_overclockTimer > 0f)
            {
                Score += 200; Gold += 40;
                _effects.Shake(0.2f);
                _effects.SpawnBurst(h.X, h.Y, new[] { 'X', '#', '*' }, 12);
                _effects.SpawnPopup(h.X, h.Y - 1, "SMASH! +40G");
                _hunters[i] = new Hunter(_rng.Next(20, Width - 2), _rng.Next(TopWall + 1, BottomWall), h.Interval);
            }
            else if (_invulnTimer <= 0f)
            {
                HP--;
                _invulnTimer = 1.0f;
                _effects.Shake(0.25f);
                _effects.SpawnPopup(_px, _py - 1, "-1 HP!");
            }
        }
    }

    public override void Render(Screen screen)
    {
        int ox = _effects.OffsetX, oy = _effects.OffsetY;
        screen.DrawText(1, 0, $"STG {Stage} | HP:{HP} | Gold:{Gold}G | Pts:{Score} | [S]Shop [ESC]Menu");
        screen.DrawText(1, 1, _overclockTimer > 0f ? $"*** OVERCLOCK ({_overclockTimer:0.0}s) ***" : _banner);

        for (int y = TopWall; y <= BottomWall; y++)
            for (int x = 0; x < Width; x++)
                screen.Draw(x + ox, y + oy, _walls[x, y] ? '#' : '.');

        foreach (var s in _stars) screen.Draw(s.X + ox, s.Y + oy, s.IsSuper ? 'S' : '*');
        foreach (var h in _hunters) screen.Draw(h.X + ox, h.Y + oy, _overclockTimer > 0f ? 'v' : 'H');
        screen.Draw(_px + ox, _py + oy, '@');

        _effects.Render(screen);
    }
}

#endregion

#region 5. 상점 오버레이 씬 (ShopOverlayScene)

public sealed class ShopOverlayScene : Scene
{
    private readonly GameplayScene? _gameScene;
    public ShopOverlayScene(GameplayScene? gameScene) { _gameScene = gameScene; }

    public override void Input(ConsoleKey key)
    {
        if (_gameScene != null)
        {
            if (key == ConsoleKey.D1 && _gameScene.Gold >= 50)
            {
                _gameScene.Gold -= 50; _gameScene.HP++;
            }
            else if (key == ConsoleKey.D2 && _gameScene.Gold >= 75)
            {
                _gameScene.Gold -= 75; _gameScene.DashCooldownMax = Math.Max(0.6f, _gameScene.DashCooldownMax - 0.3f);
            }
            else if (key == ConsoleKey.D3 && _gameScene.Gold >= 100)
            {
                _gameScene.Gold -= 100; _gameScene.PulseRange += 1.5f;
            }
        }

        if (key == ConsoleKey.Escape || key == ConsoleKey.S)
        {
            PopScene(); // 상점 닫기 및 이전 장면 복귀
        }
    }

    public override void Update(float deltaTime) { }

    public override void Render(Screen screen)
    {
        int bx = 5, by = 3, w = 36, h = 9;
        for (int y = by; y < by + h; y++)
            for (int x = bx; x < bx + w; x++)
                screen.Draw(x, y, (y == by || y == by + h - 1 || x == bx || x == bx + w - 1) ? '*' : ' ');

        screen.DrawText(bx + 2, by + 1, "=== STAR SEEKER ITEM SHOP ===");
        int currentGold = _gameScene?.Gold ?? 0;
        screen.DrawText(bx + 2, by + 2, $"Current Gold: {currentGold}G");

        screen.DrawText(bx + 2, by + 4, "[1] Heal +1 HP     (50G)");
        screen.DrawText(bx + 2, by + 5, "[2] Fast Dash      (75G)");
        screen.DrawText(bx + 2, by + 6, "[3] Expand Pulse   (100G)");
        screen.DrawText(bx + 2, by + 8, "Press [1~3] to Buy, [ESC/S] Close");
    }

    internal static void DrawBox(Screen screen, int x, int y, int w, int h, string title)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                screen.Draw(xx, yy, (yy == y || yy == y + h - 1 || xx == x || xx == x + w - 1) ? '*' : ' ');
        screen.DrawText(x + 2, y, $" {title} ");
    }

    // 기존 Input, Update, Render는 그대로 유지
}

#endregion

#region 6. 조작 설정 및 게임 오버 씬

public sealed class KeyRebindOverlayScene : Scene
{
    private readonly GameplayScene? _parent;
    public KeyRebindOverlayScene(GameplayScene? parent) { _parent = parent; }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Escape || key == ConsoleKey.K) PopScene();
    }
    public override void Update(float deltaTime) { }
    public override void Render(Screen screen)
    {
        ShopOverlayScene.DrawBox(screen, 6, 3, 34, 8, "CONTROLS");
        screen.DrawText(8, 5, "Move: Arrow Keys");
        screen.DrawText(8, 6, "Dash: Spacebar  | Pulse: F");
        screen.DrawText(8, 7, "Shop: S         | Menu: ESC");
        screen.DrawText(8, 9, "Press [ESC/K] to Return");
    }



    // 기존 Input, Update, Render는 그대로 유지
}

public sealed class GameOverScene : Scene
{
    private readonly int _score, _stage;
    public GameOverScene(int score, int stage) { _score = score; _stage = stage; }

    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.R) ChangeTo(new GameplayScene());
        else if (key == ConsoleKey.Escape) ChangeTo(new TitleScene());
    }

    public override void Update(float deltaTime) { }

    public override void Render(Screen screen)
    {
        screen.DrawText(12, 4, "=== GAME OVER ===");
        screen.DrawText(10, 6, $"Reached Stage: {_stage} | Score: {_score}");
        screen.DrawText(8, 9, "[R] Restart  [ESC] Title Menu");
    }
}

#endregion

#region 7. 엔트리 포인트

public static class Program
{
    public static void Main()
    {
        // 첫 화면으로 TitleScene 전달
        var game = new SceneGame(46, 16, new TitleScene(), 20);
        game.ShowStats = true;
        game.Run();
    }
}

#endregion