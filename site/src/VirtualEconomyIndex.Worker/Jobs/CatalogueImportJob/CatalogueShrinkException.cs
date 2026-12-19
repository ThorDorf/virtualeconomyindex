namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// The snapshot has more than <c>Connectors:ByMykelCatalogue:MaximumShrinkPercent</c> percent fewer skins than the
/// catalogue has weapon skin, knife and glove items. Nothing was written; the previous catalogue stays (architecture
/// section 4.2).
/// </summary>
public sealed class CatalogueShrinkException : Exception
{
    public CatalogueShrinkException()
    {
    }

    public CatalogueShrinkException(string message)
        : base(message)
    {
    }

    public CatalogueShrinkException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
