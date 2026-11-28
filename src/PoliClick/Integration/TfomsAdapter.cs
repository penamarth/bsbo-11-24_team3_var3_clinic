namespace PoliClick.Integration;

internal sealed class TfomsAdapter : IAttachmentRegistry
{
    private const string UnavailableMessage = "ТФОМС недоступен. Повторите проверку полиса позже.";
    private const string UnknownResponseMessage = "ТФОМС вернул неизвестный ответ.";
    private readonly DemoTfomsApi api;
    private readonly bool useNewApi;

    public TfomsAdapter(DemoTfomsApi api, bool useNewApi)
    {
        this.api = api;
        this.useNewApi = useNewApi;
    }

    public event Action<string>? ExternalAttachmentRegistered
    {
        add => api.AttachmentRegisteredExternally += value;
        remove => api.AttachmentRegisteredExternally -= value;
    }

    public bool IsPolicyValid(string policyNumber)
    {
        if (useNewApi)
        {
            DebugLog.Write(nameof(TfomsAdapter), "Преобразование текстового статуса ТФОМС.");
            return api.GetPolicyStatus(policyNumber) switch
            {
                "ACTIVE" => true,
                "INACTIVE" => false,
                "UNAVAILABLE" => throw new TimeoutException(UnavailableMessage),
                _ => throw new InvalidDataException(UnknownResponseMessage)
            };
        }

        DebugLog.Write(nameof(TfomsAdapter), "Преобразование числового кода ТФОМС.");
        return api.FindPolicy(policyNumber) switch
        {
            1 => true,
            0 => false,
            -1 => throw new TimeoutException(UnavailableMessage),
            _ => throw new InvalidDataException(UnknownResponseMessage)
        };
    }

    public string? GetAttachedClinic(string policyNumber)
    {
        var result = api.ReadClinic(policyNumber);
        if (!result.Available)
            throw new TimeoutException("ТФОМС недоступен. Повторите запрос о прикреплении позже.");

        return result.ClinicCode;
    }

    public void RegisterAttachment(string policyNumber, string clinicCode, DateOnly date, bool residenceChanged)
    {
        DebugLog.Write(nameof(TfomsAdapter), "Передача сведений о прикреплении в ТФОМС.");
        switch (api.AssignClinic(policyNumber, clinicCode, date, residenceChanged))
        {
            case "OK":
                return;
            case "INACTIVE":
                throw new InvalidOperationException("Для прикрепления нужен действующий полис ОМС.");
            case "TRANSFER_LIMIT":
                throw new InvalidOperationException("С предыдущей смены поликлиники еще не прошел год.");
            case "UNAVAILABLE":
                throw new TimeoutException("ТФОМС недоступен. Повторите прикрепление позже.");
            default:
                throw new InvalidDataException(UnknownResponseMessage);
        }
    }

    public void RegisterDetachment(string policyNumber, string clinicCode)
    {
        DebugLog.Write(nameof(TfomsAdapter), "Передача сведений об откреплении в ТФОМС.");
        if (!api.ClearClinic(policyNumber, clinicCode))
            throw new TimeoutException("ТФОМС недоступен. Повторите открепление позже.");
    }
}
