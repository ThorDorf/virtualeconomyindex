using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.RateLimiting;

public sealed class RateLimitGateTests
{
    [Fact]
    public async Task The_gate_refuses_the_fourth_MagicLink_call_within_an_hour()
    {
        using var factory = new HostingWebApplicationFactory();
        var gate = factory.Services.GetRequiredService<IRateLimitGate>();
        var cancellationToken = CancellationToken.None;

        var results = new List<bool>();
        for (var call = 0; call < 4; call++)
        {
            results.Add(await gate.TryAcquireAsync(RateLimitingPolicyNames.MagicLink, "visitor@example.com", cancellationToken));
        }

        Assert.Equal([true, true, true, false], results);
        Assert.True(await gate.TryAcquireAsync(RateLimitingPolicyNames.MagicLink, "other@example.com", cancellationToken));
    }

    [Fact]
    public async Task An_unknown_limiter_name_is_refused()
    {
        using var factory = new HostingWebApplicationFactory();
        var gate = factory.Services.GetRequiredService<IRateLimitGate>();

        await Assert.ThrowsAsync<ArgumentException>(async () => await gate.TryAcquireAsync("Unknown", "key", CancellationToken.None));
    }
}
