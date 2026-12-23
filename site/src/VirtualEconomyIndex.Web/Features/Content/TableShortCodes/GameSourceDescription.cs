namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The configured source of the prices of one game.</summary>
public sealed class GameSourceDescription
{
    public string Source { get; set; } = string.Empty;

    /// <summary>The address of the source, or empty.</summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>What the site takes from the source.</summary>
    public string Taken { get; set; } = string.Empty;

    /// <summary>How often the site asks.</summary>
    public string Frequency { get; set; } = string.Empty;

    /// <summary>The attribution text.</summary>
    public string Attribution { get; set; } = string.Empty;

    /// <summary>The connector whose settings the frequency and the attribution repeat, or empty when several marketplaces are named.</summary>
    public string Connector { get; set; } = string.Empty;
}
