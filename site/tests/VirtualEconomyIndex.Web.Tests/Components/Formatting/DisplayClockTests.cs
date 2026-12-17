using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayClockTests
{
    private static readonly DateTimeOffset ProviderNow = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_fixed_value_in_the_request_items_is_returned()
    {
        var fixedNow = new DateTimeOffset(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);
        var context = new DefaultHttpContext();
        context.Items["DisplayClock.FixedUtcNow"] = fixedNow;

        Assert.Equal(fixedNow, CreateClock(context).UtcNow);
    }

    [Fact]
    public void Without_a_fixed_value_the_time_provider_is_used()
    {
        Assert.Equal(ProviderNow, CreateClock(new DefaultHttpContext()).UtcNow);
    }

    [Fact]
    public void Without_a_request_the_time_provider_is_used()
    {
        Assert.Equal(ProviderNow, CreateClock(null).UtcNow);
    }

    [Fact]
    public void The_item_key_constant_has_the_documented_value()
    {
        Assert.Equal("DisplayClock.FixedUtcNow", DisplayClock.FixedUtcNowItemKey);
    }

    private static DisplayClock CreateClock(HttpContext? context)
    {
        var timeProvider = new FakeTimeProvider(ProviderNow);
        return new DisplayClock(new HttpContextAccessor { HttpContext = context }, timeProvider);
    }
}
