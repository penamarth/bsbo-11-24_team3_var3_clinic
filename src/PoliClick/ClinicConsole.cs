using System.Globalization;
using PoliClick.Integration;

namespace PoliClick;

internal sealed class ClinicConsole
{
    private const string FirstPolicy = "0000000000000001";
    private const string SecondPolicy = "0000000000000002";
    private const string ThirdPolicy = "0000000000000003";
    private const string ScreenDivider = "────────────────────────────────────────────────────────";
    private const int SuggestedScheduleDays = 7;
    private readonly DemoNotificationApi notifications = new();
    private readonly AppointmentJournal journal = new();
    private readonly Clinic clinic;
    private readonly PatientNotifier notifier;
    private readonly bool clearScreen;
    private DateTime currentTime = DateTime.Today.AddHours(8);

    public ClinicConsole(bool clearScreen)
    {
        this.clearScreen = clearScreen;
        var tfoms = new TfomsAdapter(new DemoTfomsApi([FirstPolicy, SecondPolicy, ThirdPolicy]), useNewApi: true);
        clinic = new Clinic(() => currentTime, tfoms);
        notifier = new PatientNotifier(new NotificationAdapter(notifications));
        clinic.AppointmentChanged += notifier.OnAppointmentChanged;
        clinic.AppointmentChanged += journal.OnAppointmentChanged;
        clinic.PatientDetached += notifier.OnPatientDetached;

        SeedDemoData();
        DebugLog.Write(nameof(ClinicConsole), "Подготовлена интерактивная сессия.");
    }

    private void SeedDemoData()
    {
        var therapist = clinic.AddDoctor("Иванова Анна Сергеевна", "Терапия", 20);
        var secondTherapist = clinic.AddDoctor("Смирнов Олег Петрович", "Терапия", 20);
        var surgeon = clinic.AddDoctor("Зайцева Елена Игоревна", "Хирургия", 20);
        var patient = clinic.AttachPatient("Петров Алексей Игоревич", new DateOnly(1998, 4, 12), FirstPolicy);
        var anotherPatient = clinic.AttachPatient("Сидоров Илья Олегович", new DateOnly(1995, 7, 3), SecondPolicy);
        clinic.AddPatient("Орлова Марина Викторовна", new DateOnly(1999, 2, 10), ThirdPolicy, isAttached: false);

        var start = currentTime.Date.AddHours(9);
        var tomorrow = start.AddDays(1);
        var therapySlots = clinic.CreateSchedule(therapist.Id, "101", start, start.AddHours(1));
        clinic.CreateSchedule(secondTherapist.Id, "102", start.AddHours(1), start.AddHours(2));
        var surgerySlots = clinic.CreateSchedule(surgeon.Id, "201", start, start.AddHours(1));
        var tomorrowSlots = clinic.CreateSchedule(therapist.Id, "101", tomorrow, tomorrow.AddHours(1));
        clinic.CreateSchedule(secondTherapist.Id, "102", tomorrow.AddHours(1), tomorrow.AddHours(2));
        clinic.AddQueueBoard("1 этаж", "101", "102");
        clinic.AddQueueBoard("2 этаж", "201");

        var completed = clinic.BookAppointment(patient.Id, therapySlots[0].Id);
        var upcoming = clinic.BookAppointment(anotherPatient.Id, surgerySlots[1].Id);
        clinic.BookAppointment(anotherPatient.Id, tomorrowSlots[0].Id);

        currentTime = completed.Slot.Start;
        clinic.StartAppointment(therapist.Id, completed.Id);
        completed.SetExamination("Учебные жалобы", "Учебный анамнез", "Учебный осмотр");
        completed.SetDiagnosis("R69");
        currentTime = currentTime.AddMinutes(10);
        completed.Complete();
        currentTime = upcoming.Slot.Start;
    }

