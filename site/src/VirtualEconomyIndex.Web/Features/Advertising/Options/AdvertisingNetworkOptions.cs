namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

/// <summary>What a network gives us when an account opens: <c>Advertising:Networks:{Network}</c>.</summary>
public sealed class AdvertisingNetworkOptions
{
    public string PublisherIdentifier { get; set; } = string.Empty;

    /// <summary>The advertising unit every slot uses. It is a responsive unit, so one fits every size.</summary>
    public string AdUnitIdentifier { get; set; } = string.Empty;

    public string ScriptUrl { get; set; } = string.Empty;
}
