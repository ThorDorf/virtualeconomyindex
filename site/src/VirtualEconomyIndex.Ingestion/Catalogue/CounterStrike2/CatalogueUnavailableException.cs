namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>Thrown when no valid download and no last good copy exist.</summary>
public sealed class CatalogueUnavailableException : Exception
{
    public CatalogueUnavailableException()
    {
    }

    public CatalogueUnavailableException(string message)
        : base(message)
    {
    }

    public CatalogueUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
