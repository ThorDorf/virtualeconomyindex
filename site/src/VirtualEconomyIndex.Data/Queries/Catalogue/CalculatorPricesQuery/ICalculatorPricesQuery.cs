namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Current prices and fee settings for a list of variants (data model section 7, row <c>CalculatorPrices</c>).</summary>
public interface ICalculatorPricesQuery
{
    /// <summary>Returns <c>null</c> for an unknown game.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The request holds more than <see cref="CalculatorPricesRequest.MaximumEntries"/> identifiers and names together.</exception>
    Task<CalculatorPricesReadModel?> GetAsync(CalculatorPricesRequest request, CancellationToken cancellationToken);
}
