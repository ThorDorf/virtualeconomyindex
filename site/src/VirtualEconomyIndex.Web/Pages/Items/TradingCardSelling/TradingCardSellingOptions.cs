namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardSelling;

/// <summary>The section <c>TradingCardSelling</c>. The sources of the numbers stand beside them in the configuration.</summary>
public sealed class TradingCardSellingOptions
{
    public const string SectionName = "TradingCardSelling";

    /// <summary>What eBay takes of the sale, in percent, up to <see cref="EbayFeeLimit"/>.</summary>
    public decimal EbayFeePercent { get; set; }

    /// <summary>The price in dollars above which only <see cref="EbayFeePercentAboveLimit"/> is taken of the rest.</summary>
    public decimal EbayFeeLimit { get; set; }

    public decimal EbayFeePercentAboveLimit { get; set; }

    /// <summary>What eBay takes for each order, in dollars.</summary>
    public decimal EbayOrderFee { get; set; }

    /// <summary>The part of the price most card shops pay, in percent.</summary>
    public int ShopLowestPercent { get; set; }

    public int ShopHighestPercent { get; set; }

    /// <summary>Below this price in dollars a single card is hardly worth its postage.</summary>
    public decimal MinimumPrice { get; set; }

    /// <summary>Searches eBay for finished sales; "{query}" is replaced by the card.</summary>
    public string EbaySoldUrlTemplate { get; set; } = string.Empty;
}
