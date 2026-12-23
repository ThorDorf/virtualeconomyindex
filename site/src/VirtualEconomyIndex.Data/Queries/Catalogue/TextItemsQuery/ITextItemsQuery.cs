#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The items that many texts open with, for a list of texts: two statements, however many texts there are.</summary>
public interface ITextItemsQuery
{
    /// <summary>Returns those of the items that the catalogue has, in no particular order, each with its last <paramref name="historyDays"/> days.</summary>
    Task<IReadOnlyList<TextItemReadModel>> GetAsync(IReadOnlyCollection<TextItemKey> items, int historyDays, CancellationToken cancellationToken);
}
