namespace PoliClick;

internal static class PrototypeDemo
{
    public static void Run()
    {
        DebugLog.Write(nameof(PrototypeDemo), "Запуск демонстрации Прототипа.");
        Console.WriteLine("ИС «ПолиКлик». Копирование расписания\n");

        var currentTime = DateTime.Today.AddHours(8);
        var clinic = new Clinic(() => currentTime);
        var doctor = clinic.AddDoctor("Иванова Анна Сергеевна", "Терапия", 20);
        var patient = clinic.AddPatient("Петров Алексей Игоревич", new DateOnly(1998, 4, 12), "0000000000000001");
        var start = currentTime.Date.AddHours(9);
        var morning = clinic.CreateSchedule(doctor.Id, "101", start, start.AddMinutes(40));
        var afternoon = clinic.CreateSchedule(doctor.Id, "102", start.AddHours(3), start.AddHours(3).AddMinutes(20));
        var booking = clinic.BookAppointment(patient.Id, morning[0].Id);
        var sourceDate = DateOnly.FromDateTime(start);
        var targetDate = sourceDate.AddDays(1);
        var copies = clinic.CopySchedule(doctor.Id, sourceDate, targetDate);

        Console.WriteLine($"Расписание врача скопировано с {sourceDate:dd.MM.yyyy} на {targetDate:dd.MM.yyyy}.");
        foreach (var (source, copy) in morning.Concat(afternoon).Zip(copies))
        {
            Console.WriteLine($"Слот {source.Id} → {copy.Id}. {copy.Start:HH:mm}–{copy.End:HH:mm}, " +
                $"кабинет {copy.CabinetNumber}. Свободен {copy.IsFree}.");
        }

        Console.WriteLine($"Запись {booking.Number} занимает исходный слот {booking.Slot.Id}.");
        try
        {
            clinic.CopySchedule(doctor.Id, sourceDate, targetDate);
            throw new Exception("Повторное копирование должно быть отклонено.");
        }
        catch (InvalidOperationException error)
        {
            Console.WriteLine($"Повторное копирование отклонено. {error.Message}");
        }
    }
}
