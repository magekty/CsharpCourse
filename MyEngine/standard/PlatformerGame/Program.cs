using System;

namespace PlatformerGame;

class Program
{
    static void Main(string[] args)
    {
        Console.Title = "Console Platformer - StompChain Rush";
        var game = new PlatformerGame();
        game.Run();
    }
}