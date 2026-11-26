namespace PoliClick.Integration;

internal sealed class DemoTfomsApi
{
    private readonly HashSet<string> activePolicies;
    private readonly bool isAvailable;

    public DemoTfomsApi(IEnumerable<string> activePolicies, bool isAvailable = true)
    {
        this.activePolicies = activePolicies.ToHashSet(StringComparer.Ordinal);
        this.isAvailable = isAvailable;
    }

    // Учебная версия 1 возвращает числовой код.
    public int FindPolicy(string enp)
    {
        var code = -1;
        if (isAvailable)
            code = activePolicies.Contains(enp) ? 1 : 0;

        DebugLog.Write(nameof(DemoTfomsApi), $"FindPolicy вернул код {code}.");
        return code;
    }

    // Учебная версия 2 сменила имя метода и формат ответа.
    public string GetPolicyStatus(string enp)
    {
        var status = "UNAVAILABLE";
        if (isAvailable)
            status = activePolicies.Contains(enp) ? "ACTIVE" : "INACTIVE";

        DebugLog.Write(nameof(DemoTfomsApi), $"GetPolicyStatus вернул {status}.");
        return status;
    }
}
