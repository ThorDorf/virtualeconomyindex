namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The items "Surprise me" may lead to.</summary>
public interface ISurpriseItemQuery
{
    /// <summary>
    /// The slugs of the items worth opening by chance (<c>SurpriseItems</c>): those with the highest value for sale whose price line moves, with a page that is served, a picture and a current price (convention W9: a listing
    /// not older than <c>Freshness:ExpiredAfterMinutes</c>). Cached, so choosing one costs no statement. Empty when there is none.
    /// In a game without any picture an item needs none.
    /// </summary>
    Task<IReadOnlyList<string>> GetItemSlugsAsync(string gameSlug, CancellationToken cancellationToken);
}
