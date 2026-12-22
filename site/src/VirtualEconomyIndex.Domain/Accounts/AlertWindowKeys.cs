namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of <c>alerts.window_key</c>.</summary>
public static class AlertWindowKeys
{
    public const string Hours24 = "24-hours";

    public const string Days7 = "7-days";

    public static bool IsValid(string? windowKey) => windowKey is Hours24 or Days7;
}