    public void Run()
    {
        try
        {
            Menu("ИС «ПолиКлик»", "Выход",
                [
                    new("Медрегистратор", RegistrarMenu, OpensMenu: true),
                    new("Пациент", PatientMenu, OpensMenu: true),
                    new("Заведующий отделением", ScheduleMenu, OpensMenu: true),
                    new("Врач", DoctorMenu, OpensMenu: true),
                    new("Табло очереди", ShowQueue),
                    new("Уведомления", ShowDeliveries),
                    new("Сдвинуть учебное время", AdvanceTime)
                ],
                introduction: "Загружены учебные карточки, расписание и записи на прием. На табло уже есть вызов.");
        }
        catch (EndOfStreamException)
        {
            // конец ввода завершает интерактивную сессию
        }
    }

    private void RegistrarMenu() => Menu("Медрегистратор", "Назад",
        [
            new("Прикрепить пациента", AttachPatient),
            new("Снять пациента с учета", DetachPatient),
            new("Карточки пациентов", ShowPatients)
        ]);

    private void PatientMenu() => Menu("Пациент", "Назад",
        [
            new("Записаться на прием", BookAppointment),
            new("Посмотреть свои записи", ShowAppointments),
            new("Отменить запись", CancelAppointment)
        ]);

    private void ScheduleMenu() => Menu("Заведующий отделением", "Назад",
        [
            new("Создать расписание", CreateSchedule),
            new("Скопировать расписание", CopySchedule),
            new("Убрать слот", RemoveScheduleSlot),
            new("Посмотреть расписание", ShowSchedule),
            new("Журнал изменений", ShowJournal)
        ]);

    private void DoctorMenu() => Menu("Врач", "Назад",
        [
            new("Провести прием", ConductAppointment),
            new("Подтвердить неявку", MarkNoShow),
            new("Посмотреть табло", ShowQueue),
            new("Приемы на сегодня", ShowTodaysAppointments)
        ]);

    private void Menu(string title, string exitLabel, IReadOnlyList<MenuItem> options, string? introduction = null)
    {
        while (true)
        {
            clinic.UpdateQueue();
            notifier.RetryPending();
            DrawScreen(title);
            if (introduction is not null)
            {
                Console.WriteLine(introduction);
                Console.WriteLine();
                introduction = null;
            }
            var input = ConsoleChoices.Read(options, option => option.Title,
                $"Пункт меню (0–{options.Count})", exitLabel);
            if (!int.TryParse(input, out var selected) || selected < 0 || selected > options.Count)
            {
                Console.WriteLine("\nВыберите номер пункта меню.");
                WaitForMenu();
                continue;
            }
            if (selected == 0)
                return;

            var option = options[selected - 1];
            try
            {
                if (option.OpensMenu)
                {
                    option.Open();
                    continue;
                }

                DrawScreen(option.Title);
                option.Open();
            }
            catch (Exception error) when (error is ArgumentException or FormatException or InvalidOperationException
                or KeyNotFoundException or TimeoutException or InvalidDataException)
            {
                Console.WriteLine($"\n{error.Message}");
            }
            WaitForMenu();
        }
    }

