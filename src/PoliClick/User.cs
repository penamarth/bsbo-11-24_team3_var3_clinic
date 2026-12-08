namespace PoliClick;

public abstract class User
{
    public int Id { get; }
    public string FullName { get; }

    protected User(int id, string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        Id = id;
        FullName = fullName.Trim();
        DebugLog.Write(nameof(User), $"Назначен идентификатор пользователя {Id}.");
    }
}
