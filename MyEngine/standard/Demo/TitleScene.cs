using ConsoleEngine;

// 타이틀: 1 피하기, 2 탐험 (v0.11.0), Esc로 종료
class TitleScene : Scene
{
    public override void Input(ConsoleKey key)
    {
        if (key == ConsoleKey.D1 || key == ConsoleKey.Enter) ChangeTo(new PlayScene());
        if (key == ConsoleKey.D2) ChangeTo(new ExploreScene());
        if (key == ConsoleKey.Escape) QuitGame();
    }

    public override void Update(float deltaTime) { }

    public override void Render(Screen screen)
    {
        screen.DrawText(10, 6, "D O D G E", ConsoleColor.Yellow);
        screen.DrawText(6, 10, "1: dodge");
        screen.DrawText(6, 11, "2: explore");
        screen.DrawText(6, 12, "ESC: quit");
        screen.DrawText(0, Arena.Height - 1, "engine v" + EngineInfo.Version, ConsoleColor.DarkGray);
    }
}