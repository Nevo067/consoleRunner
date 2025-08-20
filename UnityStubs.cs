using System;

/// <summary>
/// Stubs pour les fonctionnalités Unity dans le projet console
/// </summary>
namespace UnityEngine
{
    /// <summary>
    /// Stub pour UnityEngine.Debug
    /// </summary>
    public static class Debug
    {
        public static void Log(object message)
        {
            Console.WriteLine($"[LOG] {message}");
        }

        public static void LogError(object message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERROR] {message}");
            Console.ResetColor();
        }

        public static void LogWarning(object message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"[WARNING] {message}");
            Console.ResetColor();
        }
    }

    /// <summary>
    /// Stub pour UnityEngine.JsonUtility
    /// </summary>
    public static class JsonUtility
    {
        public static T FromJson<T>(string json)
        {
            // Utiliser System.Text.Json ou Newtonsoft.Json
            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Erreur de désérialisation JSON: {ex.Message}");
                return default(T);
            }
        }

        public static string ToJson(object obj, bool prettyPrint = false)
        {
            try
            {
                var options = new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = prettyPrint
                };
                return System.Text.Json.JsonSerializer.Serialize(obj, options);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Erreur de sérialisation JSON: {ex.Message}");
                return string.Empty;
            }
        }
    }
}


