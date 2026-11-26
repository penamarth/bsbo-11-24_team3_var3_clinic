using System.Diagnostics;

namespace PoliClick;

internal static class DebugLog
{
    [Conditional("DEBUG")]
    public static void Write(string source, string message)
    {
        try
        {
            Console.Error.WriteLine($"[DEBUG] [{source}] {message}");
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException)
        {
            // Продолжаем основную операцию при сбое вывода диагностики.
        }
    }
}
