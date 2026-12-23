namespace VirtualEconomyIndex.Data.Composition.MemoryLimit;

internal sealed class ManagedHeap : IManagedHeap
{
    public long UsedBytes => GC.GetTotalMemory(forceFullCollection: false);

    // Aggressive is the only mode that returns the freed space to the operating system at once.
    public void Collect() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
}
