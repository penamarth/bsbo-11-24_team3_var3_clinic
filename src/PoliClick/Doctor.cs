namespace PoliClick;

public sealed class Doctor : User
{
    public string Specialty { get; }
    public int SlotMinutes { get; }

    internal Doctor(int id, string fullName, string specialty, int slotMinutes)
        : base(id, fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specialty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(slotMinutes);

        Specialty = specialty.Trim();
        SlotMinutes = slotMinutes;
        DebugLog.Write(nameof(Doctor), $"Создан врач {Id} с длительностью слота {SlotMinutes} мин.");
    }
}
