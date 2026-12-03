namespace ConsoleEngine;

public class PlayerController : Component
{
    public float MoveSpeed { get; set; } = 36f;
    public int MinX { get; set; }
    public int MaxX { get; set; }
    public int MinY { get; set; }
    public int MaxY { get; set; }
    public float FireCooldown { get; set; }
    public int WeaponLevel { get; set; } = 1;
    public int Hp { get; set; } = 100;
    public int MaxHp { get; set; } = 100;
    public float InvulnerableTimer { get; set; }

    public event Action<float, float, int>? OnFireRequested;

    public void UpdateInput(InputState keyboard, float deltaTime)
    {
        if (Owner == null) return;

        if (FireCooldown > 0f) FireCooldown = Math.Max(0f, FireCooldown - deltaTime);
        if (InvulnerableTimer > 0f) InvulnerableTimer = Math.Max(0f, InvulnerableTimer - deltaTime);

        float dx = 0f;
        float dy = 0f;

        bool left = keyboard.WasPressed(ConsoleKey.LeftArrow) || keyboard.WasPressed(ConsoleKey.A);
        bool right = keyboard.WasPressed(ConsoleKey.RightArrow) || keyboard.WasPressed(ConsoleKey.D);
        bool up = keyboard.WasPressed(ConsoleKey.UpArrow) || keyboard.WasPressed(ConsoleKey.W);
        bool down = keyboard.WasPressed(ConsoleKey.DownArrow) || keyboard.WasPressed(ConsoleKey.S);

        int leftCount = Math.Max(keyboard.CountPressed(ConsoleKey.LeftArrow), keyboard.CountPressed(ConsoleKey.A));
        int rightCount = Math.Max(keyboard.CountPressed(ConsoleKey.RightArrow), keyboard.CountPressed(ConsoleKey.D));
        int upCount = Math.Max(keyboard.CountPressed(ConsoleKey.UpArrow), keyboard.CountPressed(ConsoleKey.W));
        int downCount = Math.Max(keyboard.CountPressed(ConsoleKey.DownArrow), keyboard.CountPressed(ConsoleKey.S));

        if (left || leftCount > 0) dx -= Math.Max(1, leftCount);
        if (right || rightCount > 0) dx += Math.Max(1, rightCount);
        if (up || upCount > 0) dy -= Math.Max(1, upCount);
        if (down || downCount > 0) dy += Math.Max(1, downCount);

        float step = MoveSpeed * deltaTime;
        Owner.X = Math.Clamp(Owner.X + dx * step * 0.55f, MinX, MaxX);
        Owner.Y = Math.Clamp(Owner.Y + dy * step * 0.45f, MinY, MaxY);

        if ((keyboard.WasPressed(ConsoleKey.Spacebar) || keyboard.WasPressed(ConsoleKey.Z) || keyboard.WasPressed(ConsoleKey.J))
            && FireCooldown <= 0f)
        {
            var renderer = Owner.GetComponent<ShapeRenderer>();
            int shipW = renderer?.Shape.Width ?? 1;
            float noseX = Owner.X + shipW / 2f;
            float noseY = Owner.Y - 1f;
            OnFireRequested?.Invoke(noseX, noseY, WeaponLevel);
            FireCooldown = WeaponLevel >= 3 ? 0.12f : 0.18f;
        }
    }

    public void TakeDamage(int amount)
    {
        if (InvulnerableTimer > 0f || Owner == null || Owner.IsDestroyed) return;
        Hp = Math.Max(0, Hp - amount);
        InvulnerableTimer = 0.75f;

        var renderer = Owner.GetComponent<ShapeRenderer>();
        if (renderer != null) renderer.FlashTimer = 0.25f;
    }

    public void HealOrUpgrade()
    {
        Hp = Math.Min(MaxHp, Hp + 25);
        WeaponLevel = Math.Min(3, WeaponLevel + 1);
    }
}

public class Projectile : Component
{
    public Projectile(float vx, float vy, int damage, bool fromPlayer, char glyph = '|')
    {
        Vx = vx;
        Vy = vy;
        Damage = damage;
        FromPlayer = fromPlayer;
        Glyph = glyph;
    }

