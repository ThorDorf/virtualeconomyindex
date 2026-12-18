using System.Security.Cryptography;
using System.Text;
using VirtualEconomyIndex.Web.Components.HeadScript;

namespace VirtualEconomyIndex.Web.Tests.Components.HeadScript;

public sealed class ThemeHeadScriptTests
{
    [Fact]
    public void The_content_is_under_400_bytes()
    {
        Assert.InRange(Encoding.UTF8.GetByteCount(ThemeHeadScript.Content), 1, 399);
    }

    [Fact]
    public void The_hash_is_the_base64_sha256_of_the_exact_content()
    {
        var expected = "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(ThemeHeadScript.Content)));

        Assert.Equal(expected, ThemeHeadScript.ContentSecurityPolicyHash);
    }

    [Theory]
    [InlineData("theme")]
    [InlineData("change-palette")]
    [InlineData("display-currency")]
    [InlineData("advertising-free")]
    public void The_content_reads_each_cookie(string cookieName)
    {
        Assert.Contains("\"" + cookieName + "\"", ThemeHeadScript.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void The_content_contains_no_address_and_no_comment()
    {
        Assert.DoesNotContain("http", ThemeHeadScript.Content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("//", ThemeHeadScript.Content, StringComparison.Ordinal);
        Assert.DoesNotContain("/*", ThemeHeadScript.Content, StringComparison.Ordinal);
    }
}
