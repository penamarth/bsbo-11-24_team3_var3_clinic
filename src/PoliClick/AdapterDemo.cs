using PoliClick.Integration;

namespace PoliClick;

internal static class AdapterDemo
{
    private const string ActivePolicy = "0000000000000001";
    private const string InactivePolicy = "0000000000000002";

    public static void Run()
    {
        Console.WriteLine("ИС «ПолиКлик» проверяет полис через учебный API ТФОМС.");
        RunVersion("Версия 1. FindPolicy возвращает числовой код.", useNewApi: false);
        RunVersion("Версия 2. GetPolicyStatus возвращает текстовый статус.", useNewApi: true);
    }

    private static void RunVersion(string title, bool useNewApi)
    {
        Console.WriteLine($"\n{title}");
        DebugLog.Write(nameof(AdapterDemo), "Обе версии проверяем через Clinic.CheckPolicy.");

        var api = new DemoTfomsApi([ActivePolicy]);
        var clinic = new Clinic(now: null, tfoms: new TfomsAdapter(api, useNewApi));
        ShowResult(clinic, ActivePolicy, "Действующий полис");
        ShowResult(clinic, InactivePolicy, "Недействующий полис");

        var unavailableApi = new DemoTfomsApi([ActivePolicy], isAvailable: false);
        var clinicWithoutConnection = new Clinic(now: null, tfoms: new TfomsAdapter(unavailableApi, useNewApi));
        ShowResult(clinicWithoutConnection, ActivePolicy, "Сбой связи с ТФОМС");
    }

    private static void ShowResult(Clinic clinic, string policyNumber, string scenario)
    {
        try
        {
            var result = clinic.CheckPolicy(policyNumber) ? "полис действует" : "полис недействителен";
            Console.WriteLine($"  {scenario} -> {result}.");
        }
        catch (TimeoutException error)
        {
            Console.WriteLine($"  {scenario} -> {error.Message}");
        }
    }
}