    public float Vx { get; }
    public float Vy { get; }
    public int Damage { get; }
    public bool FromPlayer { get; }
    public char Glyph { get; }

    public override void Update(float deltaTime)
    {
        if (Owner == null) return;
        Owner.X += Vx * deltaTime;
        Owner.Y += Vy * deltaTime;

        if (Owner.X < 0 || Owner.X >= GameConfig.Width || Owner.Y < 1 || Owner.Y >= GameConfig.Height - 2)
        {
            Owner.Destroy();
        }
    }

    public override void Render(Screen screen)
    {
        if (Owner == null) return;
        int x = (int)MathF.Floor(Owner.X);
        int y = (int)MathF.Floor(Owner.Y);
        screen.Draw(x, y, Glyph);
        if (FromPlayer)
        {
            screen.Draw(x, y + 1, '*');
        }
    }
}

public class EnemyShip : Component
{
    public EnemyShip(int hp, int scoreValue, float speedX, float descendSpeed, bool isBoss = false)
    {
        Hp = hp;
        MaxHp = hp;
        ScoreValue = scoreValue;
        SpeedX = speedX;
        DescendSpeed = descendSpeed;
        IsBoss = isBoss;
    }

    public int Hp { get; private set; }
    public int MaxHp { get; }
    public int ScoreValue { get; }
    public float SpeedX { get; set; }
    public float DescendSpeed { get; set; }
    public bool IsBoss { get; }
    public float ShootTimer { get; set; } = 1.4f;

    public event Action<float, float, bool>? OnEnemyShoot;

    public override void Update(float deltaTime)
    {
        if (Owner == null) return;

        var renderer = Owner.GetComponent<ShapeRenderer>();
        int w = renderer?.Shape.Width ?? 5;

        Owner.X += SpeedX * deltaTime;
        if (Owner.X <= 2f)
        {
            Owner.X = 2f;
            SpeedX = MathF.Abs(SpeedX);
            if (!IsBoss) Owner.Y += DescendSpeed;
        }
        else if (Owner.X + w >= GameConfig.Width - 2f)
        {
            Owner.X = GameConfig.Width - 2f - w;
            SpeedX = -MathF.Abs(SpeedX);
            if (!IsBoss) Owner.Y += DescendSpeed;
        }

        ShootTimer -= deltaTime;
        if (ShootTimer <= 0f)
        {
            float cx = Owner.X + w / 2f;
            float cy = Owner.Y + (renderer?.Shape.Height ?? 3);
            OnEnemyShoot?.Invoke(cx, cy, IsBoss);
            ShootTimer = IsBoss ? 0.95f : 2.1f;
        }
    }

    public bool TakeDamage(int amount)
    {
        Hp -= amount;
        var renderer = Owner?.GetComponent<ShapeRenderer>();
        if (renderer != null) renderer.FlashTimer = 0.12f;

        if (Hp <= 0)
        {
            Owner?.Destroy();
            return true;
        }
        return false;
    }
}

public class DriftingEntity : Component
{
    public DriftingEntity(float vx, float vy, int hp = 20, int scoreValue = 150, bool isPickup = false)
    {
        Vx = vx;
        Vy = vy;
        Hp = hp;
        ScoreValue = scoreValue;
        IsPickup = isPickup;
    }

    public float Vx { get; }
    public float Vy { get; }
    public int Hp { get; set; }
    public int ScoreValue { get; }
    public bool IsPickup { get; }

    public override void Update(float deltaTime)
    {
        if (Owner == null) return;
        Owner.X += Vx * deltaTime;
        Owner.Y += Vy * deltaTime;

        if (Owner.X < -25 || Owner.X > GameConfig.Width + 25 || Owner.Y > GameConfig.Height)
        {
            Owner.Destroy();
        }
    }
}

public class ExplosionEffect : Component
{
    private float _life;

    public ExplosionEffect(float duration = 0.45f)
    {
        _life = duration;
    }

    public override void Update(float deltaTime)
    {
        _life -= deltaTime;
        if (_life <= 0f)
        {
            Owner?.Destroy();
        }
    }
}
