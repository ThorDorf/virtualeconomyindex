using System.IO.Compression;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

public sealed class ValidationScriptTests
{
    private static string ReadScript() => File.ReadAllText(Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot", "scripts", "validation.js"));

    [Theory]
    [InlineData("document.cookie")]
    [InlineData("localStorage")]
    [InlineData("sessionStorage")]
    [InlineData("indexedDB")]
    public void The_script_never_writes_a_cookie_or_uses_browser_storage(string forbidden) =>
        Assert.DoesNotContain(forbidden, ReadScript(), StringComparison.Ordinal);

    [Fact]
    public void The_script_is_under_2_KB_compressed()
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(System.Text.Encoding.UTF8.GetBytes(ReadScript()));
        }

        Assert.True(buffer.Length < 2048, $"{buffer.Length} bytes");
    }

    [Fact]
    public void The_script_reads_the_documented_attributes_and_the_arrival_parameter()
    {
        var script = ReadScript();

        foreach (var expected in new[] { "validationExperiment", "validationArms", "validation-arrival", "utm_source", "utm_campaign", "sendBeacon", "exposure" })
        {
            Assert.Contains(expected, script, StringComparison.Ordinal);
        }
    }
}
