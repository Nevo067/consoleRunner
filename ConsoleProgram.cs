using System;

public class ConsoleProgram
{
    public static void Main(string[] args)
    {
        // Créer une nouvelle classe pour remplacer les Debug.Log de Unity
        // et la passer en paramètre aux classes qui en ont besoin
        // (à faire dans une étape ultérieure si nécessaire)

        ConsoleManager consoleManager = new ConsoleManager();
        consoleManager.Start();
    }
}
