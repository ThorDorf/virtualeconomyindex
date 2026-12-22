using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>The sentence to quote for a price: who says it, what, when and where.</summary>
public sealed class EmbedCitation(EmbedLinks links, IAbsoluteUrlBuilder absoluteUrlBuilder, IDisplayFormatter formatter, IStringLocalizer<EmbedModule> text)
{
    public const string PartialPath = "~/Features/Embeds/_EmbedOffer.cshtml";

    public string OfPrice(string name, PriceReadModel price, string pagePath)
    {
        ArgumentNullException.ThrowIfNull(price);
        return text[
            "Citation",
            links.SiteName,
            name,
            formatter.FormatPrice(price.Amount),
            formatter.FormatDate(new DateTimeOffset(DateTime.SpecifyKind(price.ObservedAtUtc, DateTimeKind.Utc))),
            absoluteUrlBuilder.Build(pagePath)].Value;
    }
}