    private void DrawScreen(string title)
    {
        if (clearScreen && ConsoleChoices.IsTerminal)
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
                // Разделители сохраняют читаемость в терминалах, где очистка недоступна.
            }
        }

        Console.WriteLine();
        Console.WriteLine(ScreenDivider);
        Console.WriteLine($"{title} | {currentTime:dd.MM.yyyy HH:mm}");
        Console.WriteLine(ScreenDivider);
        Console.WriteLine();
    }

    private static void WaitForMenu()
    {
        if (!ConsoleChoices.IsTerminal)
            return;

        Console.WriteLine();
        ConsoleChoices.ReadLine("Нажмите Enter, чтобы вернуться в меню");
    }

    private void AttachPatient()
    {
        Console.WriteLine($"Действующие учебные полисы {FirstPolicy}, {SecondPolicy} и {ThirdPolicy}.");
        var policyNumber = ReadInput("Номер полиса");
        var birthDate = ReadDate("Дата рождения");
        var existing = clinic.Patients.FirstOrDefault(patient => patient.PolicyNumber == policyNumber);
        var fullName = existing?.FullName ?? ReadInput("ФИО");
        var residenceChanged = ReadYesNo("Пациент сменил место жительства или пребывания?");
        var patient = clinic.AttachPatient(fullName, birthDate, policyNumber, residenceChanged);
        Console.WriteLine($"Пациент {patient.Id} прикреплен.");
    }

    private void DetachPatient()
    {
        var policyNumber = ReadInput("Номер полиса");
        var birthDate = ReadDate("Дата рождения");
        var detached = clinic.DetachPatient(policyNumber, birthDate);
        Console.WriteLine(detached ? "Пациент снят с учета." : "Пациент уже снят с учета.");
    }

    private void ShowPatients()
    {
        foreach (var patient in clinic.Patients)
        {
            var attachment = patient.IsAttached ? "прикреплен" : "откреплен";
            Console.WriteLine($"{patient.Id}. {patient.FullName}, {patient.BirthDate:dd.MM.yyyy}, полис {patient.PolicyNumber}, {attachment}.");
        }
    }

    private void BookAppointment()
    {
        const string back = "Назад";
        var step = BookingStep.Patient;
        var patientId = 0;
        var specialty = "";
        int? doctorId = null;
        DateOnly date = default;

        while (true)
        {
            switch (step)
            {
                case BookingStep.Patient:
                {
                    var patients = clinic.Patients;
                    var selected = ChooseIndex("Пациент", patients, DescribePatient, back);
                    if (selected < 0)
                        return;
                    patientId = patients[selected].Id;
                    step = BookingStep.Specialty;
                    break;
                }
                case BookingStep.Specialty:
                {
                    var specialties = clinic.GetSpecialties();
                    var selected = ChooseIndex("Специальность", specialties, item => item, back);
                    if (selected < 0)
                    {
                        step = BookingStep.Patient;
                        break;
                    }
                    specialty = specialties[selected];
                    step = BookingStep.SearchMode;
                    break;
                }
                case BookingStep.SearchMode:
                {
                    doctorId = null;
                    var selected = ChooseIndex<string>("Способ поиска", ["По дате", "По ФИО врача"], item => item, back);
                    step = selected switch
                    {
                        0 => BookingStep.Date,
                        1 => BookingStep.Doctor,
                        _ => BookingStep.Specialty
                    };
                    break;
                }
                case BookingStep.Doctor:
                {
                    var doctors = clinic.GetDoctors(specialty);
                    var selected = ChooseIndex("Врач", doctors, DescribeDoctor, back);
                    if (selected < 0)
                    {
                        step = BookingStep.SearchMode;
                        break;
                    }
                    doctorId = doctors[selected].Id;
                    step = BookingStep.Date;
                    break;
                }
                case BookingStep.Date:
                {
                    var dates = clinic.GetFreeDates(specialty, doctorId);
                    var selected = ChooseIndex("День приема", dates, DescribeDate, back);
                    if (selected < 0)
                    {
                        step = doctorId.HasValue ? BookingStep.Doctor : BookingStep.SearchMode;
                        break;
                    }
                    date = dates[selected];
                    step = BookingStep.Slot;
                    break;
                }
                case BookingStep.Slot:
                {
                    var slots = clinic.FindFreeSlots(specialty, date, doctorId);
                    var selected = ChooseIndex($"Свободное время | {DescribeDate(date)}", slots,
                        slot => $"{slot.Start:HH:mm}–{slot.End:HH:mm}, кабинет {slot.CabinetNumber}, {slot.Doctor.FullName}", back);
                    if (selected < 0)
                    {
                        step = BookingStep.Date;
                        break;
                    }

                    var slot = slots[selected];
                    Console.WriteLine($"\n{slot.Doctor.FullName}");
                    Console.WriteLine($"{slot.Start:dd.MM.yyyy HH:mm}–{slot.End:HH:mm}, кабинет {slot.CabinetNumber}.");
                    if (ChooseIndex<string>("Подтверждение записи", ["Подтвердить запись"], item => item,
                            backLabel: "Назад к списку слотов", selectBack: true) < 0)
                        break;

                    var appointment = clinic.BookAppointment(patientId, slot.Id);
                    Console.WriteLine($"\nОформлена запись {appointment.Number}.");
                    Console.WriteLine($"{slot.Start:dd.MM.yyyy HH:mm}, {appointment.Doctor.FullName}, кабинет {appointment.CabinetNumber}.");
                    return;
                }
            }
        }
    }

    private void ShowAppointments()
    {
        var patient = ChoosePatient();
        if (patient.Appointments.Count == 0)
            Console.WriteLine("У пациента пока нет записей.");
        foreach (var appointment in patient.Appointments)
        {
            Console.WriteLine(DescribeAppointment(appointment));
            if (appointment.Status == AppointmentStatus.COMPLETED)
                Console.WriteLine($"   Диагноз по МКБ-10 {appointment.DiagnosisCode}. {appointment.Examination}");
        }
    }

    private void CancelAppointment()
    {
        var patient = ChoosePatient();
        var appointment = Choose("Запись на прием", patient.Appointments
            .Where(item => item.Status == AppointmentStatus.PLANNED).ToList(), DescribeAppointment);
        clinic.CancelAppointment(patient.Id, appointment.Id);
        Console.WriteLine($"Запись {appointment.Number} отменена.");
    }

    private void CreateSchedule()
    {
        var doctor = ChooseDoctor();
        var cabinet = ReadInput("Номер кабинета");
        var date = ChooseScheduleTargetDate("Рабочий день");
        var start = date.ToDateTime(ReadTime("Начало приема"));
        var end = date.ToDateTime(ReadTime("Окончание приема"));
        var slots = clinic.CreateSchedule(doctor.Id, cabinet, start, end);
        Console.WriteLine($"Создано слотов {slots.Count}.");
    }

    private void CopySchedule()
    {
        var doctor = ChooseDoctor();
        var sourceDate = ChooseScheduleDate("Исходный день", GetDoctorSlots(doctor));
        var targetDate = ChooseScheduleTargetDate("День для копии", sourceDate);
        var slots = clinic.CopySchedule(doctor.Id, sourceDate, targetDate);
        Console.WriteLine($"Скопировано слотов {slots.Count}.");
        foreach (var slot in slots)
            Console.WriteLine(DescribeSlot(slot));
    }

    private void RemoveScheduleSlot()
    {
        var removable = clinic.Schedule.Slots.Where(slot => slot.Start > currentTime &&
                (slot.IsFree || slot.Reservation?.Status == AppointmentStatus.PLANNED))
            .OrderBy(slot => slot.Start).ToList();
        var selected = Choose("Слот для удаления", removable, DescribeSlot);
        int? replacementId = null;
        if (!selected.IsFree && ReadYesNo("Перенести запись к другому врачу?"))
        {
            var replacements = removable.Where(slot => slot.IsFree && slot.Doctor.Id != selected.Doctor.Id &&
                    string.Equals(slot.Doctor.Specialty, selected.Doctor.Specialty, StringComparison.OrdinalIgnoreCase))
                .ToList();
            replacementId = Choose("Слот для переноса", replacements, DescribeSlot).Id;
        }

        clinic.RemoveScheduleSlot(selected.Id, replacementId);
        Console.WriteLine($"Слот {selected.Id} удален.");
    }

    private void ShowSchedule()
    {
        var doctor = ChooseDoctor();
        var schedule = GetDoctorSlots(doctor);
        var date = ChooseScheduleDate("Рабочий день", schedule);
        var slots = schedule.Where(slot => DateOnly.FromDateTime(slot.Start) == date)
            .OrderBy(slot => slot.Start).ToList();
        Console.WriteLine();
        if (slots.Count == 0)
            Console.WriteLine("На этот день слотов нет.");
        foreach (var slot in slots)
            Console.WriteLine(DescribeSlot(slot));
    }

    private void ShowJournal()
    {
        var changes = journal.GetChanges();
        if (changes.Count == 0)
            Console.WriteLine("Изменений записей пока нет.");
        foreach (var change in changes)
        {
            var previous = $"Запись {change.AppointmentNumber} на {change.PreviousSlot.Start:dd.MM.yyyy HH:mm}, кабинет {change.PreviousSlot.CabinetNumber}";
            Console.WriteLine(change.NewSlot is { } slot
                ? $"{previous}, перенесена на {slot.Start:dd.MM.yyyy HH:mm}, кабинет {slot.CabinetNumber}."
                : $"{previous}, отменена.");
        }
    }

    private void ConductAppointment()
    {
        var doctor = ChooseDoctor();
        var selected = Choose("Запись на сегодня", GetTodaysAppointments(doctor)
            .Where(item => item.IsActive).ToList(), DescribeAppointment);
        var appointment = selected.Status == AppointmentStatus.IN_PROGRESS
            ? clinic.OpenAppointment(doctor.Id, selected.Id)
            : null;

        Console.WriteLine();
        Console.WriteLine($"Прием {selected.Number} | {selected.Patient.FullName}");
        if (appointment is not null)
            Console.WriteLine("Сохраненные значения указаны в квадратных скобках. Enter оставляет значение поля.");

        var complaints = ReadInput("Жалобы", savedValue: appointment?.Complaints);
        var anamnesis = ReadInput("Анамнез (необязательно)", optional: true, savedValue: appointment?.Anamnesis);
        var examination = ReadInput("Осмотр", savedValue: appointment?.Examination);
        var diagnosis = ReadInput("Код МКБ-10", savedValue: appointment?.DiagnosisCode);

        if (appointment is { Prescriptions.Count: > 0 })
        {
            Console.WriteLine("\nСохраненные назначения");
            foreach (var savedPrescription in appointment.Prescriptions)
                Console.WriteLine($"  - {savedPrescription}");
        }
        var prescription = ReadInput("Новое назначение (необязательно)", optional: true);

        appointment ??= clinic.StartAppointment(doctor.Id, selected.Id);
        appointment.SetExamination(complaints, anamnesis, examination);
        appointment.SetDiagnosis(diagnosis);
        if (prescription.Length > 0)
            appointment.AddPrescription(prescription);
        appointment.Complete();
        Console.WriteLine($"\nПрием по записи {appointment.Number} завершен.");
    }

    private void MarkNoShow()
    {
        var doctor = ChooseDoctor();
        var appointment = Choose("Запись с опозданием от 15 минут", GetTodaysAppointments(doctor)
            .Where(item => item.Status == AppointmentStatus.PLANNED &&
                currentTime - item.Slot.Start >= TimeSpan.FromMinutes(15)).ToList(), DescribeAppointment);
        clinic.MarkNoShow(doctor.Id, appointment.Id);
        Console.WriteLine($"Неявка по записи {appointment.Number} подтверждена.");
    }

    private void ShowTodaysAppointments()
    {
        var doctor = ChooseDoctor();
        var appointments = GetTodaysAppointments(doctor);
        Console.WriteLine($"\n{doctor.FullName} | {currentTime:dd.MM.yyyy}");
        if (appointments.Count == 0)
            Console.WriteLine("На сегодня записей нет.");

        foreach (var appointment in appointments)
        {
            Console.WriteLine($"{appointment.Slot.Start:HH:mm} | кабинет {appointment.CabinetNumber} | " +
                $"{appointment.Number} | {appointment.Patient.FullName} | {DescribeAppointmentState(appointment)}");
        }
    }

    private void ShowQueue()
    {
        foreach (var board in clinic.QueueBoards)
        {
            Console.WriteLine($"Табло «{board.Id}», кабинеты {string.Join(", ", board.CabinetNumbers)}.");
            if (board.Calls.Count == 0)
                Console.WriteLine("Ожидающих вызовов нет.");
            foreach (var call in board.Calls)
                Console.WriteLine($"Запись {call.Value}, кабинет {call.Key}.");
        }
    }

    private void ShowDeliveries()
    {
        var delivered = notifications.GetDeliveredMessages();
        Console.WriteLine($"Принято сервисом {delivered.Count}. Ожидает отправки {notifier.PendingCount}.");
        foreach (var delivery in delivered)
            Console.WriteLine($"{delivery.RecipientKey}. {delivery.Body}");
    }

    private void AdvanceTime()
    {
        var minutes = ReadNumber("На сколько минут вперед?");
        if (minutes <= 0)
            throw new FormatException("Введите число минут больше нуля.");

        currentTime = currentTime.AddMinutes(minutes);
        Console.WriteLine($"\nУчебное время {currentTime:dd.MM.yyyy HH:mm}.");
    }

    private IReadOnlyList<Appointment> GetTodaysAppointments(Doctor doctor) => clinic.Patients
        .SelectMany(patient => patient.Appointments)
        .Where(appointment => appointment.Doctor.Id == doctor.Id && appointment.Slot.Start.Date == currentTime.Date)
        .OrderBy(appointment => appointment.Slot.Start).ToList();

    private IReadOnlyList<TimeSlot> GetDoctorSlots(Doctor doctor) => clinic.Schedule.Slots
        .Where(slot => slot.Doctor.Id == doctor.Id).ToList();

    private DateOnly ChooseScheduleDate(string label, IReadOnlyList<TimeSlot> schedule)
    {
        if (schedule.Count == 0)
            throw new InvalidOperationException("У врача пока нет расписания.");

        var dates = schedule.Select(slot => DateOnly.FromDateTime(slot.Start))
            .Distinct().OrderBy(date => date).ToList();
        return ChooseDate(label, dates);
    }

    private DateOnly ChooseScheduleTargetDate(string label, DateOnly? sourceDate = null)
    {
        var today = DateOnly.FromDateTime(currentTime);
        var remainingDays = DateOnly.MaxValue.DayNumber - today.DayNumber + 1;
        var dates = Enumerable.Range(today.DayNumber, Math.Min(SuggestedScheduleDays, remainingDays))
            .Select(DateOnly.FromDayNumber)
            .Where(date => date != sourceDate).ToList();
        return ChooseDate(label, dates);
    }

    private DateOnly ChooseDate(string label, IReadOnlyList<DateOnly> dates)
    {
        if (dates.Count == 0)
            return ReadDate(label);

        Console.WriteLine($"\n{label}");
        var input = ConsoleChoices.Read(dates, DescribeDate, "Номер из списка или дата (дд.мм.гггг)").Trim();
        if (int.TryParse(input, out var selected) && selected >= 1 && selected <= dates.Count)
            return dates[selected - 1];
        if (TryParseDate(input, out var date))
            return date;

        throw new FormatException("Выберите номер из списка или введите дату в формате дд.мм.гггг.");
    }

    private Patient ChoosePatient() => Choose("Пациент", clinic.Patients, DescribePatient);

    private Doctor ChooseDoctor() => Choose("Врач", clinic.Doctors, DescribeDoctor);

    private static string DescribePatient(Patient patient) => $"{patient.FullName} (ID {patient.Id})";

    private static string DescribeDoctor(Doctor doctor) => $"{doctor.FullName}, {doctor.Specialty}";

    private string DescribeDate(DateOnly date)
    {
        var text = date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var today = DateOnly.FromDateTime(currentTime);
        return (date.DayNumber - today.DayNumber) switch
        {
            0 => $"{text} (сегодня)",
            1 => $"{text} (завтра)",
            _ => text
        };
    }

    private static string DescribeSlot(TimeSlot slot) =>
        $"Слот {slot.Id}, {slot.Start:dd.MM.yyyy HH:mm}–{slot.End:HH:mm}, кабинет {slot.CabinetNumber}, " +
        $"{slot.Doctor.FullName}, {(slot.IsFree ? "свободен" : "занят")}";

    private static string DescribeAppointment(Appointment appointment) =>
        $"{appointment.Number}, {appointment.Slot.Start:dd.MM.yyyy HH:mm}, кабинет {appointment.CabinetNumber}, {appointment.Status}";

    private static string DescribeAppointmentState(Appointment appointment) => appointment.Status switch
    {
        AppointmentStatus.PLANNED when appointment.CalledAt is { } time => $"Вызван в {time:HH:mm}",
        AppointmentStatus.PLANNED => "Ожидает вызова",
        AppointmentStatus.IN_PROGRESS => "Идет прием",
        AppointmentStatus.COMPLETED => "Завершен",
        AppointmentStatus.CANCELLED => "Отменен",
        AppointmentStatus.NO_SHOW => "Неявка",
        _ => appointment.Status.ToString()
    };

    private static T Choose<T>(string label, IReadOnlyList<T> items, Func<T, string> describe) =>
        items[ChooseIndex(label, items, describe)];

    private static int ChooseIndex<T>(string label, IReadOnlyList<T> items, Func<T, string> describe,
        string? backLabel = null, bool selectBack = false)
    {
        if (items.Count == 0 && backLabel is null)
            throw new InvalidOperationException($"{label}. Список пуст.");

        Console.WriteLine($"\n{label}");
        if (items.Count == 0)
            Console.WriteLine("Подходящих вариантов нет.");

        var minimum = backLabel is null ? 1 : 0;
        var prompt = items.Count == 0 ? "Вернуться к предыдущему шагу (0)" : $"Номер варианта ({minimum}–{items.Count})";
        while (true)
        {
            var input = ConsoleChoices.Read(items, describe, prompt, backLabel, selectBack);
            if (int.TryParse(input, out var selected) && selected >= minimum && selected <= items.Count)
                return selected - 1;

            if (backLabel is null)
                throw new FormatException("Выберите номер из списка.");
            Console.WriteLine("Выберите номер из списка.");
        }
    }

    private static string ReadInput(string label, bool optional = false, string? savedValue = null)
    {
        var prompt = string.IsNullOrEmpty(savedValue) ? label : $"{label} [{savedValue}]";
        var canClear = optional && !string.IsNullOrEmpty(savedValue);
        if (canClear)
            prompt += " (дефис очищает поле)";

        var input = ConsoleChoices.ReadLine(prompt).Trim();
        if (canClear && input == "-")
            return "";

        var value = input.Length == 0 ? savedValue ?? "" : input;
        if (!optional && value.Length == 0)
            throw new FormatException("Введите значение.");

        return value;
    }

    private static int ReadNumber(string label) => int.TryParse(ReadInput(label), out var number)
        ? number : throw new FormatException("Введите целое число.");

    private static DateOnly ReadDate(string label) =>
        TryParseDate(ReadInput($"{label} (дд.мм.гггг)"), out var date)
            ? date : throw new FormatException("Введите дату в формате дд.мм.гггг.");

    private static bool TryParseDate(string input, out DateOnly date) =>
        DateOnly.TryParseExact(input, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static TimeOnly ReadTime(string label) =>
        TimeOnly.TryParseExact(ReadInput($"{label} (чч:мм)"), "HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var time)
            ? time : throw new FormatException("Введите время в формате чч:мм.");

    private static bool ReadYesNo(string label) => ReadInput($"{label} (д/н)").ToLowerInvariant() switch
    {
        "д" or "да" => true,
        "н" or "нет" => false,
        _ => throw new FormatException("Введите д или н.")
    };

    private enum BookingStep
    {
        Patient,
        Specialty,
        SearchMode,
        Doctor,
        Date,
        Slot
    }

    private sealed record MenuItem(string Title, Action Open, bool OpensMenu = false);
}
