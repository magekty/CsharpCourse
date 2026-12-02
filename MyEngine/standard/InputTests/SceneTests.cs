using ConsoleEngine;

namespace EngineTests;

/// <summary>불린 메서드를 log에 적는 장면. 순서를 확인하는 데 쓴다.</summary>
class LogScene : Scene
{
    private readonly string _name;
    private readonly List<string> _log;

    public Scene? ChangeOnUpdate;      // 다음 Update에서 이 장면으로 바꾸기
    public bool QuitOnUpdate;

    public LogScene(string name, List<string> log)
    {
        _name = name;
        _log = log;
    }
    public override void Enter() { _log.Add(_name + ".Enter"); }
    public override void Exit() { _log.Add(_name + ".Exit"); }

    public override void Update(float deltaTime)
    {
        _log.Add(_name + ".Update");
        if (ChangeOnUpdate != null) ChangeTo(ChangeOnUpdate);
        if (QuitOnUpdate) QuitGame();
    }

    public override void Render(Screen screen) { _log.Add(_name + ".Render"); }
}

public class SceneManagerTests
{
    private readonly List<string> _log = new List<string>();
    private readonly SceneManager _scenes = new SceneManager(); [Fact]
    public void Change_ExitsOldThenEntersNew()
    {
        var title = new LogScene("Title", _log);
        var play = new LogScene("Play", _log);
        _scenes.Push(title);
        _log.Clear();

        _scenes.Change(play);

        Assert.Equal(new[] { "Title.Exit", "Play.Enter" }, _log);
        Assert.Same(play, _scenes.Current);
    }

    [Fact]
    public void Push_OnlyTopSceneUpdates()
    {
        _scenes.Push(new LogScene("Play", _log));
        _scenes.Push(new LogScene("Pause", _log));
        _log.Clear();

        _scenes.Update(0.05f);

        Assert.Equal(new[] { "Pause.Update" }, _log);
        Assert.Equal(2, _scenes.Count);
    }
    [Fact]
    public void Render_DrawsFromBottomToTop()
    {
        _scenes.Push(new LogScene("Play", _log));
        _scenes.Push(new LogScene("Pause", _log));
        _log.Clear();

        _scenes.Render(new Screen(10, 5));

        Assert.Equal(new[] { "Play.Render", "Pause.Render" }, _log);
    }

    [Fact]
    public void ChangeRequestedInUpdate_HappensAfterUpdate()
    {
        var title = new LogScene("Title", _log);
        title.ChangeOnUpdate = new LogScene("Play", _log);
        _scenes.Push(title);
        _log.Clear();

        _scenes.Update(0.05f);

        Assert.Equal(new[] { "Title.Update", "Title.Exit", "Play.Enter" }, _log);
    }
    [Fact]
    public void QuitGame_SetsQuitRequested()
    {
        var title = new LogScene("Title", _log);
        title.QuitOnUpdate = true;
        _scenes.Push(title);

        _scenes.Update(0.05f);

        Assert.True(_scenes.QuitRequested);
    }

    [Fact]
    public void PopLastScene_LeavesNoCurrent()
    {
        _scenes.Push(new LogScene("Title", _log));

        _scenes.Pop();

        Assert.Equal(0, _scenes.Count);
        Assert.Null(_scenes.Current);
    }
}