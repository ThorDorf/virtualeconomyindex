using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>What the tool does differently in one game.</summary>
public sealed class WhatIfPurchaseGameOptions
{
    /// <summary>The slugs of the well-known items the page can open with, the best known first.</summary>
    public IList<string> OpeningItems { get; } = [];

    /// <summary>The amount the page opens with, in hundredths of the currency of the game; null for that of every game.</summary>
    [Range(1, 100_000_000)]
    public long? DefaultAmountCents { get; set; }

    /// <summary>The amounts a visitor can choose, in hundredths of the currency of the game; empty for those of every game.</summary>
    public IList<long> AmountsCents { get; } = [];
}
