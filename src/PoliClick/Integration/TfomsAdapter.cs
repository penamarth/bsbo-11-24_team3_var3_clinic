namespace PoliClick.Integration;

internal sealed class TfomsAdapter : IPolicyChecker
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
}
