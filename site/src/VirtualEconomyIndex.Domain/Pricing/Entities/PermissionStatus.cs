namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The state of the permission requested from a marketplace to display its prices (DATA-6).</summary>
public enum PermissionStatus
{
    NotAsked,
    Asked,
    Granted,
    Refused,
}
