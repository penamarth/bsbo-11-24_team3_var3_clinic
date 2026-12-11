using System.Globalization;

namespace PoliClick.Integration;

internal sealed class NotificationAdapter(DemoNotificationApi api)
{
    public void Send(int patientId, string message)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(patientId);
        var recipient = "patient:" + patientId.ToString(CultureInfo.InvariantCulture);
        var status = api.Submit(recipient, message);
        DebugLog.Write(nameof(NotificationAdapter), $"Шлюз вернул код {status}.");

        switch (status)
        {
            case 202:
                return;
            case 503:
                throw new TimeoutException("Сервис уведомлений недоступен.");
            default:
                throw new InvalidDataException($"Сервис отклонил уведомление с кодом {status}.");
        }
    }
}
