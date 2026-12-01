using System;
using System.Collections.Generic;
using ConsoleEngine;
using System.Runtime.InteropServices;

namespace PlatformerGame;

public enum GameStatus { Playing, GameOver }

internal static class SmoothInput
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private const int VK_LEFT = 0x25;
    private const int VK_RIGHT = 0x27;
    private const int VK_SPACE = 0x20;

    public static bool IsLeftHeld() => (GetAsyncKeyState(VK_LEFT) & 0x8000) != 0;
    public static bool IsRightHeld() => (GetAsyncKeyState(VK_RIGHT) & 0x8000) != 0;
    public static bool IsJumpHeld() => (GetAsyncKeyState(VK_SPACE) & 0x8000) != 0;
}
public struct Vector2
{
    public float X;
    public float Y;

    public Vector2(float x, float y) { X = x; Y = y; }
    public Vector2 Clone() => new Vector2(X, Y);
}

public class Tile
{
    public char Symbol { get; set; }
    public bool Solid { get; set; }
    public bool IsHazard { get; set; }
    public bool IsJumpPad { get; set; }

    public Tile(char symbol, bool solid, bool isHazard = false, bool isJumpPad = false)
    {
        Symbol = symbol;
        Solid = solid;
        IsHazard = isHazard;
        IsJumpPad = isJumpPad;
    }
}

public class GameObject
{
    public Vector2 Position;
    public Vector2 Velocity;
    public char Symbol;
    public bool UseGravity = true;
    public bool OnGround = false;
    public bool Active = true;
    public float AnimTime = 0f;

    public GameObject(float x, float y, char symbol)
    {
        Position = new Vector2(x, y);
        Velocity = new Vector2(0, 0);
        Symbol = symbol;
    }

    public virtual void Update(float dt, Map map) { }
}

public class Player : GameObject
{
    public float BaseMoveSpeed = 8.0f;
    public float JumpSpeed = 12.0f;
    public int Hp = 3;
    public float Score = 0f;
    public float Distance = 0f;
    public float ElapsedTime = 0f;
    public float AvgSpeedMps = 0f;
    public float PaceMultiplier = 1.0f;
    public int ObjectChain = 0;
    public float ObjectChainTimer = 0f;
    public int ObjectsUsed = 0;
    public float LastMilestoneMeters = 0f;
    public float InvulnTimer = 0f;
    public float StompGraceTimer = 0f;

    // Coyote & Jump Buffer
    public float CoyoteTimeDuration = 0.07f; // 70ms
    public float CoyoteTimer = 0f;
    public float JumpBufferTimer = 0f;

    public int StompCombo = 0;

    public Player(float x, float y) : base(x, y, '@') { }

    public void UpdateTimersAndPace(float dt)
    {
        ElapsedTime += dt;
        Distance = Math.Max(Distance, Position.X);
        AvgSpeedMps = ElapsedTime > 0 ? Distance / ElapsedTime : 0;
        PaceMultiplier = Math.Clamp(1.0f + (AvgSpeedMps / 5.0f), 1.0f, 3.0f);

        if (ObjectChainTimer > 0)
        {
            ObjectChainTimer -= dt;
            if (ObjectChainTimer <= 0) ObjectChain = 0;
        }

        if (InvulnTimer > 0) InvulnTimer -= dt;
        if (StompGraceTimer > 0) StompGraceTimer -= dt;

        // Score milestones (50m)
        if (Distance - LastMilestoneMeters >= 50f)
        {
            Score += 500 * PaceMultiplier;
            LastMilestoneMeters = Distance;
        }
    }

    public void RegisterObjectUse()
    {
        ObjectsUsed++;
        ObjectChain++;
        ObjectChainTimer = 1.65f;
        Score += 100 * PaceMultiplier * (1 + ObjectChain * 0.2f);
    }

    public void OnStompEnemy(bool isAirborne)
    {
        StompCombo++;
        RegisterObjectUse();
        Velocity.Y = -10.0f; // Rebound
        Velocity.X += 3.0f;  // Stomp horizontal boost
        StompGraceTimer = 0.15f;
    }

    public void TakeDamage()
    {
        if (InvulnTimer > 0 || StompGraceTimer > 0) return;
        Hp--;
        InvulnTimer = 1.05f;
        Velocity.X = -4.0f;
        Velocity.Y = -6.0f;
    }
}

public class Enemy : GameObject
{
    public float Scale = 1.0f;
    public bool Aggressive = false;
    public bool Airborne = false;
    public float BaseY;
    public float PatrolSpeed = 3.0f;
    public float Dir = -1.0f;

