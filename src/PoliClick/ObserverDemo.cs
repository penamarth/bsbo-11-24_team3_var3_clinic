namespace PoliClick;

internal static class ObserverDemo
{
    public static void Run()
    {
        DebugLog.Write(nameof(ObserverDemo), "Запуск демонстрации Наблюдателя.");
        Console.WriteLine("ИС «ПолиКлик». Наблюдатель при изменении расписания\n");

        var currentTime = DateTime.Today.AddHours(8);
        var clinic = new Clinic(() => currentTime);
        var doctor = clinic.AddDoctor("Иванова Анна Сергеевна", "Терапия", 20);
        var replacementDoctor = clinic.AddDoctor("Смирнов Олег Петрович", "Терапия", 20);
        var firstPatient = clinic.AddPatient("Петров Алексей Игоревич", new DateOnly(1998, 4, 12), "0000000000000001");
        var secondPatient = clinic.AddPatient("Сидоров Илья Олегович", new DateOnly(1995, 7, 3), "0000000000000002");
        var start = currentTime.Date.AddHours(9);
        var slots = clinic.CreateSchedule(doctor.Id, "101", start, start.AddMinutes(40));
        var replacementStart = start.AddHours(1);
        var replacement = clinic.CreateSchedule(replacementDoctor.Id, "102", replacementStart, replacementStart.AddMinutes(20))[0];
        var moved = clinic.BookAppointment(firstPatient.Id, slots[0].Id);
        var cancelled = clinic.BookAppointment(secondPatient.Id, slots[1].Id);

        var notifier = new ConsoleAppointmentNotifier();
        clinic.AppointmentChanged += notifier.OnAppointmentChanged;
        clinic.AppointmentChanged += WriteToJournal;

        Console.WriteLine($"Убираем слот записи {moved.Number} и выбираем свободный слот другого врача.");
        clinic.RemoveScheduleSlot(slots[0].Id, replacement.Id);
        Console.WriteLine($"В расписании запись {moved.Number} на {moved.Slot.Start:HH:mm}, кабинет {moved.CabinetNumber}.\n");

        clinic.AppointmentChanged -= WriteToJournal;
        Console.WriteLine($"Журнал отписался. Убираем слот записи {cancelled.Number} без переноса.");
        clinic.RemoveScheduleSlot(slots[1].Id);
        Console.WriteLine($"Запись {cancelled.Number} получила статус {cancelled.Status}.");
    }

    private static void WriteToJournal(object? sender, AppointmentChangedEventArgs change)
    {
        Console.WriteLine($"[Журнал] Получено изменение записи {change.AppointmentNumber}.");
    }
}
