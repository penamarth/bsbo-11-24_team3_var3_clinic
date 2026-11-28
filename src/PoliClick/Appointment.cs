using System.Text.RegularExpressions;

namespace PoliClick;

public enum AppointmentStatus
{
    PLANNED,
    IN_PROGRESS,
    COMPLETED,
    CANCELLED,
    NO_SHOW
}

public sealed class Appointment
{
    private readonly Func<DateTime> now;
    private readonly List<string> prescriptions = [];

    public int Id { get; }
    public string Number => $"A{Id:D4}";
    public Patient Patient { get; }
    public Doctor Doctor { get; private set; }
    public string CabinetNumber { get; private set; }
    public TimeSlot Slot { get; private set; }
    public AppointmentStatus Status { get; private set; } = AppointmentStatus.PLANNED;
    public bool IsActive => Status is AppointmentStatus.PLANNED or AppointmentStatus.IN_PROGRESS;
    public DateTime? StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public DateTime? CalledAt { get; private set; }
    public string Complaints { get; private set; } = "";
    public string Anamnesis { get; private set; } = "";
    public string Examination { get; private set; } = "";
    public string DiagnosisCode { get; private set; } = "";
    public IReadOnlyList<string> Prescriptions => prescriptions.AsReadOnly();

    internal Appointment(int id, Patient patient, TimeSlot slot, Func<DateTime> now)
    {
        Id = id;
        Patient = patient;
        Slot = slot;
        Doctor = slot.Doctor;
        CabinetNumber = slot.CabinetNumber;
        this.now = now;
        DebugLog.Write(nameof(Appointment), $"Создана запись {Number} со статусом {Status}.");
    }

    // начало проходит через Clinic, где проверяется занятость врача, пациента и кабинета
    internal void Start(DateTime startedAt)
    {
        if (Status != AppointmentStatus.PLANNED)
            throw new InvalidOperationException("Начать можно только запланированный прием.");

        StartedAt = startedAt;
        Status = AppointmentStatus.IN_PROGRESS;
        DebugLog.Write(nameof(Appointment), $"Прием {Number} начат.");
    }

    internal void Call(DateTime calledAt)
    {
        if (Status != AppointmentStatus.PLANNED || CalledAt is not null)
            throw new InvalidOperationException("Запись уже вызвана или недоступна для вызова.");

        CalledAt = calledAt;
        DebugLog.Write(nameof(Appointment), $"Вызов по записи {Number} отмечен в {calledAt:HH:mm}.");
    }

    internal void MarkNoShow(DateTime currentTime)
    {
        if (Status != AppointmentStatus.PLANNED)
            throw new InvalidOperationException("Неявку можно отметить только для запланированной записи.");
        if (currentTime - Slot.Start < TimeSpan.FromMinutes(15))
            throw new InvalidOperationException("Неявку можно отметить через 15 минут после начала слота.");

        Status = AppointmentStatus.NO_SHOW;
        DebugLog.Write(nameof(Appointment), $"Неявка по записи {Number} подтверждена врачом.");
    }

    public void SetExamination(string complaints, string anamnesis, string examination)
    {
        EnsureInProgress();
        ArgumentException.ThrowIfNullOrWhiteSpace(complaints);
        ArgumentException.ThrowIfNullOrWhiteSpace(examination);

        Complaints = complaints.Trim();
        Anamnesis = anamnesis?.Trim() ?? "";
        Examination = examination.Trim();
    }

    public void SetDiagnosis(string code)
    {
        EnsureInProgress();
        code = code?.Trim().ToUpperInvariant() ?? "";
        if (!Regex.IsMatch(code, @"\A[A-Z][0-9]{2}(\.[0-9])?\z"))
            throw new ArgumentException("Укажите код МКБ-10, например J06.9.", nameof(code));

        DiagnosisCode = code;
    }

    public void AddPrescription(string prescription)
    {
        EnsureInProgress();
        ArgumentException.ThrowIfNullOrWhiteSpace(prescription);
        prescriptions.Add(prescription.Trim());
    }

    public void Complete()
    {
        EnsureInProgress();
        if (string.IsNullOrWhiteSpace(Complaints) || string.IsNullOrWhiteSpace(Examination) ||
            string.IsNullOrWhiteSpace(DiagnosisCode))
        {
            throw new InvalidOperationException("Для завершения нужны жалобы, осмотр и диагноз.");
        }

        var finishedAt = now();
        if (finishedAt < StartedAt)
            throw new InvalidOperationException("Время завершения не может быть раньше начала приема.");

        FinishedAt = finishedAt;
        Status = AppointmentStatus.COMPLETED;
        DebugLog.Write(nameof(Appointment), $"Прием {Number} завершен.");
    }

    internal void Cancel()
    {
        if (Status != AppointmentStatus.PLANNED)
            throw new InvalidOperationException("Отменить можно только запланированную запись.");

        Slot.Release(this);
        Status = AppointmentStatus.CANCELLED;
        DebugLog.Write(nameof(Appointment), $"Запись {Number} отменена.");
    }

    internal void MoveTo(TimeSlot newSlot)
    {
        if (Status != AppointmentStatus.PLANNED)
            throw new InvalidOperationException("Перенести можно только запланированную запись.");
        if (newSlot.Doctor.Id == Doctor.Id ||
            !string.Equals(newSlot.Doctor.Specialty, Doctor.Specialty, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Для переноса выберите другого врача той же специальности.");
        }

        newSlot.Reserve(this);
        Slot.Release(this);
        Slot = newSlot;
        Doctor = newSlot.Doctor;
        CabinetNumber = newSlot.CabinetNumber;
        CalledAt = null;
        DebugLog.Write(nameof(Appointment), $"Запись {Number} перенесена в слот {newSlot.Id}.");
    }

    private void EnsureInProgress()
    {
        if (Status != AppointmentStatus.IN_PROGRESS)
            throw new InvalidOperationException("Менять данные можно только во время незавершенного приема.");
    }
}
