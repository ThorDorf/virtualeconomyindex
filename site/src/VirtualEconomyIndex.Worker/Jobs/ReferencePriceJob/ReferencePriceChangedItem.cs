namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>An item with at least one variant whose price changed in a run, and its game.</summary>
public sealed record ReferencePriceChangedItem(int ItemIdentifier, short GameIdentifier);
