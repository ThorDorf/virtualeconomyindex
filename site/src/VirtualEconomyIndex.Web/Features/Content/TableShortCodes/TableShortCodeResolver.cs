using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:key:arguments}}</c>: hands the code to the registered <see cref="ITableShortCodeSource"/> with that key.</summary>
public sealed class TableShortCodeResolver(IEnumerable<ITableShortCodeSource> sources) : IShortCodeResolver
{
    internal const string CodeName = "table";
    private const string PartialPath = "~/Pages/EditorialBlocks/Tables/_TableBlock.cshtml";

    public bool CanResolve(ShortCodeInvocation invocation) => Find(invocation) is not null;

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var source = Find(invocation);
        var table = source is null ? null : await source.BuildAsync([.. invocation.Arguments.Skip(1)], context, cancellationToken);
        return table is null || table.Rows.Count == 0 ? null : new BlockShortCodeResult(PartialPath, table);
    }

    /// <summary>True for a <c>table</c> code with this key.</summary>
    internal static bool IsTable(ShortCodeInvocation invocation, string key)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, CodeName, StringComparison.Ordinal)
            && invocation.Arguments.Count > 0
            && string.Equals(invocation.Arguments[0], key, StringComparison.Ordinal);
    }

    private ITableShortCodeSource? Find(ShortCodeInvocation invocation) => sources.FirstOrDefault(source => IsTable(invocation, source.Key));
}
