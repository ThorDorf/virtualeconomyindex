using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The rules of High Level Alchemy in one game.</summary>
public sealed class HighAlchemyOptions
{
    /// <summary>The rune each cast uses up. The fire runes are left out, because a fire staff replaces them.</summary>
    public string RuneName { get; set; } = string.Empty;

    /// <summary>How often the spell can be cast in an hour.</summary>
    public int CastsPerHour { get; set; }

    /// <summary>The hours after which a buy limit starts again.</summary>
    public int BuyLimitHours { get; set; }

    /// <summary>
    /// The largest profit, in percent of the price, that is believed. The spell is a floor below the price, so an item far below it
    /// was sold once by mistake and cannot be bought for that.
    /// </summary>
    public decimal MaximumProfitPercent { get; set; }

    /// <summary>False for a profit too good to be true.</summary>
    public bool IsBelievable(HighAlchemyItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.ProfitPerCast <= item.Price * MaximumProfitPercent / 100m;
    }
}
