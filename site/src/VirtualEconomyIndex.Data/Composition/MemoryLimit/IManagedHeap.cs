namespace VirtualEconomyIndex.Data.Composition.MemoryLimit;

/// <summary>The memory .NET manages for this program.</summary>
public interface IManagedHeap
{
    long UsedBytes { get; }

    /// <summary>Frees everything that is no longer used and gives the space back to the server.</summary>
    void Collect();
}