    public Enemy(float x, float y, char symbol, bool airborne = false) : base(x, y, symbol)
    {
        Airborne = airborne;
        UseGravity = !airborne;
        BaseY = y;
    }

    public override void Update(float dt, Map map)
    {
        AnimTime += dt;
        if (Airborne)
        {
            Position.X += Dir * PatrolSpeed * dt;
            Position.Y = BaseY + MathF.Sin(AnimTime * 3.0f) * 1.5f;
        }
        else
        {
            Position.X += Dir * PatrolSpeed * dt;
        }
    }
}

public class Item : GameObject
{
    public float Value = 200f;
    public float Phase = 0f;
    private float _baseY;

    public Item(float x, float y) : base(x, y, '*')
    {
        UseGravity = false;
        _baseY = y;
    }

    public override void Update(float dt, Map map)
    {
        Phase += dt * 4.0f;
        Position.Y = _baseY + MathF.Sin(Phase) * 0.3f;
    }
}

public class Map
{
    public const int Rows = 18;
    private readonly List<List<Tile>> _grid = new List<List<Tile>>();

    public Map()
    {
        for (int r = 0; r < Rows; r++) _grid.Add(new List<Tile>());
        AppendStarterSection();
    }

    public int Cols => _grid[0].Count;

    public Tile GetTile(int x, int y)
    {
        if (y < 0 || y >= Rows || x < 0) return new Tile(' ', false);
        if (x >= Cols) return new Tile(' ', false);
        return _grid[y][x];
    }

    public void EnsureAhead(int targetX, List<Enemy> enemies, List<Item> items)
    {
        while (Cols < targetX + 40)
        {
            AppendRandomChunk(enemies, items);
        }
    }

    private void AppendStarterSection()
    {
        for (int c = 0; c < 30; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                if (r >= Rows - 2) _grid[r].Add(new Tile('#', true));
                else _grid[r].Add(new Tile(' ', false));
            }
        }
    }

    private void AppendRandomChunk(List<Enemy> enemies, List<Item> items)
    {
        int startCol = Cols;
        int chunkWidth = 20;
        var rnd = Random.Shared;

        bool hasPit = startCol > 50 && rnd.Next(100) < 40;
        int pitStart = startCol + 5;
        int pitWidth = rnd.Next(2, 5);

        for (int c = startCol; c < startCol + chunkWidth; c++)
        {
            bool isPit = hasPit && (c >= pitStart && c < pitStart + pitWidth);

            for (int r = 0; r < Rows; r++)
            {
                if (isPit)
                {
                    _grid[r].Add(new Tile(' ', false));
                }
                else if (r >= Rows - 2)
                {
                    _grid[r].Add(new Tile('#', true));
                }
                else
                {
                    _grid[r].Add(new Tile(' ', false));
                }
            }
        }

        // Add Jump Pad
        if (rnd.Next(100) < 30)
        {
            int jpCol = startCol + 2;
            _grid[Rows - 3][jpCol] = new Tile('J', false, false, true);
        }

        // Add Spikes
        if (rnd.Next(100) < 25)
        {
            int spikeCol = startCol + 10;
            if (spikeCol < startCol + chunkWidth)
                _grid[Rows - 3][spikeCol] = new Tile('T', false, true, false);
        }

        // Spawn Ground Enemy
        if (rnd.Next(100) < 60)
        {
            enemies.Add(new Enemy(startCol + 8, Rows - 3, 'E'));
        }

        // Spawn Airborne Enemy
        if (rnd.Next(100) < 40)
        {
            enemies.Add(new Enemy(startCol + 14, Rows - 7, 'A', airborne: true));
        }

        // Spawn Star Item
        if (rnd.Next(100) < 70)
        {
            items.Add(new Item(startCol + 6, Rows - 5));
        }
    }
}

public class Physics
{
    public float Gravity = 25.0f;

    public void ApplyGravity(GameObject obj, float dt)
    {
        if (obj.UseGravity && !obj.OnGround)
        {
            obj.Velocity.Y += Gravity * dt;
        }
    }

    public void MoveAndCollide(GameObject obj, Map map, float dt)
    {
        // Horizontal
        obj.Position.X += obj.Velocity.X * dt;

        // Vertical
        obj.Position.Y += obj.Velocity.Y * dt;

        int tileX = (int)MathF.Floor(obj.Position.X);
        int tileY = (int)MathF.Floor(obj.Position.Y + 1.0f);

        Tile tileBelow = map.GetTile(tileX, tileY);
        if (tileBelow.Solid)
        {
            obj.Position.Y = tileY - 1;
            obj.Velocity.Y = 0;
            obj.OnGround = true;
        }
        else
        {
            obj.OnGround = false;
        }
    }
}

