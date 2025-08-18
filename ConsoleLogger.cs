#if !UNITY_EDITOR
using System;

public static class ConsoleLogger
{
    public static void Log(object message)
    {
        Console.WriteLine(message);
    }

    public static void LogWarning(object message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Warning: " + message);
        Console.ResetColor();
    }

    public static void LogError(object message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: " + message);
        Console.ResetColor();
    }
}
#endif
