using VirtualEconomyIndex.Domain.Calculators.Shared;

namespace VirtualEconomyIndex.Domain.Calculators.InventoryValue;

/// <summary>Values a list of holdings at reference prices.</summary>
public static class InventoryValueCalculator
{
    /// <summary>Most holdings one valuation accepts.</summary>
    public const int MaximumHoldingCount = 5_000;

    /// <summary>Number of holdings in <see cref="InventoryValuation.TopHoldings"/>.</summary>
    public const int TopHoldingCount = 10;

    /// <summary>Values the holdings; unpriced holdings are excluded from every total.</summary>
    /// <exception cref="ArgumentOutOfRangeException">More than 5,000 holdings, a quantity not above 0, or a negative price.</exception>
    public static InventoryValuation Calculate(IReadOnlyList<InventoryHolding> holdings)
    {
        ArgumentNullException.ThrowIfNull(holdings);
        if (holdings.Count > MaximumHoldingCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(holdings), holdings.Count, $"At most {MaximumHoldingCount} holdings can be valued.");
        }

        foreach (InventoryHolding holding in holdings)
        {
            Validate(holding);
        }

        List<InventoryValuedHolding> valued = holdings
            .Select(holding => new InventoryValuedHolding(
                holding,
                holding.ReferencePriceCents is { } price ? CentRounding.RoundHalfUp(holding.Quantity * price) : null,
                SevenDayChange(holding)))
            .OrderBy(entry => entry.TotalCents is null)
            .ThenByDescending(entry => entry.TotalCents)
            .ThenBy(entry => entry.Holding.Name, StringComparer.Ordinal)
            .ToList();

        List<InventoryValuedHolding> priced = valued.Where(entry => entry.TotalCents is not null).ToList();
        long totalValueCents = priced.Sum(entry => entry.TotalCents!.Value);
        decimal pricedCount = priced.Sum(entry => entry.Holding.Quantity);
        decimal itemCount = valued.Sum(entry => entry.Holding.Quantity);

        List<InventoryCategoryValue> categories = priced
            .GroupBy(entry => entry.Holding.CategoryName, StringComparer.Ordinal)
            .Select(group =>
            {
                long categoryTotal = group.Sum(entry => entry.TotalCents!.Value);
                decimal share = totalValueCents == 0 ? 0m : categoryTotal * 100m / totalValueCents;
                return new InventoryCategoryValue(group.Key, categoryTotal, share);
            })
            .OrderByDescending(category => category.TotalCents)
            .ThenBy(category => category.CategoryName, StringComparer.Ordinal)
            .ToList();

        return new InventoryValuation(
            totalValueCents,
            itemCount,
            pricedCount,
            itemCount - pricedCount,
            valued,
            priced.Take(TopHoldingCount).ToList(),
            categories,
            ChangeRatio(holdings, holding => holding.ReferencePriceCents24HoursAgo),
            ChangeRatio(holdings, holding => holding.ReferencePriceCents7DaysAgo));
    }

    private static void Validate(InventoryHolding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        if (holding.Quantity <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(holding), holding.Quantity, "A quantity must be above 0.");
        }

        if (holding.ReferencePriceCents < 0
            || holding.ReferencePriceCents24HoursAgo < 0
            || holding.ReferencePriceCents7DaysAgo < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(holding), "A reference price cannot be negative.");
        }
    }

    private static decimal? SevenDayChange(InventoryHolding holding)
    {
        if (holding.ReferencePriceCents is not { } now || holding.ReferencePriceCents7DaysAgo is not { } earlier || earlier == 0)
        {
            return null;
        }

        return (decimal)now / earlier - 1m;
    }

    private static decimal? ChangeRatio(IReadOnlyList<InventoryHolding> holdings, Func<InventoryHolding, long?> earlierPrice)
    {
        decimal valueNow = 0m;
        decimal valueEarlier = 0m;
        foreach (InventoryHolding holding in holdings)
        {
            if (holding.ReferencePriceCents is { } now && earlierPrice(holding) is { } earlier)
            {
                valueNow += holding.Quantity * now;
                valueEarlier += holding.Quantity * earlier;
            }
        }

        return valueEarlier == 0m ? null : valueNow / valueEarlier - 1m;
    }
}
