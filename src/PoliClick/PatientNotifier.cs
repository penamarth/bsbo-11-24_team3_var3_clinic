using PoliClick.Integration;

namespace PoliClick;

internal sealed class PatientNotifier(NotificationAdapter adapter)
{
    private readonly Queue<(int PatientId, string Body)> pending = new();
    private readonly object notificationLock = new();

    public int PendingCount
    {
        get
        {
            lock (notificationLock)
                return pending.Count;
        }
    }

    public void OnAppointmentChanged(object? sender, AppointmentChangedEventArgs change)
    {
        var prefix = $"Запись {change.AppointmentNumber} на {change.PreviousSlot.Start:dd.MM.yyyy HH:mm}";
        var message = change.NewSlot is { } newSlot
            ? $"{prefix} перенесена на {newSlot.Start:dd.MM.yyyy HH:mm}. Врач {newSlot.Doctor.FullName}, кабинет {newSlot.CabinetNumber}."
            : $"{prefix} отменена.";

        Enqueue(change.PatientId, message);
    }

    public void OnPatientDetached(object? sender, PatientDetachedEventArgs change)
    {
        var message = "Вы откреплены от поликлиники.";
        if (change.CancelledAppointmentNumbers.Count > 0)
            message += $" Отменены записи {string.Join(", ", change.CancelledAppointmentNumbers)}.";

        Enqueue(change.PatientId, message);
    }

    public void RetryPending()
    {
        lock (notificationLock)
            SendPending();
    }

    private void Enqueue(int patientId, string message)
    {
        lock (notificationLock)
        {
            pending.Enqueue((patientId, message));
            SendPending();
        }
    }

    private void SendPending()
    {
        while (pending.TryPeek(out var message))
        {
            try
            {
                adapter.Send(message.PatientId, message.Body);
            }
            catch (TimeoutException)
            {
                DebugLog.Write(nameof(PatientNotifier), $"Уведомление пациента {message.PatientId} ждет повторной отправки.");
                return;
            }

            pending.Dequeue();
            DebugLog.Write(nameof(PatientNotifier), $"Уведомление пациента {message.PatientId} отправлено.");
        }
    }
}
