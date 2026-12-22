namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

#pragma warning disable CS0618 // MemoryCacheOptions.Clock is the only way to give MemoryCache a fake clock.
internal sealed class MemoryCacheClock(TimeProvider timeProvider) : Microsoft.Extensions.Internal.ISystemClock
{
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();
}
#pragma warning restore CS0618
