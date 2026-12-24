namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The configured facts of one data source (compliance document section 10.6).</summary>
public sealed class DataSourceDescription
{
    /// <summary>What the site takes from the source.</summary>
    public string Taken { get; set; } = string.Empty;

    /// <summary>How often the site asks.</summary>
    public string Frequency { get; set; } = string.Empty;

    /// <summary>The attribution text.</summary>
    public string Attribution { get; set; } = string.Empty;

    /// <summary>The day the terms of the source were read; unset until someone has read them.</summary>
    public DateOnly? TermsReadOn { get; set; }
}
