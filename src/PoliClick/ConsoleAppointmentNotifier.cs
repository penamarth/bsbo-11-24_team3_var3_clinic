namespace PoliClick;

internal sealed class ConsoleAppointmentNotifier
{
    public void OnAppointmentChanged(object? sender, AppointmentChangedEventArgs change)
    {
        DebugLog.Write(nameof(ConsoleAppointmentNotifier), $"Получено событие для записи {change.AppointmentNumber}.");
        var prefix = $"[Уведомление] Пациент {change.PatientId}, запись {change.AppointmentNumber}";

        if (change.NewSlot is { } newSlot)
        {
            Console.WriteLine($"{prefix} перенесена с {change.PreviousSlot.Start:dd.MM.yyyy HH:mm} " +
                $"на {newSlot.Start:dd.MM.yyyy HH:mm}. Врач {newSlot.Doctor.FullName}, кабинет {newSlot.CabinetNumber}.");
            return;
        }

        Console.WriteLine($"{prefix} на {change.PreviousSlot.Start:dd.MM.yyyy HH:mm} отменена.");
    }
}
