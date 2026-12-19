namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>Reads everything the full home page shows (data model section 7, row <c>HomePage</c>).</summary>
public interface IHomePageQuery
{
    /// <summary>Returns the home page data. Never <c>null</c>; sections without data are empty lists.</summary>
    Task<HomePageReadModel> GetAsync(CancellationToken cancellationToken);
}
