using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>The collection has enough priced items: price rank, collection size and the multiple of the median.</summary>
public sealed class PositionInCollectionFamily(IOptions<ItemSummaryOptions> options) : ItemSentenceFamilyBase
{
    public override string Key => "ItemPositionInCollection";

    public override int Order => 40;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && HasText(facts.CollectionName)
            && facts.CurrentPrice is not null
            && facts.RankInCollection is { } rank
            && facts.CollectionPricedItemCount is { } count
            && facts.CollectionMedianPrice is > 0
            && count >= options.Value.MinimumCollectionItems
            && rank >= 1
            && rank <= count;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["item"] = facts.ItemName };
        if (HasText(facts.CollectionName))
        {
            values["collection"] = facts.CollectionName!;
        }

        if (facts.RankInCollection is { } rank)
        {
            values["rankPhrase"] = rank == 1 ? "most expensive" : SummaryNumberFormats.Ordinal(rank) + " most expensive";
        }

        if (facts.CollectionPricedItemCount is { } count)
        {
            values["count"] = SummaryNumberFormats.Count(count);
        }

        if (facts.CollectionMedianPrice is { } median)
        {
            values["median"] = SummaryNumberFormats.Money(median);
            if (facts.CurrentPrice is { } price && median > 0)
            {
                values["multiple"] = SummaryNumberFormats.Multiple(price / median);
            }
        }

        return values;
    }
}
