namespace PoliClick.Integration;

internal sealed class DemoTfomsApi
{
    private readonly HashSet<string> activePolicies;
    private readonly bool isAvailable;
    private readonly Dictionary<string, AttachmentEntry> attachments = new(StringComparer.Ordinal);
    private readonly object registryLock = new();

    public event Action<string>? AttachmentRegisteredExternally;

    private readonly record struct AttachmentEntry(
        string? CurrentClinicCode, string LastClinicCode, DateOnly? LastTransferDate);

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

    public (bool Available, string? ClinicCode) ReadClinic(string enp)
    {
        lock (registryLock)
            return (isAvailable, attachments.GetValueOrDefault(enp).CurrentClinicCode);
    }

    public string AssignClinic(string enp, string clinicCode, DateOnly date, bool residenceChanged)
    {
        if (!isAvailable)
            return "UNAVAILABLE";
        if (!activePolicies.Contains(enp))
            return "INACTIVE";

        lock (registryLock)
        {
            DateOnly? lastTransferDate = null;
            if (attachments.TryGetValue(enp, out var entry))
            {
                lastTransferDate = entry.LastTransferDate;
                if (entry.LastClinicCode != clinicCode)
                {
                    if (!residenceChanged && lastTransferDate is DateOnly lastTransfer && date < lastTransfer.AddYears(1))
                        return "TRANSFER_LIMIT";

                    lastTransferDate = date;
                }
            }

            attachments[enp] = new AttachmentEntry(clinicCode, clinicCode, lastTransferDate);
            DebugLog.Write(nameof(DemoTfomsApi), $"В реестре сохранено прикрепление к {clinicCode}.");
            return "OK";
        }
    }

    public bool ClearClinic(string enp, string clinicCode)
    {
        if (!isAvailable)
            return false;

        lock (registryLock)
        {
            if (attachments.TryGetValue(enp, out var entry) && entry.CurrentClinicCode == clinicCode)
            {
                attachments[enp] = entry with { CurrentClinicCode = null };
                DebugLog.Write(nameof(DemoTfomsApi), $"В реестре сохранено открепление от {clinicCode}.");
            }

            return true;
        }
    }

    public string SimulateExternalAttachment(string enp, string clinicCode, DateOnly date, bool residenceChanged = false)
    {
        var status = AssignClinic(enp, clinicCode, date, residenceChanged);
        if (status == "OK")
            AttachmentRegisteredExternally?.Invoke(enp);

        return status;
    }
}