public class PlatformerGame : GameBase
{
    private const int ViewWidth = 60;
    private const int ViewHeight = 20;

    private Player _player;
    private Map _map;
    private Physics _physics;
    private List<Enemy> _enemies = new List<Enemy>();
    private List<Item> _items = new List<Item>();
    private float _cameraX = 0f;
    private GameStatus _status = GameStatus.Playing;

    private int _moveDir = 0;          // -1: 좌측 이동, 0: 정지, 1: 우측 이동
    private float _moveHoldTimer = 0f; // 콘솔 키 입력 간격 보정 타이머 (초 단위)
    private bool _jumpRequested;

    private bool _prevJumpHeld = false;

    public PlatformerGame() : base(ViewWidth, ViewHeight, framesPerSecond: 30)
    {
        ShowStats = false;
        ResetGame();

        Keys.Bind(ConsoleKey.LeftArrow, new MoveCmd(this, -1));
        Keys.Bind(ConsoleKey.RightArrow, new MoveCmd(this, 1));
        Keys.Bind(ConsoleKey.Spacebar, new JumpCmd(this));
    }

    public void SetMove(int dir)
    {
        _moveDir = Math.Clamp(dir, -1, 1);
        _moveHoldTimer = 0.18f; // 콘솔 키 반복 지연 시간 동안 이동 유지
    }
    private static float MoveTowards(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
            return target;

        return current + MathF.Sign(target - current) * maxDelta;
    }

    public void RequestJump()
    {
        _jumpRequested = true;
    }

    private void ResetGame()
    {
        _enemies.Clear();
        _items.Clear();
        _map = new Map();
        _physics = new Physics();
        _player = new Player(3, Map.Rows - 3);
        _cameraX = 0f;
        _status = GameStatus.Playing;
    }

