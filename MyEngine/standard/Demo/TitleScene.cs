using ConsoleEngine;

// 타이틀: Enter로 시작, Esc로 종료
class TitleScene : Scene
{
    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.Enter) ChangeTo(new PlayScene());
        if (key == ConsoleKey.Escape) QuitGame();
    }

    public override void Update(float deltaTime) { }

    public override void Render(Screen screen)
    {
        screen.DrawText(10, 6, "D O D G E", ConsoleColor.Yellow);
        screen.DrawText(6, 10, "ENTER: start");
        screen.DrawText(6, 11, "ESC  : quit");
        screen.DrawText(0, Arena.Height - 1, "engine v" + EngineInfo.Version, ConsoleColor.DarkGray);
    }
}