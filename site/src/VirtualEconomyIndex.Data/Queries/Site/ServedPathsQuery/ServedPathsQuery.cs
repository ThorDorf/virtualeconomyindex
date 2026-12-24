using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

internal sealed class ServedPathsQuery(VirtualEconomyIndexDbContext context) : IServedPathsQuery
{
    private const int PathsPerRow = 1000;

    /// <summary>With many games these are tens of thousands of paths, and receiving rows is what takes the time: the database sends a thousand paths in a row.</summary>
    public async Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken)
    {
        var hidden = nameof(IndexState.Hidden);
        var rows = await context.Database
            .SqlQuery<string>($"""
                SELECT CAST(JSON_ARRAYAGG(url_path) AS CHAR) AS Value
                FROM page_index_states
                WHERE state <> {hidden}
                    AND page_type IN ({nameof(PageType.Item)}, {nameof(PageType.Container)}, {nameof(PageType.Collection)}, {nameof(PageType.Index)})
                GROUP BY FLOOR(identifier / {PathsPerRow})
                """)
            .ToListAsync(cancellationToken);
        return [.. rows.SelectMany(row => JsonSerializer.Deserialize<string[]>(row)!)];
    }
}
