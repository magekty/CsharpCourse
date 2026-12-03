namespace ConsoleEngine;

/// <summary>충돌 상자. 그림과 같은 칸에서 시작한다 (위치를 내림). (v0.7.0)</summary>
public class BoxCollider : Component
{
    public BoxCollider(int width = 1, int height = 1)
    {
        Width = width;
        Height = height;
    }

    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>true면 벽: 겹친 오브젝트의 이동을 취소한다. 벽끼리는 서로 막지 않는다.</summary>
    public bool IsSolid { get; set; }

    public Box Bounds
    {
        get { return new Box(MathF.Floor(Owner.X), MathF.Floor(Owner.Y), Width, Height); }
    }
}/// <summary>충돌을 알고 싶은 컴포넌트가 구현한다. World가 겹친 프레임마다 부른다. (v0.7.0)</summary>
public interface ICollisionListener
{
    void OnCollision(GameObject other);
}