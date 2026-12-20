namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>Reads the cookie register file of the content folder.</summary>
public interface ICookieRegisterReader
{
    /// <summary>The rows of the register, or <c>null</c> when the file is missing or cannot be read as a list of rows.</summary>
    ValueTask<IReadOnlyList<CookieRegisterEntry>?> ReadAsync(CancellationToken cancellationToken);
}
