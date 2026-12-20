using VirtualEconomyIndex.Web.Components.Skeleton;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Skeleton;

/// <summary>Markup of the skeleton style guide cases (convention C6 of the DES task file).</summary>
public sealed class SkeletonMarkupTests
{
    private static readonly string[] ShapeCaseNames =
    [
        "skeleton--text",
        "skeleton--tile",
        "skeleton--row",
        "skeleton--chart",
        "skeleton--image",
    ];

    private static readonly string[] AllCaseNames =
    [
        "skeleton--text",
        "skeleton--tile",
        "skeleton--row",
        "skeleton--chart",
        "skeleton--image",
        "skeleton--three-rows",
    ];

    [Theory]
    [MemberData(nameof(ShapeCaseData))]
    public async Task Each_shape_case_renders_one_block_with_its_shape_modifier(string caseName, string modifier)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "skeleton");

        var block = Assert.Single(document.Case(caseName).QuerySelectorAll("span.skeleton"));
        Assert.True(block.ClassList.Contains($"skeleton--{modifier}"));
    }

    [Fact]
    public async Task Every_block_in_every_case_is_hidden_from_assistive_technology()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "skeleton");

        foreach (var caseName in AllCaseNames)
        {
            var blocks = document.Case(caseName).QuerySelectorAll(".skeleton");
            Assert.NotEmpty(blocks);
            foreach (var block in blocks)
            {
                Assert.Equal("true", block.GetAttribute("aria-hidden"));
            }
        }
    }

    [Fact]
    public async Task The_three_rows_case_renders_three_row_blocks()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "skeleton");

        var blocks = document.Case("skeleton--three-rows").QuerySelectorAll("span.skeleton.skeleton--row");

        Assert.Equal(3, blocks.Length);
    }

    [Fact]
    public async Task No_block_carries_text_or_a_busy_attribute()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "skeleton");

        foreach (var caseName in AllCaseNames)
        {
            var stage = document.Case(caseName);
            Assert.True(string.IsNullOrWhiteSpace(stage.TextContent));
            Assert.Empty(stage.QuerySelectorAll("[aria-busy]"));
        }
    }

    [Fact]
    public void A_count_below_one_is_refused()
    {
        var component = new SkeletonViewComponent();

        Assert.Throws<ArgumentOutOfRangeException>(() => component.Invoke(SkeletonShape.Row, 0));
    }

    public static TheoryData<string, string> ShapeCaseData()
    {
        var data = new TheoryData<string, string>();
        foreach (var caseName in ShapeCaseNames)
        {
            data.Add(caseName, caseName["skeleton--".Length..]);
        }

        return data;
    }
}
