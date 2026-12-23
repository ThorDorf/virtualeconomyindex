using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;

/// <summary>The <c>Pages:Tools:InventoryValue</c> configuration section (task TLS-016).</summary>
public sealed class InventoryValueOptions
{
    public const string SectionName = "Pages:Tools:InventoryValue";

    /// <summary>The switch of the whole tool. While it is false the page answers 404 and nothing links to it.</summary>
    public const string EnabledKey = "Features:InventoryValue";

    /// <summary>Seconds after which the waiting page asks again while another inventory is being read.</summary>
    [Range(1, 60)]
    public int WaitingSeconds { get; set; } = 5;

    /// <summary>Item cards above the table.</summary>
    [Range(1, 24)]
    public int TopItemCount { get; set; } = 8;

    /// <summary>The largest number of table rows; the holdings worth least are left out and the page says so.</summary>
    [Range(1, 1000)]
    public int MaximumTableRows { get; set; } = 200;
}
