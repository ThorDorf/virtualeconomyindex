using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

public sealed class ShortCodeScannerTests
{
    [Fact]
    public void A_code_is_split_on_colons_with_the_name_first()
    {
        var invocation = Assert.Single(ShortCodeScanner.Scan("The price is {{change:ak-47-redline:7d}} today."));

        Assert.Equal("change", invocation.Name);
        Assert.Equal(["ak-47-redline", "7d"], invocation.Arguments);
        Assert.False(invocation.IsBlock);
        Assert.Equal("{{change:ak-47-redline:7d}}", invocation.ToCodeText());
    }

    [Fact]
    public void A_code_without_arguments_has_an_empty_argument_list()
    {
        var invocation = Assert.Single(ShortCodeScanner.Scan("Keys cost {{key-price}}."));

        Assert.Equal("key-price", invocation.Name);
        Assert.Empty(invocation.Arguments);
    }

    [Fact]
    public void A_variant_path_stays_one_argument()
    {
        var invocation = Assert.Single(ShortCodeScanner.Scan("{{price:ak-47-redline/field-tested}} here"));

        Assert.Equal(["ak-47-redline/field-tested"], invocation.Arguments);
    }

    [Fact]
    public void A_code_alone_on_its_line_is_a_block()
    {
        var invocations = ShortCodeScanner.Scan("Intro.\n\n  {{chart:item:ak-47-redline:90-days}}  \n\nText {{key-price}}.");

        Assert.Equal(2, invocations.Count);
        Assert.True(invocations[0].IsBlock);
        Assert.False(invocations[1].IsBlock);
    }

    [Fact]
    public void A_code_alone_on_the_first_or_last_line_without_line_break_is_a_block()
    {
        Assert.True(Assert.Single(ShortCodeScanner.Scan("{{table:case-returns}}")).IsBlock);
        Assert.True(Assert.Single(ShortCodeScanner.Scan("Text\r\n{{table:case-returns}}")).IsBlock);
    }

    [Fact]
    public void Codes_become_numbered_tokens_in_order()
    {
        var replaced = ShortCodeScanner.ReplaceWithTokens("A {{key-price}} and {{count:items}}.");

        Assert.Equal("A \uE0000\uE001 and \uE0001\uE001.", replaced);
    }

    [Fact]
    public void Token_characters_typed_in_the_source_are_removed()
    {
        var replaced = ShortCodeScanner.ReplaceWithTokens("Stray \uE0005\uE001 text {{key-price}}");

        Assert.Equal("Stray 5 text \uE0000\uE001", replaced);
    }

    [Fact]
    public void A_body_without_codes_is_unchanged()
    {
        const string markdown = "Plain text with { braces } and }} stray {{ marks.";

        Assert.Empty(ShortCodeScanner.Scan(markdown));
        Assert.Equal(markdown, ShortCodeScanner.ReplaceWithTokens(markdown));
    }

    [Fact]
    public void A_single_token_is_recognised_and_mixed_text_is_not()
    {
        Assert.True(ShortCodeScanner.TryParseSingleToken(" \uE00012\uE001 ", out var index));
        Assert.Equal(12, index);
        Assert.False(ShortCodeScanner.TryParseSingleToken("a \uE0001\uE001", out _));
    }
}
