namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Holds a query result so that a <c>null</c> result is cached too.</summary>
internal sealed record CachedQueryEnvelope<T>(T? Value)
    where T : class;
