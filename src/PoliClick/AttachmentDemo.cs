using PoliClick.Integration;

namespace PoliClick;

internal static class AttachmentDemo
{
    private const string ActivePolicy = "0000000000000001";
    private const string InactivePolicy = "0000000000000002";
    private const string PatientName = "Петров Алексей Игоревич";

    public static void Run()
    {
        DebugLog.Write(nameof(AttachmentDemo), "Запуск демонстрации прикрепления и открепления.");
        Console.WriteLine("ИС «ПолиКлик». Постановка и снятие с учета\n");

        var currentTime = DateTime.Today.AddHours(8);
        var today = DateOnly.FromDateTime(currentTime);
        var birthDate = new DateOnly(1998, 4, 12);
        var api = new DemoTfomsApi([ActivePolicy]);
        var clinic = new Clinic(() => currentTime, new TfomsAdapter(api, useNewApi: true));
        var notifications = new DemoNotificationApi();
        var notifier = new PatientNotifier(new NotificationAdapter(notifications));
        clinic.PatientDetached += notifier.OnPatientDetached;

        ShowRejection<InvalidOperationException>("Недействующий полис", () =>
            clinic.AttachPatient(PatientName, birthDate, InactivePolicy));

        var patient = clinic.AttachPatient(PatientName, birthDate, ActivePolicy);
        Console.WriteLine($"Пациент {patient.Id} прикреплен по действующему полису.");

        var doctor = clinic.AddDoctor("Иванова Анна Сергеевна", "Терапия", 20);
        var start = currentTime.Date.AddHours(9);
        var slots = clinic.CreateSchedule(doctor.Id, "101", start, start.AddHours(1));
        var appointment = clinic.BookAppointment(patient.Id, slots[0].Id);
        currentTime = slots[0].Start;
        clinic.StartAppointment(doctor.Id, appointment.Id);
        appointment.SetExamination("Учебные жалобы", "Учебный анамнез", "Учебный осмотр");
        appointment.SetDiagnosis("R69");
        currentTime = currentTime.AddMinutes(10);
        appointment.Complete();

        var future = clinic.BookAppointment(patient.Id, slots[1].Id);
        Console.WriteLine("\nМедрегистратор открепляет пациента.");
        clinic.DetachPatient(ActivePolicy, birthDate);
        PrintLatestNotification(notifications);
        Console.WriteLine($"Запись {future.Number} получила статус {future.Status}. " +
            $"Слот свободен: {future.Slot.IsFree}. Завершенных приемов в истории: {patient.GetMedicalHistory().Count}.");
        ShowRejection<InvalidOperationException>("Попытка записаться после открепления", () =>
            clinic.BookAppointment(patient.Id, slots[2].Id));

        var reattached = clinic.AttachPatient(PatientName, birthDate, ActivePolicy);
        Console.WriteLine($"\nПациент снова прикреплен. Номер карточки {reattached.Id} сохранен.");
        clinic.BookAppointment(reattached.Id, slots[1].Id);

        Console.WriteLine("Учебный ТФОМС сообщает о прикреплении к другой поликлинике.");
        if (api.SimulateExternalAttachment(ActivePolicy, "CLINIC-2", today) != "OK")
            throw new InvalidOperationException("Учебный ТФОМС не зарегистрировал смену поликлиники.");
        PrintLatestNotification(notifications);

        ShowRejection<InvalidOperationException>("Повторная смена раньше чем через год", () =>
            clinic.AttachPatient(PatientName, birthDate, ActivePolicy));
        clinic.AttachPatient(PatientName, birthDate, ActivePolicy, residenceChanged: true);
        Console.WriteLine("При смене места жительства прикрепление разрешено.");

        var unavailableApi = new DemoTfomsApi([ActivePolicy], isAvailable: false);
        var clinicWithoutConnection = new Clinic(() => currentTime, new TfomsAdapter(unavailableApi, useNewApi: true));
        ShowRejection<TimeoutException>("Сбой связи при прикреплении", () =>
            clinicWithoutConnection.AttachPatient(PatientName, birthDate, ActivePolicy));
    }

    private static void PrintLatestNotification(DemoNotificationApi api)
    {
        var delivery = api.GetDeliveredMessages()[^1];
        Console.WriteLine($"[Уведомление] {delivery.RecipientKey}. {delivery.Body}");
    }

    private static void ShowRejection<TException>(string scenario, Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException error)
        {
            Console.WriteLine($"{scenario}. {error.Message}");
            return;
        }

        throw new InvalidOperationException($"Ожидался отказ в сценарии «{scenario}».");
    }
}
