using System.ComponentModel;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>
/// Holds a query result so that a <c>null</c> result is cached too. Read models are never changed after they are built;
/// saying so lets the cache hand out the stored object, instead of writing it as JSON once and reading that on every use.
/// </summary>
[ImmutableObject(true)]
internal sealed record CachedQueryEnvelope<T>(T? Value)
    where T : class;
