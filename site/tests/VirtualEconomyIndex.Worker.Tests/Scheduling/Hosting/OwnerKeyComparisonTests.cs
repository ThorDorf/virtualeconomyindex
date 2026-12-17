using VirtualEconomyIndex.Worker.Scheduling.Hosting;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

public sealed class OwnerKeyComparisonTests
{
    [Theory]
    [InlineData("owner-key", "owner-key", true)]
    [InlineData("owner-kex", "owner-key", false)]
    [InlineData("owner-key", "", false)]
    [InlineData("owner-key", null, false)]
    [InlineData("", "", false)]
    [InlineData(null, "owner-key", false)]
    public void Only_the_configured_key_is_accepted(string? suppliedKey, string? configuredKey, bool expected)
    {
        Assert.Equal(expected, OwnerKeyComparison.IsAccepted(suppliedKey, configuredKey));
    }
}
