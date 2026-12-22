using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>One <c>{{table:key}}</c> code. A new table is added by registering one class (WEB-048).</summary>
public interface ITableShortCodeSource
{
    /// <summary>The first argument of the code.</summary>
    string Key { get; }

    /// <summary>Builds the table from the arguments after the key; <c>null</c> when an argument is wrong or there is no row, which leaves the block out.</summary>
    ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken);
}
