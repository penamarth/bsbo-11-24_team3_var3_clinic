namespace PoliClick;

public sealed class PatientDetachedEventArgs : EventArgs
{
    public int PatientId { get; }
    public IReadOnlyList<string> CancelledAppointmentNumbers { get; }

    internal PatientDetachedEventArgs(int patientId, List<string> cancelledAppointmentNumbers)
    {
        PatientId = patientId;
        CancelledAppointmentNumbers = cancelledAppointmentNumbers.AsReadOnly();
        DebugLog.Write(nameof(PatientDetachedEventArgs), $"Подготовлено уведомление для пациента {patientId}.");
    }
}
