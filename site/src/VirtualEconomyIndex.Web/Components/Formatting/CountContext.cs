namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>Where a count is shown; decides when it is printed in compact form (design document section 5.3).</summary>
public enum CountContext
{
    /// <summary>A table cell: full value up to 999,999, compact from 1,000,000.</summary>
    Table,

    /// <summary>A statistic tile: compact from 10,000.</summary>
    Tile,
}
