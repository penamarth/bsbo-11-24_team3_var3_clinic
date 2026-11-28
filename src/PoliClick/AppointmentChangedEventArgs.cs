namespace PoliClick;

public sealed class AppointmentChangedEventArgs : EventArgs
{
    public string AppointmentNumber { get; }
    public int PatientId { get; }
    public TimeSlot PreviousSlot { get; }
    public TimeSlot? NewSlot { get; }

    internal AppointmentChangedEventArgs(Appointment appointment, TimeSlot previousSlot, TimeSlot? newSlot)
    {
        AppointmentNumber = appointment.Number;
        PatientId = appointment.Patient.Id;
        PreviousSlot = previousSlot;
        NewSlot = newSlot;
        DebugLog.Write(nameof(AppointmentChangedEventArgs), $"Подготовлено событие для записи {AppointmentNumber}.");
    }
}
