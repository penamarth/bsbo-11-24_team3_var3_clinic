namespace PoliClick;

public sealed class Patient
{
    private readonly List<Appointment> appointments = [];

    public int Id { get; }
    public string FullName { get; }
    public DateOnly BirthDate { get; }
    public string PolicyNumber { get; }
    public bool IsAttached { get; private set; }
    public IReadOnlyList<Appointment> Appointments => appointments.AsReadOnly();

    internal Patient(int id, string fullName, DateOnly birthDate,
        string policyNumber, bool isAttached)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ValidatePolicyNumber(policyNumber);

        Id = id;
        FullName = fullName.Trim();
        BirthDate = birthDate;
        PolicyNumber = policyNumber;
        IsAttached = isAttached;
        DebugLog.Write(nameof(Patient), $"Создан пациент {Id}.");
    }

    internal static void ValidatePolicyNumber(string policyNumber)
    {
        if (policyNumber is null || policyNumber.Length != 16 ||
            policyNumber.Any(c => c is < '0' or > '9'))
        {
            throw new ArgumentException("Номер полиса должен содержать 16 цифр.", nameof(policyNumber));
        }
    }

    public bool HasActiveAppointment(string specialty) => appointments.Any(a =>
        a.IsActive && string.Equals(a.Doctor.Specialty, specialty, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<Appointment> GetMedicalHistory() => appointments
        .Where(a => a.Status == AppointmentStatus.COMPLETED)
        .OrderBy(a => a.StartedAt)
        .ToList().AsReadOnly();

    internal void SetAttached(bool attached)
    {
        IsAttached = attached;
        DebugLog.Write(nameof(Patient), $"Прикрепление пациента {Id}: {attached}.");
    }

    internal void AddAppointment(Appointment appointment)
    {
        appointments.Add(appointment);
        DebugLog.Write(nameof(Patient), $"Запись {appointment.Number} добавлена пациенту {Id}.");
    }
}
