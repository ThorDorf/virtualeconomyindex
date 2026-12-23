namespace VirtualEconomyIndex.Web.Features.Advertising.AdsTxt;

/// <summary>The <c>Advertising:AdsTxt</c> configuration section.</summary>
public sealed class AdsTxtOptions
{
    public const string SectionName = "Advertising:AdsTxt";

    public AdsTxtMode Mode { get; set; } = AdsTxtMode.Placeholder;

    public string OwnerDomain { get; set; } = string.Empty;

    /// <summary>The records of the networks, for example the one line Google gives with an account.</summary>
    public IList<string> Lines { get; } = [];

    public string RedirectUrl { get; set; } = string.Empty;
}