    protected override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Escape) Quit();
        if (_status == GameStatus.GameOver && key == ConsoleKey.R) ResetGame();
    }

    protected override void Update(float deltaTime)
    {
        if (_status == GameStatus.GameOver) return;

        // 1. 좌/우 동시 입력 계산 (둘 다 누르면 0, 한쪽만 누르면 -1 또는 +1)
        int moveInput = 0;
        if (SmoothInput.IsLeftHeld()) moveInput -= 1;
        if (SmoothInput.IsRightHeld()) moveInput += 1;

        // 2. 지면/공중 반응 속도를 다르게 주어 부드러운 조작감 구현
        float targetVx = moveInput * _player.BaseMoveSpeed;
        float accelRate = _player.OnGround
            ? (moveInput != 0 ? 45f : 35f)   // 지상: 빠른 출발과 자연스러운 멈춤
            : (moveInput != 0 ? 28f : 12f);  // 공중: 점프 관성을 살리면서 부드러운 방향 전환

        _player.Velocity.X = MoveTowards(_player.Velocity.X, targetVx, accelRate * deltaTime);

        // 3. 코요테 타임 & 점프 버퍼 (점프 키를 누른 순간만 Edge로 감지)
        if (_player.OnGround)
        {
            _player.CoyoteTimer = _player.CoyoteTimeDuration;
            _player.StompCombo = 0;
        }
        else
        {
            _player.CoyoteTimer = MathF.Max(0f, _player.CoyoteTimer - deltaTime);
        }

        bool jumpHeldNow = SmoothInput.IsJumpHeld() || _jumpRequested;
        bool jumpJustPressed = jumpHeldNow && !_prevJumpHeld;
        _prevJumpHeld = jumpHeldNow;
        _jumpRequested = false;

        if (jumpJustPressed)
        {
            _player.JumpBufferTimer = 0.12f;
        }
        else
        {
            _player.JumpBufferTimer = MathF.Max(0f, _player.JumpBufferTimer - deltaTime);
        }

        if (_player.JumpBufferTimer > 0f && _player.CoyoteTimer > 0f)
        {
            _player.Velocity.Y = -_player.JumpSpeed;
            _player.OnGround = false;
            _player.CoyoteTimer = 0f;
            _player.JumpBufferTimer = 0f;
        }

        // Apply physics
        _physics.ApplyGravity(_player, deltaTime);
        _physics.MoveAndCollide(_player, _map, deltaTime);
        _player.UpdateTimersAndPace(deltaTime);

        // Map generation
        _map.EnsureAhead((int)_player.Position.X, _enemies, _items);

        // Jump pad check
        Tile currentTile = _map.GetTile((int)_player.Position.X, (int)_player.Position.Y);
        if (currentTile.IsJumpPad)
        {
            _player.Velocity.Y = -15.0f;
            _player.RegisterObjectUse();
        }
        if (currentTile.IsHazard)
        {
            _player.TakeDamage();
        }

        // Enemies update & Stomp / Hit check
        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            var e = _enemies[i];
            e.Update(deltaTime, _map);
            if (!e.Airborne) _physics.ApplyGravity(e, deltaTime);
            _physics.MoveAndCollide(e, _map, deltaTime);

            // Distance check with Player
            float dx = MathF.Abs(_player.Position.X - e.Position.X);
            float dy = _player.Position.Y - e.Position.Y;

            if (dx < 0.8f && MathF.Abs(dy) < 0.8f)
            {
                // Stomp condition: Player falling or flat onto monster top
                if (_player.Velocity.Y >= -3.8f && dy < 0.2f)
                {
                    _player.OnStompEnemy(e.Airborne);
                    _enemies.RemoveAt(i);
                }
                else
                {
                    _player.TakeDamage();
                }
            }
        }

        // Items update & Collection
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var item = _items[i];
            item.Update(deltaTime, _map);
            float dist = MathF.Sqrt(MathF.Pow(_player.Position.X - item.Position.X, 2) + MathF.Pow(_player.Position.Y - item.Position.Y, 2));
            if (dist < 1.0f)
            {
                _player.RegisterObjectUse();
                _player.Score += item.Value * _player.PaceMultiplier;
                _items.RemoveAt(i);
            }
        }

        // Camera follow
        _cameraX = MathF.Max(0, _player.Position.X - 10);

        // Fall into pit check
        if (_player.Position.Y >= Map.Rows - 0.35f || _player.Hp <= 0)
        {
            _status = GameStatus.GameOver;
        }
    }

    protected override void Render(Screen screen)
    {
        int camX = (int)_cameraX;

        // Render Map
        for (int r = 0; r < ViewHeight && r < Map.Rows; r++)
        {
            for (int c = 0; c < ViewWidth; c++)
            {
                int worldX = camX + c;
                Tile t = _map.GetTile(worldX, r);
                if (t.Solid || t.Symbol != ' ')
                {
                    screen.Draw(c, r, t.Symbol);
                }
            }
        }

        // Render Items
        foreach (var item in _items)
        {
            int screenX = (int)item.Position.X - camX;
            int screenY = (int)item.Position.Y;
            if (screenX >= 0 && screenX < ViewWidth) screen.Draw(screenX, screenY, item.Symbol);
        }

        // Render Enemies
        foreach (var e in _enemies)
        {
            int screenX = (int)e.Position.X - camX;
            int screenY = (int)e.Position.Y;
            if (screenX >= 0 && screenX < ViewWidth) screen.Draw(screenX, screenY, e.Symbol);
        }

        // Render Player
        int playerScreenX = (int)_player.Position.X - camX;
        int playerScreenY = (int)_player.Position.Y;
        if (playerScreenX >= 0 && playerScreenX < ViewWidth)
        {
            screen.Draw(playerScreenX, playerScreenY, _player.Symbol);
        }

        // HUD
        screen.DrawText(0, 0, $"HP:{_player.Hp} DIST:{(int)_player.Distance}m SCORE:{(int)_player.Score}");
        screen.DrawText(0, 1, $"PACE:{_player.PaceMultiplier:0.00}x CHAIN:{_player.ObjectChain}");

        if (_status == GameStatus.GameOver)
        {
            screen.DrawText(ViewWidth / 2 - 10, ViewHeight / 2, "=== GAME OVER ===");
            screen.DrawText(ViewWidth / 2 - 12, ViewHeight / 2 + 1, "Press 'R' to Restart");
        }
    }

    private class MoveCmd : ICommand
    {
        private readonly PlatformerGame _game;
        private readonly int _dir;
        public MoveCmd(PlatformerGame game, int dir) { _game = game; _dir = dir; }
        public void Execute() => _game.SetMove(_dir);
    }

    private class JumpCmd : ICommand
    {
        private readonly PlatformerGame _game;
        public JumpCmd(PlatformerGame game) { _game = game; }
        public void Execute() => _game.RequestJump();
    }
}