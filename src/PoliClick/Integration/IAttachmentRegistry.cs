namespace PoliClick.Integration;

public interface IAttachmentRegistry : IPolicyChecker
{
    event Action<string>? ExternalAttachmentRegistered;

    string? GetAttachedClinic(string policyNumber);
    void RegisterAttachment(string policyNumber, string clinicCode, DateOnly date, bool residenceChanged);
    void RegisterDetachment(string policyNumber, string clinicCode);
}
