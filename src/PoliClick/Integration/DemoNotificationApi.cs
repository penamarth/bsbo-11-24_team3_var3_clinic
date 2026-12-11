namespace PoliClick.Integration;

internal sealed class DemoNotificationApi
{
    private readonly List<(string RecipientKey, string Body)> delivered = [];
    private readonly object deliveryLock = new();
    private volatile bool isAvailable = true;

    public bool IsAvailable
    {
        get => isAvailable;
        set => isAvailable = value;
    }

    public int Submit(string recipientKey, string body)
    {
        if (!IsAvailable)
            return 503;
        if (string.IsNullOrWhiteSpace(recipientKey) || string.IsNullOrWhiteSpace(body))
            return 400;

        lock (deliveryLock)
            delivered.Add((recipientKey, body));

        DebugLog.Write(nameof(DemoNotificationApi), $"Принято уведомление для {recipientKey}.");
        return 202;
    }

    public IReadOnlyList<(string RecipientKey, string Body)> GetDeliveredMessages()
    {
        lock (deliveryLock)
            return delivered.ToList().AsReadOnly();
    }
}
