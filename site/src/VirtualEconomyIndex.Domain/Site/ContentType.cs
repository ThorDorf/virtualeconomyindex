namespace VirtualEconomyIndex.Domain.Site;

public enum ContentType
{
    Article,
    GlossaryTerm,
    Methodology,
    MarketplaceProfile,
    Statistics,
    Update,
    Legal,
    Author,

    /// <summary>A stand-alone company page of the folder <c>pages/</c>, such as <c>/about/</c> and <c>/contact/</c>.</summary>
    Page,
}
