namespace ConsoleEngine;

/// <summary>
/// GameObject에 Shape를 부착해 화면에 그리고,
/// Shape 크기에 맞춰 BoxCollider를 동기화하는 컴포넌트.
/// </summary>
public class ShapeRenderer : Component
{
    public ShapeRenderer(Shape shape, bool syncCollider = true, bool isSolid = false)
    {
        Shape = shape;
        SyncCollider = syncCollider;
        IsSolid = isSolid;
    }

    public Shape Shape { get; private set; }
    public bool SyncCollider { get; set; }
    public bool IsSolid { get; set; }
    public float FlashTimer { get; set; }
    public Func<char, int, int, char>? GlyphTransform { get; set; }

    public void SetShape(Shape newShape)
    {
        Shape = newShape;
        if (SyncCollider && Owner != null)
        {
            var collider = Owner.GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.Width = Math.Max(1, newShape.Width);
                collider.Height = Math.Max(1, newShape.Height);
                collider.IsSolid = IsSolid;
            }
        }
    }

    public override void Update(float deltaTime)
    {
        if (FlashTimer > 0f)
        {
            FlashTimer = Math.Max(0f, FlashTimer - deltaTime);
        }
    }

    public override void Render(Screen screen)
    {
        if (Owner == null) return;
        int x = (int)MathF.Floor(Owner.X);
        int y = (int)MathF.Floor(Owner.Y);

        if (FlashTimer > 0f)
        {
            Shape.Draw(screen, x, y, (ch, _, _) => ch == ' ' ? ' ' : '#');
        }
        else
        {
            Shape.Draw(screen, x, y, GlyphTransform);
        }
    }
}
