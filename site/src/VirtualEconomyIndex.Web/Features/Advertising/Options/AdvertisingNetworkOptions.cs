namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

/// <summary>What a network gives us when an account opens: <c>Advertising:Networks:{Network}</c>.</summary>
public sealed class AdvertisingNetworkOptions
{
    public string PublisherIdentifier { get; set; } = string.Empty;

    public string ScriptUrl { get; set; } = string.Empty;
}
