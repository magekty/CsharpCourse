using System.Collections;

namespace ConsoleEngine;

/// <summary>한 장면의 오브젝트 목록. 추가는 다음 Update 처음에, 삭제는 Update 끝에 한다. (v0.6.0)</summary>
public class World : IEnumerable<GameObject>
{
    private readonly List<GameObject> _objects = new List<GameObject>();
    private readonly List<GameObject> _added = new List<GameObject>();

    /// <summary>지금 들어 있는 수. Add한 것은 다음 Update부터 센다.</summary>
    public int Count
    {
        get { return _objects.Count; }
    }

    public GameObject Add(GameObject obj)
    {
        _added.Add(obj);                     // 도는 중에 목록을 바꾸지 않으려고 미뤄 둔다
        return obj;
    }

    public GameObject? Find(string name)
    {
        foreach (GameObject obj in _objects)
            if (obj.Name == name && !obj.IsDestroyed) return obj;
        return null;
    }
    public void Update(float deltaTime)
    {
        _objects.AddRange(_added);                     // ① 새 오브젝트 합류
        _added.Clear();
        foreach (GameObject obj in _objects)           // ② 갱신
            if (!obj.IsDestroyed) obj.Update(deltaTime);
        for (int i = _objects.Count - 1; i >= 0; i--)  // ③ 지운 것 빼기 (뒤에서부터)
            if (_objects[i].IsDestroyed) _objects.RemoveAt(i);
    }

    public void Render(Screen screen)
    {
        foreach (GameObject obj in _objects)
            if (!obj.IsDestroyed) obj.Render(screen);
    }

    public void Clear()
    {
        _objects.Clear();
        _added.Clear();
    }
    public IEnumerator<GameObject> GetEnumerator()
    {
        foreach (GameObject obj in _objects) yield return obj;
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}