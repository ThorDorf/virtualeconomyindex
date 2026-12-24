using VirtualEconomyIndex.Domain.Calculators.Shared;

namespace VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;

/// <summary>
/// The arithmetic of "What if you had bought it?" (task TLS-021): amount × later price ÷ price on the day of the purchase.
/// No fee is included; the page says so.
/// </summary>
public static class WhatIfPurchaseCalculator
{
    public static WhatIfPurchaseResult Calculate(long amountCents, decimal purchasePrice, decimal laterPrice)
    {
        if (!MoneyAmountParser.IsInRange(amountCents))
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), amountCents, "The amount is outside the range of the tools.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(purchasePrice);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(laterPrice);

        var worthCents = CentRounding.RoundHalfUp(amountCents * laterPrice / purchasePrice);
        return new WhatIfPurchaseResult(
            amountCents / 100m / purchasePrice,
            worthCents,
            worthCents - amountCents,
            (laterPrice - purchasePrice) * 100m / purchasePrice);
    }
}
