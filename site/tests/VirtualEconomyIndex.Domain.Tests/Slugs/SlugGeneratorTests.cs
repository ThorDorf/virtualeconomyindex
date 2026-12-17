using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Domain.Tests.Slugs;

public sealed class SlugGeneratorTests
{
    [Theory]
    [InlineData("AK-47 | Redline", "ak-47-redline")]
    [InlineData("★ Karambit | Doppler", "karambit-doppler")]
    [InlineData("StatTrak™ Field-Tested", "stattrak-field-tested")]
    [InlineData("Souvenir Factory New", "souvenir-factory-new")]
    [InlineData("Dreams & Nightmares Case", "dreams-and-nightmares-case")]
    [InlineData("Köln 2016", "koln-2016")]
    [InlineData("Chef d'Escadron", "chef-descadron")]
    [InlineData("Chef d’Escadron", "chef-descadron")]
    public void Generate_follows_the_slug_rules_of_data_model_section_4(string displayName, string expected)
    {
        var slug = SlugGenerator.Generate(displayName, "Item", 1);

        Assert.Equal(expected, slug.Value);
    }

    [Fact]
    public void Generate_falls_back_to_entity_type_and_identifier_when_the_name_has_no_latin_characters()
    {
        var slug = SlugGenerator.Generate("龍王", "Item", 42);

        Assert.Equal("item-42", slug.Value);
    }

    [Fact]
    public void Generate_cuts_long_names_to_at_most_80_characters_without_a_trailing_hyphen()
    {
        var displayName = string.Join(' ', Enumerable.Repeat("abcdefghij", 20));

        var slug = SlugGenerator.Generate(displayName, "Item", 1);

        Assert.True(slug.Value.Length <= 80);
        Assert.False(slug.Value.EndsWith('-'));
        Assert.Equal("abcdefghij-abcdefghij-abcdefghij-abcdefghij-abcdefghij-abcdefghij-abcdefghij", slug.Value);
    }

    [Fact]
    public void Generate_is_deterministic_for_the_same_input()
    {
        var first = SlugGenerator.Generate("AK-47 | Redline", "Item", 1);
        var second = SlugGenerator.Generate("AK-47 | Redline", "Item", 1);

        Assert.Equal(first, second);
    }

    [Fact]
    public void WithSuffix_appends_the_number()
    {
        var slug = SlugGenerator.WithSuffix(new Slug("ak-47-redline"), 2);

        Assert.Equal("ak-47-redline-2", slug.Value);
    }

    [Fact]
    public void WithSuffix_keeps_the_result_within_80_characters_on_a_hyphen_boundary()
    {
        // 80 characters: seven ten-letter words (76 characters) and a four-character word.
        var baseSlug = new Slug(string.Join('-', Enumerable.Repeat("abcdefghij", 7)) + "-abc");

        var slug = SlugGenerator.WithSuffix(baseSlug, 12);

        Assert.Equal(string.Join('-', Enumerable.Repeat("abcdefghij", 7)) + "-12", slug.Value);
        Assert.True(slug.Value.Length <= 80);
    }

    [Theory]
    [InlineData("items", true)]
    [InlineData("cases", true)]
    [InlineData("collections", true)]
    [InlineData("movers", true)]
    [InlineData("updates", true)]
    [InlineData("tools", true)]
    [InlineData("all-items", true)]
    [InlineData("rifles", false)]
    public void IsReservedTopLevelCategorySlug_matches_the_reserved_list(string value, bool expected)
    {
        Assert.Equal(expected, SlugGenerator.IsReservedTopLevelCategorySlug(new Slug(value)));
    }
}
