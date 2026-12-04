using System.Text;
using ConsoleEngine;

// 픽셀 아트 뷰어: 엔진 v0.9.0을 고치지 않고 게임 쪽 클래스만 더한다 (.NET 9)
Console.OutputEncoding = Encoding.UTF8;      // 기본(949)이면 블록 글자가 ?로 나온다
string folder = Path.Combine(AppContext.BaseDirectory, "Images");
var game = new SceneGame(ViewerScene.Width, ViewerScene.Height, new ViewerScene(folder));
game.Run();