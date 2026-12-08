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

        EnsureIntervalAvailable(doctor, cabinetNumber, start, end);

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

    internal IReadOnlyList<TimeSlot> CopySlots(Doctor doctor, DateOnly sourceDate, DateOnly targetDate,
        DateTime currentTime)
    {
        if (sourceDate == targetDate)
            throw new ArgumentException("Выберите другую дату для копии расписания.", nameof(targetDate));

        var source = slots.Where(slot => slot.Doctor.Id == doctor.Id &&
                DateOnly.FromDateTime(slot.Start) == sourceDate)
            .OrderBy(slot => slot.Start).ToList();
        if (source.Count == 0)
            throw new InvalidOperationException("На исходную дату у врача нет слотов для копирования.");

        var copies = source.Select((slot, index) => slot.CloneForDate(lastSlotId + index + 1, targetDate)).ToList();
        foreach (var slot in copies)
        {
            if (slot.Start <= currentTime)
                throw new InvalidOperationException("Копии слотов должны начинаться в будущем.");

            EnsureIntervalAvailable(slot.Doctor, slot.CabinetNumber, slot.Start, slot.End);
        }

        slots.AddRange(copies);
        lastSlotId += copies.Count;
        DebugLog.Write(nameof(SlotStorage), $"Для врача {doctor.Id} скопировано слотов: {copies.Count}.");
        return copies.AsReadOnly();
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

    private void EnsureIntervalAvailable(Doctor doctor, string cabinetNumber, DateTime start, DateTime end)
    {
        if (slots.Any(slot => start < slot.End && end > slot.Start &&
            (slot.Doctor.Id == doctor.Id || slot.CabinetNumber == cabinetNumber)))
        {
            throw new InvalidOperationException("Врач или кабинет уже занят в этом интервале.");
        }
    }
}
