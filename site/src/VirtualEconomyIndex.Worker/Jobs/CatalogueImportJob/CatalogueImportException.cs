namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>The snapshot cannot be imported as it is, for example because a top-level category would use a reserved slug.</summary>
public sealed class CatalogueImportException : Exception
{
    public CatalogueImportException()
    {
    }

    public CatalogueImportException(string message)
        : base(message)
    {
    }

    public CatalogueImportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
