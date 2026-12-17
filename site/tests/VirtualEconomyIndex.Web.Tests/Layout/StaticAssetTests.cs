using System.Buffers.Binary;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>The self-hosted font and the brand files exist with the sizes the design document states (section 1.4, 2.3, 7).</summary>
public sealed class StaticAssetTests
{
    private const long FontBudgetBytes = 51_200;
    private const int PortableNetworkGraphicsHeaderLength = 24;

    private static string WebRoot() =>
        Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot");

    [Fact]
    public void Font_file_exists_and_is_within_the_font_budget()
    {
        var font = new FileInfo(Path.Combine(WebRoot(), "fonts", "inter-latin-variable.woff2"));

        Assert.True(font.Exists);
        Assert.InRange(font.Length, 1, FontBudgetBytes);
    }

    [Fact]
    public void Font_licence_text_exists()
    {
        var licence = Path.Combine(WebRoot(), "fonts", "OFL.txt");

        Assert.True(File.Exists(licence));
        Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", File.ReadAllText(licence));
    }

    [Theory]
    [InlineData("apple-touch-icon.png", 180, 180)]
    [InlineData("images/brand/icon-512.png", 512, 512)]
    [InlineData("images/brand/icon-512-maskable.png", 512, 512)]
    [InlineData("images/brand/social-default.png", 1200, 630)]
    public void Raster_file_has_the_stated_pixel_size(string relativePath, int expectedWidth, int expectedHeight)
    {
        var header = File.ReadAllBytes(Path.Combine(WebRoot(), relativePath)).AsSpan(0, PortableNetworkGraphicsHeaderLength);

        Assert.Equal(expectedWidth, BinaryPrimitives.ReadInt32BigEndian(header.Slice(16, 4)));
        Assert.Equal(expectedHeight, BinaryPrimitives.ReadInt32BigEndian(header.Slice(20, 4)));
    }

    [Fact]
    public void Logo_mark_contains_the_polyline_points()
    {
        var mark = File.ReadAllText(Path.Combine(WebRoot(), "images", "logo-mark.svg"));

        Assert.Contains("points=\"7,22 13,15 19,19 25,9\"", mark);
    }

    [Theory]
    [InlineData("favicon.svg")]
    [InlineData("images/logo-mark.svg")]
    [InlineData("images/logo-full.svg")]
    public void Vector_file_references_no_external_address(string relativePath)
    {
        var content = File.ReadAllText(Path.Combine(WebRoot(), relativePath))
            .Replace("xmlns=\"http://www.w3.org/2000/svg\"", string.Empty);

        Assert.DoesNotContain("http", content);
    }

    [Fact]
    public void Favicon_file_exists()
    {
        Assert.True(File.Exists(Path.Combine(WebRoot(), "favicon.ico")));
    }
}
