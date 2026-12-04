using System.Text;
using ConsoleEngine;

// 픽셀 아트 뷰어 & 애니메이션 연출 (.NET 9)
Console.OutputEncoding = Encoding.UTF8;
string folder = Path.Combine(AppContext.BaseDirectory, "Images");
var game = new SceneGame(ViewerScene.Width, ViewerScene.Height, new ViewerScene(folder));
game.Run();