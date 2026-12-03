namespace ConsoleEngine;

/// <summary>키 -> 액션 핸들러 매핑 헬퍼.</summary>
public class KeyMap
{
    private readonly Dictionary<ConsoleKey, Action> _bindings = new Dictionary<ConsoleKey, Action>();

    public void Bind(ConsoleKey key, Action action)
    {
        _bindings[key] = action;
    }

    public bool Handle(ConsoleKey key)
    {
        if (_bindings.TryGetValue(key, out Action? action))
        {
            action();
            return true;
        }
        return false;
    }
}
