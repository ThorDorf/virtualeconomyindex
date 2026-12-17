using VirtualEconomyIndex.Web.Features.HostingProbe;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

public sealed class OwnerKeyCheckTests
{
    [Theory]
    [InlineData("owner-key", "owner-key", true)]
    [InlineData("owner-key", "Owner-key", false)]
    [InlineData("owner-key", "owner-key ", false)]
    [InlineData("owner-key", "", false)]
    [InlineData("owner-key", null, false)]
    [InlineData("", "", false)]
    [InlineData(null, null, false)]
    [InlineData("", "anything", false)]
    [InlineData(null, "anything", false)]
    public void Only_the_configured_key_is_accepted(string? configuredKey, string? suppliedKey, bool expected)
    {
        Assert.Equal(expected, OwnerKeyCheck.IsAccepted(suppliedKey, configuredKey));
    }
}
