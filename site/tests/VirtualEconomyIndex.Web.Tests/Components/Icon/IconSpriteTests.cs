using System.Text.RegularExpressions;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Components.Icon;

public sealed partial class IconSpriteTests
{
    private const int SpriteSizeLimitBytes = 20480;

    [Fact]
    public void Every_icon_name_has_a_symbol_in_the_sprite_and_every_symbol_has_a_name()
    {
        var symbolIdentifiers = SymbolIdentifiers().ToHashSet(StringComparer.Ordinal);

        Assert.Equal(IconNames.All.OrderBy(name => name, StringComparer.Ordinal),
            symbolIdentifiers.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void The_sprite_holds_exactly_the_thirty_nine_symbols_of_the_design_document()
    {
        Assert.Equal(39, IconNames.All.Count);
        Assert.Equal(39, SymbolIdentifiers().Count());
    }

    [Fact]
    public void The_sprite_is_under_the_size_limit()
    {
        var length = new FileInfo(SpritePath()).Length;

        Assert.True(length < SpriteSizeLimitBytes, $"icons.svg is {length} bytes; the limit is {SpriteSizeLimitBytes}.");
    }

    [Fact]
    public void The_sprite_contains_no_script_and_no_external_reference()
    {
        var text = File.ReadAllText(SpritePath());

        Assert.DoesNotMatch("(?i)<script", text);
        Assert.DoesNotMatch("(?i)(href|src)\\s*=\\s*\"(https?:)?//", text);
        Assert.DoesNotMatch("(?i)xlink:href", text);
    }

    private static string SpritePath() =>
        Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot", "images", "icons.svg");

    private static IEnumerable<string> SymbolIdentifiers() =>
        SymbolPattern().Matches(File.ReadAllText(SpritePath())).Select(match => match.Groups[1].Value);

    [GeneratedRegex("<symbol id=\"([^\"]+)\"")]
    private static partial Regex SymbolPattern();
}
