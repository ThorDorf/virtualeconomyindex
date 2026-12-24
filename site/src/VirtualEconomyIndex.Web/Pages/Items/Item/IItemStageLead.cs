namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The model of a section that knows the best sentence about its item; the item page opens with it, below the name.</summary>
public interface IItemStageLead
{
    /// <summary>The sentence, or null when there is nothing worth telling.</summary>
    string? StageLead { get; }
}
