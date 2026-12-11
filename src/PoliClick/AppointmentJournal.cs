namespace PoliClick;

internal sealed class AppointmentJournal
{
    private readonly List<AppointmentChangedEventArgs> changes = [];
    private readonly object journalLock = new();

    public void OnAppointmentChanged(object? sender, AppointmentChangedEventArgs change)
    {
        lock (journalLock)
            changes.Add(change);

        DebugLog.Write(nameof(AppointmentJournal), $"Сохранено изменение записи {change.AppointmentNumber}.");
    }

    public IReadOnlyList<AppointmentChangedEventArgs> GetChanges()
    {
        lock (journalLock)
            return changes.ToList().AsReadOnly();
    }
}
