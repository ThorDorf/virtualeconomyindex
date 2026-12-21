using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>The links of one page that start with the same letter, under one heading.</summary>
/// <param name="Letter">The upper-case first letter, or <see cref="OtherLetter"/> for names that start with no letter.</param>
/// <param name="Items">The links, in the order of the read model.</param>
public sealed record AllItemsLetterGroup(string Letter, IReadOnlyList<AllItemsPageItemReadModel> Items)
{
    /// <summary>The heading's identifier (<c>letter-a</c>; <c>letter-other</c> for <see cref="OtherLetter"/>).</summary>
    public string AnchorIdentifier => Letter == OtherLetter ? "letter-other" : "letter-" + Letter.ToLowerInvariant();

    /// <summary>The heading text of names that start with no letter.</summary>
    public const string OtherLetter = "#";
}
