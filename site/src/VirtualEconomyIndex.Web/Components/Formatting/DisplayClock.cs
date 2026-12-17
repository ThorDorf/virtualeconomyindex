namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// Returns the instant stored in <c>HttpContext.Items[FixedUtcNowItemKey]</c> when present, otherwise the
/// <see cref="TimeProvider"/> time.
/// </summary>
public sealed class DisplayClock : IDisplayClock
{
    /// <summary>The <c>HttpContext.Items</c> key under which a <see cref="DateTimeOffset"/> fixes the clock.</summary>
    public const string FixedUtcNowItemKey = "DisplayClock.FixedUtcNow";

    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly TimeProvider timeProvider;

    public DisplayClock(IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        ArgumentNullException.ThrowIfNull(timeProvider);

        this.httpContextAccessor = httpContextAccessor;
        this.timeProvider = timeProvider;
    }

    public DateTimeOffset UtcNow
    {
        get
        {
            var items = httpContextAccessor.HttpContext?.Items;
            if (items is not null && items.TryGetValue(FixedUtcNowItemKey, out var fixedValue) && fixedValue is DateTimeOffset fixedUtcNow)
            {
                return fixedUtcNow.ToUniversalTime();
            }

            return timeProvider.GetUtcNow();
        }
    }
}
