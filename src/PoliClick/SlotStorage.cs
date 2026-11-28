namespace PoliClick;

public sealed class SlotStorage
{
    private readonly List<TimeSlot> slots = [];
    private int lastSlotId;

    public IReadOnlyList<TimeSlot> Slots => slots.AsReadOnly();

    internal IReadOnlyList<TimeSlot> CreateSlots(Doctor doctor, string cabinetNumber,
        DateTime start, DateTime end)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cabinetNumber);
        cabinetNumber = cabinetNumber.Trim();
        if (start.Date != end.Date || start >= end)
            throw new ArgumentException("Интервал работы должен начинаться и заканчиваться в один день.");

        var duration = TimeSpan.FromMinutes(doctor.SlotMinutes);
        if ((end - start).Ticks % duration.Ticks != 0)
            throw new ArgumentException("Интервал работы должен делиться на длительность слота без остатка.");

        // проверяем весь интервал до добавления, при ошибке расписание не меняется
        if (slots.Any(s => start < s.End && end > s.Start &&
            (s.Doctor.Id == doctor.Id || s.CabinetNumber == cabinetNumber)))
        {
            throw new InvalidOperationException("Врач или кабинет уже занят в этом интервале.");
        }

        var created = new List<TimeSlot>();
        for (var time = start; time < end; time += duration)
        {
            var slot = new TimeSlot(++lastSlotId, doctor, cabinetNumber, time, time + duration);
            slots.Add(slot);
            created.Add(slot);
        }

        DebugLog.Write(nameof(SlotStorage), $"Для врача {doctor.Id} создано слотов: {created.Count}.");
        return created.AsReadOnly();
    }

    internal TimeSlot GetSlot(int slotId) => slots.FirstOrDefault(s => s.Id == slotId)
        ?? throw new KeyNotFoundException("Слот не найден.");

    internal void RemoveSlot(TimeSlot slot)
    {
        if (!slot.IsFree)
            throw new InvalidOperationException("Перед удалением слота нужно перенести или отменить запись.");
        if (!slots.Remove(slot))
            throw new KeyNotFoundException("Слот не найден.");

        DebugLog.Write(nameof(SlotStorage), $"Слот {slot.Id} удален из расписания.");
    }

    public IReadOnlyList<DateOnly> GetFreeDates(string specialty, DateTime after, DateOnly dateTo,
        int? doctorId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specialty);
        return slots.Where(s => s.IsFree && s.Start > after && DateOnly.FromDateTime(s.Start) <= dateTo &&
                string.Equals(s.Doctor.Specialty, specialty.Trim(), StringComparison.OrdinalIgnoreCase) &&
                (doctorId is null || s.Doctor.Id == doctorId))
            .Select(s => DateOnly.FromDateTime(s.Start))
            .Distinct().OrderBy(date => date)
            .ToList().AsReadOnly();
    }

    public IReadOnlyList<TimeSlot> FindFreeSlots(string specialty, DateOnly date, int? doctorId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specialty);
        return slots.Where(s => s.IsFree && DateOnly.FromDateTime(s.Start) == date &&
                string.Equals(s.Doctor.Specialty, specialty.Trim(), StringComparison.OrdinalIgnoreCase) &&
                (doctorId is null || s.Doctor.Id == doctorId))
            .OrderBy(s => s.Start).ThenBy(s => s.Doctor.FullName)
            .ToList().AsReadOnly();
    }
}
