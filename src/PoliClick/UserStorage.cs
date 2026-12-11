namespace PoliClick;

public sealed class UserStorage
{
    private readonly List<User> users = [];

    internal IReadOnlyList<Patient> Patients => users.OfType<Patient>().ToList().AsReadOnly();
    internal IReadOnlyList<Doctor> Doctors => users.OfType<Doctor>().ToList().AsReadOnly();

    internal Patient AddPatient(string fullName, DateOnly birthDate, string policyNumber, bool isAttached)
    {
        if (FindPatientByPolicy(policyNumber) is not null)
            throw new InvalidOperationException("Пациент с таким полисом уже есть.");

        var patient = new Patient(users.Count + 1, fullName, birthDate, policyNumber, isAttached);
        users.Add(patient);
        DebugLog.Write(nameof(UserStorage), $"Сохранен пациент {patient.Id}.");
        return patient;
    }

    public Patient GetPatient(int patientId)
    {
        DebugLog.Write(nameof(UserStorage), $"Поиск пациента {patientId}.");
        return users.OfType<Patient>().FirstOrDefault(patient => patient.Id == patientId)
            ?? throw new KeyNotFoundException("Пациент не найден.");
    }

    internal Patient? FindPatientByPolicy(string policyNumber) =>
        users.OfType<Patient>().FirstOrDefault(patient => patient.PolicyNumber == policyNumber);

    internal Doctor AddDoctor(string fullName, string specialty, int slotMinutes)
    {
        var doctor = new Doctor(users.Count + 1, fullName, specialty, slotMinutes);
        if (users.OfType<Doctor>().Any(existing =>
            string.Equals(existing.Specialty, doctor.Specialty, StringComparison.OrdinalIgnoreCase) &&
            existing.SlotMinutes != doctor.SlotMinutes))
        {
            throw new InvalidOperationException("Длительность слота должна быть одинаковой для врачей одной специальности.");
        }

        users.Add(doctor);
        DebugLog.Write(nameof(UserStorage), $"Сохранен врач {doctor.Id}.");
        return doctor;
    }

    public Doctor GetDoctor(int doctorId)
    {
        DebugLog.Write(nameof(UserStorage), $"Поиск врача {doctorId}.");
        return users.OfType<Doctor>().FirstOrDefault(doctor => doctor.Id == doctorId)
            ?? throw new KeyNotFoundException("Врач не найден.");
    }

    public IReadOnlyList<string> GetSpecialties() => users.OfType<Doctor>()
        .Select(doctor => doctor.Specialty)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(specialty => specialty, StringComparer.OrdinalIgnoreCase)
        .ToList().AsReadOnly();

    public IReadOnlyList<Doctor> GetDoctors(string specialty)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specialty);
        specialty = specialty.Trim();
        return users.OfType<Doctor>()
            .Where(doctor => string.Equals(doctor.Specialty, specialty, StringComparison.OrdinalIgnoreCase))
            .OrderBy(doctor => doctor.FullName).ThenBy(doctor => doctor.Id)
            .ToList().AsReadOnly();
    }
}
