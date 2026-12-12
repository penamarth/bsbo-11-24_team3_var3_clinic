namespace PoliClick;

internal static class DebugLog
{
#if DEBUG
    private static bool enabled = true;
#else
    private static bool enabled;
#endif

    public static void Enable() => enabled = true;

    public static void Write(string source, string message)
    {
        if (!enabled)
            return;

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
