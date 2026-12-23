#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The named, dated figures of the statistics pages (data model section 7, row <c>Statistics</c>).</summary>
public interface IStatisticsQuery
{
    /// <summary>Every figure of a topic; <c>null</c> for a topic that <see cref="StatisticsTopics"/> does not know.</summary>
    Task<StatisticsReadModel?> GetAsync(string topicSlug, CancellationToken cancellationToken);

    /// <summary>The most expensive weapon skins, knives and gloves, one row per item with its dearest version.</summary>
    Task<IReadOnlyList<StatisticsExpensiveItemReadModel>> GetMostExpensiveSkinsAsync(int count, CancellationToken cancellationToken);
}
