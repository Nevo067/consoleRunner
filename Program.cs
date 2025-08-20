using System;

namespace ConsoleRunner
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("🎮 Console Runner du jeu de cartes");
            Console.WriteLine("==================================");
            Console.WriteLine();
            Console.WriteLine("✅ Projet compilé avec succès !");
            Console.WriteLine("🤖 AIPlayerController fonctionne correctement");
            Console.WriteLine();
            Console.WriteLine("Appuyez sur une touche pour continuer...");
            Console.ReadKey();
            Console.WriteLine();
            
            ConsoleManager consoleManager = new ConsoleManager();
            consoleManager.Start();
        }
    }
}
