namespace VirtualEconomyIndex.Domain.Catalogue;

public class ContainerRarityOdds
{
    public int ContainerIdentifier { get; set; }

    public short RarityIdentifier { get; set; }

    public decimal Probability { get; set; }

    public string SourceUrl { get; set; } = string.Empty;
}
