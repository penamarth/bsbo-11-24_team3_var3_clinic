namespace PoliClick;

public sealed class PatientStorage
{
    private readonly List<Patient> patients = [];

    public IReadOnlyList<Patient> Patients => patients.AsReadOnly();

    internal Patient AddPatient(string fullName, DateOnly birthDate, string policyNumber, bool isAttached)
    {
        if (FindPatientByPolicy(policyNumber) is not null)
            throw new InvalidOperationException("Пациент с таким полисом уже есть.");

        var patient = new Patient(patients.Count + 1, fullName, birthDate, policyNumber, isAttached);
        patients.Add(patient);
        DebugLog.Write(nameof(PatientStorage), $"Пациент {patient.Id} добавлен в хранилище.");
        return patient;
    }

    internal Patient? FindPatientByPolicy(string policyNumber) =>
        patients.FirstOrDefault(patient => patient.PolicyNumber == policyNumber);

    public Patient GetPatient(int patientId)
    {
        DebugLog.Write(nameof(PatientStorage), $"Поиск пациента {patientId}.");
        return patients.FirstOrDefault(p => p.Id == patientId)
            ?? throw new KeyNotFoundException("Пациент не найден.");
    }
}
