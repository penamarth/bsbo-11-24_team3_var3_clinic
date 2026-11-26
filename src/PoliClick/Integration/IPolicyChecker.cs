namespace PoliClick.Integration;

public interface IPolicyChecker
{
    /// <summary>Проверяет действие полиса ОМС по его номеру.</summary>
    /// <exception cref="TimeoutException">Проверка недоступна.</exception>
    bool IsPolicyValid(string policyNumber);
}
