namespace VirtualEconomyIndex.Domain.Catalogue;

public class ContainerValuationDaily
{
    public int ContainerIdentifier { get; set; }

    public DateOnly ValuationDate { get; set; }

    public decimal ExpectedValue { get; set; }

    public decimal OpeningCost { get; set; }

    public decimal ReturnRatio { get; set; }

    public decimal PricedContentShare { get; set; }

    public DateTime CalculatedAtUtc { get; set; }
}
