using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Domain.Tests.Site;

public sealed class IndexStateRuleTests
{
    private static IndexStateRuleInput Input(
        bool isEditorialOrStatic = false,
        bool hasEverHadPrice = true,
        bool wasReleasedBefore = true,
        bool passesDataQuality = true,
        ReleaseCohortStatus? cohortStatus = ReleaseCohortStatus.Open,
        bool isPruned = false,
        int? inboundLinkCount = 10,
        int minimumInboundLinks = 5) =>
        new(isEditorialOrStatic, hasEverHadPrice, wasReleasedBefore, passesDataQuality,
            cohortStatus, isPruned, inboundLinkCount, minimumInboundLinks);

    [Fact]
    public void Branch_1_editorial_or_static_page_is_indexable_whatever_else_holds()
    {
        var input = Input(
            isEditorialOrStatic: true,
            hasEverHadPrice: false,
            wasReleasedBefore: false,
            passesDataQuality: false,
            cohortStatus: null,
            isPruned: true,
            inboundLinkCount: 0);

        Assert.Equal(IndexState.Indexable, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_2_never_priced_and_never_released_is_hidden()
    {
        var input = Input(hasEverHadPrice: false, wasReleasedBefore: false, passesDataQuality: false, cohortStatus: null);

        Assert.Equal(IndexState.Hidden, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Released_before_and_price_lost_is_noindex_never_hidden()
    {
        var input = Input(hasEverHadPrice: false, wasReleasedBefore: true, passesDataQuality: false, cohortStatus: null);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_3_pruned_page_is_noindex_even_with_an_open_cohort()
    {
        var input = Input(isPruned: true, passesDataQuality: true, cohortStatus: ReleaseCohortStatus.Open);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_4_fewer_inbound_links_than_the_minimum_is_noindex()
    {
        var input = Input(inboundLinkCount: 4, minimumInboundLinks: 5, passesDataQuality: true, cohortStatus: ReleaseCohortStatus.Open);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Null_inbound_links_are_not_yet_checked_and_do_not_block()
    {
        var input = Input(inboundLinkCount: null, passesDataQuality: true, cohortStatus: ReleaseCohortStatus.Open);

        Assert.Equal(IndexState.Indexable, IndexStateRule.Evaluate(input));
    }

    [Theory]
    [InlineData(ReleaseCohortStatus.Open)]
    [InlineData(ReleaseCohortStatus.Closed)]
    public void Branch_5_passing_data_quality_in_an_open_or_closed_cohort_is_indexable(ReleaseCohortStatus status)
    {
        var input = Input(passesDataQuality: true, cohortStatus: status);

        Assert.Equal(IndexState.Indexable, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_6_otherwise_noindex_when_the_cohort_is_planned()
    {
        var input = Input(passesDataQuality: true, cohortStatus: ReleaseCohortStatus.Planned);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_6_otherwise_noindex_when_the_page_fails_data_quality()
    {
        var input = Input(passesDataQuality: false, cohortStatus: ReleaseCohortStatus.Open);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Branch_6_otherwise_noindex_when_there_is_no_cohort()
    {
        var input = Input(passesDataQuality: true, cohortStatus: null);

        Assert.Equal(IndexState.NoIndex, IndexStateRule.Evaluate(input));
    }

    [Fact]
    public void Null_input_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => IndexStateRule.Evaluate(null!));
    }
}
