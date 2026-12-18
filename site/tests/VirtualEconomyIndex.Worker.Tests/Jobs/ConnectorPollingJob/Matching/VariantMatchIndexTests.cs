using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Matching;

public sealed class VariantMatchIndexTests
{
    private const string StatTrakKnifeName = "\u2605 StatTrak\u2122 Karambit | Doppler (Factory New)";

    private static VariantMatchIndex CreateIndex() => new(
        [
            KeyValuePair.Create("AK-47 | Redline (Field-Tested)", 11),
            KeyValuePair.Create(StatTrakKnifeName, 12),
        ],
        [KeyValuePair.Create("listing-77", 13)]);

    [Fact]
    public void Exact_name_matches()
    {
        Assert.True(CreateIndex().TryMatch("AK-47 | Redline (Field-Tested)", null, out var variantIdentifier));
        Assert.Equal(11, variantIdentifier);
    }

    [Theory]
    [InlineData("ak-47 | redline (field-tested)")]
    [InlineData("AK-47 | Redline (Field-Tested) ")]
    [InlineData(" AK-47 | Redline (Field-Tested)")]
    public void Different_case_or_whitespace_does_not_match(string name)
    {
        Assert.False(CreateIndex().TryMatch(name, null, out var variantIdentifier));
        Assert.Equal(0, variantIdentifier);
    }

    [Fact]
    public void Star_and_trademark_names_match_byte_for_byte()
    {
        var index = CreateIndex();

        Assert.True(index.TryMatch(StatTrakKnifeName, null, out var variantIdentifier));
        Assert.Equal(12, variantIdentifier);
        Assert.False(index.TryMatch("\u2606 StatTrak\u2122 Karambit | Doppler (Factory New)", null, out _));
        Assert.False(index.TryMatch("\u2605 StatTrak Karambit | Doppler (Factory New)", null, out _));
    }

    [Fact]
    public void External_identifier_matches_when_the_name_does_not()
    {
        Assert.True(CreateIndex().TryMatch("Unknown name", "listing-77", out var variantIdentifier));
        Assert.Equal(13, variantIdentifier);
    }

    [Fact]
    public void Name_match_wins_over_external_identifier()
    {
        Assert.True(CreateIndex().TryMatch("AK-47 | Redline (Field-Tested)", "listing-77", out var variantIdentifier));
        Assert.Equal(11, variantIdentifier);
    }

    [Fact]
    public void Unknown_name_and_unknown_identifier_do_not_match()
    {
        Assert.False(CreateIndex().TryMatch("Unknown name", "LISTING-77", out _));
        Assert.False(CreateIndex().TryMatch("Unknown name", null, out _));
    }
}
