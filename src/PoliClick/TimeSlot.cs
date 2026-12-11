namespace PoliClick;

public sealed class TimeSlot
{
    private Appointment? reservation;

    public int Id { get; }
    public Doctor Doctor { get; }
    public string CabinetNumber { get; }
    public DateTime Start { get; }
    public DateTime End { get; }
    public bool IsFree => reservation is null;
    internal Appointment? Reservation => reservation;

    internal TimeSlot(int id, Doctor doctor, string cabinetNumber, DateTime start, DateTime end)
    {
        Id = id;
        Doctor = doctor;
        CabinetNumber = cabinetNumber;
        Start = start;
        End = end;
        DebugLog.Write(nameof(TimeSlot), $"Создан слот {Id} на {Start:HH:mm}.");
    }

    internal TimeSlot CloneForDate(int newId, DateOnly targetDate)
    {
        var days = targetDate.DayNumber - DateOnly.FromDateTime(Start).DayNumber;
        return new TimeSlot(newId, Doctor, CabinetNumber, Start.AddDays(days), End.AddDays(days));
    }

    // бронирование и освобождение вызываются Clinic внутри одной блокировки
    internal void Reserve(Appointment appointment)
    {
        if (!IsFree)
            throw new InvalidOperationException("Это время уже занято. Выберите другой слот.");

        reservation = appointment;
        DebugLog.Write(nameof(TimeSlot), $"Слот {Id} закреплен за записью {appointment.Number}.");
    }

    internal void Release(Appointment appointment)
    {
        if (!ReferenceEquals(reservation, appointment))
            throw new InvalidOperationException("Слот занят другой записью.");

        reservation = null;
        DebugLog.Write(nameof(TimeSlot), $"Слот {Id} освобожден.");
    }
}
