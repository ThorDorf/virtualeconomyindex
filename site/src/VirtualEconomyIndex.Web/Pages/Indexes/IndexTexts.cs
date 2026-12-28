using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using CurrencyCode = VirtualEconomyIndex.Domain.Pricing.CurrencyCode;

namespace VirtualEconomyIndex.Web.Pages.Indexes;

/// <summary>How the value of an index is said: points, a market value, or what its fixed basket costs.</summary>
/// <param name="AmountPerPoint">What one point is worth in <paramref name="CurrencyCode"/>; null for an index in points.</param>
/// <param name="CurrencyCode">The currency of the amount.</param>
public sealed record IndexLevel(decimal? AmountPerPoint, string? CurrencyCode);

/// <summary>The words and numbers that the list of indexes and the index pages share.</summary>
public sealed class IndexTexts(IDisplayFormatter formatter, IStringLocalizer<IndexModel> text, IOptions<IndexPageOptions> options, IConfiguration configuration)
{
    /// <summary>What the index is about in the words of a player; its official name when it has no title.</summary>
    public string Title(string indexSlug, string name) => text[$"Title.{indexSlug}"] is { ResourceNotFound: false } title ? title.Value : name;

    /// <summary>
    /// The level of an index. The units of a fixed basket are in proportion to its quantities, so one item tells what a point costs.
    /// While an item is missing from the basket there is no honest cost, and the index is in points.
    /// </summary>
    public IndexLevel LevelOf(string indexSlug, decimal divisor, int constituentCount, string? sourceKey, decimal units, string? currencyCode)
    {
        var currency = currencyCode ?? CurrencyCode.UnitedStatesDollar.Value;
        if (string.Equals(indexSlug, options.Value.MarketCapitalisationIndexSlug, StringComparison.Ordinal))
        {
            return new IndexLevel(1m, currency);
        }

        var definition = IndexDefinitionOptions.Read(configuration, indexSlug);
        if (definition is not { IsBasketCost: true } || sourceKey is null || units <= 0m)
        {
            return new IndexLevel(null, null);
        }

        var quantities = configuration.GetSection($"{IndexDefinitionOptions.SectionPath(indexSlug)}:Rule:Quantities");
        var quantity = quantities.GetValue<decimal>(sourceKey);
        return quantity > 0m && quantities.GetChildren().Count() == constituentCount
            ? new IndexLevel(divisor * quantity / units, currency)
            : new IndexLevel(null, null);
    }

    /// <summary>The value in words, such as "3.93B gp", "$202.3M" or "1,000.86 points".</summary>
    public string LevelText(IndexLevel level, decimal value)
    {
        ArgumentNullException.ThrowIfNull(level);
        return level.AmountPerPoint is { } amount
            ? formatter.FormatMarketValue(value * amount, level.CurrencyCode)
            : text["Points", formatter.FormatIndexValue(value)].Value;
    }

    /// <summary>The pictures that an index without items of its own shows; none when no other index lends it any.</summary>
    public IReadOnlyList<string> BorrowedPicturesOf(string indexSlug, IReadOnlyList<IndexListEntryReadModel> all) =>
        options.Value.BorrowedPictures.TryGetValue(indexSlug, out var lender)
            ? [.. (all.FirstOrDefault(other => other.Slug == lender)?.Constituents ?? []).Select(constituent => constituent.ImageSourceUrl)]
            : [];

    public string? ArrowOf(decimal? changePercent) => formatter.GetChangeDirection(changePercent) switch
    {
        ChangeDirection.Gain => IconNames.ArrowUp,
        ChangeDirection.Loss => IconNames.ArrowDown,
        _ => null,
    };
}
