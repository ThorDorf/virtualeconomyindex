using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;
using VirtualEconomyIndex.Web.Hosting;
using DisclosureResource = VirtualEconomyIndex.Web.Features.Affiliates.Disclosure.Disclosure;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Disclosure;

public sealed class AffiliateDisclosureTagHelperTests
{
    /// <summary>Plan section 5.3, first quoted paragraph, without the bracketed link label.</summary>
    internal const string PlanSentence =
        "Prices are sorted from lowest to highest. Links marked \"Affiliate\" may earn us a commission at no cost to you. Commissions never change the order of this table.";

    [Fact]
    public void The_sentence_equals_plan_section_5_3_exactly()
    {
        var localizer = CreateLocalizer();

        Assert.Equal(PlanSentence, localizer["TableDisclosure"].Value);
    }

    [Fact]
    public async Task Writes_a_paragraph_with_the_sentence_and_a_link_to_the_legal_page()
    {
        var html = await RenderAsync();

        Assert.Equal(
            "<p class=\"affiliate-disclosure\">Prices are sorted from lowest to highest. Links marked &quot;Affiliate&quot; may earn us a commission at no cost to you. Commissions never change the order of this table. <a href=\"/legal/affiliate-disclosure/\">How we make money</a></p>",
            html);
    }

    private static async Task<string> RenderAsync()
    {
        var helper = new AffiliateDisclosureTagHelper(CreateLocalizer());
        var context = new TagHelperContext(
            "affiliate-disclosure",
            new TagHelperAttributeList(),
            new Dictionary<object, object>(),
            Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(
            "affiliate-disclosure",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        helper.Process(context, output);

        return $"<{output.TagName}{string.Concat(output.Attributes.Select(attribute => $" {attribute.Name}=\"{attribute.Value}\""))}>{output.Content.GetContent()}</{output.TagName}>";
    }

    internal static IStringLocalizer<DisclosureResource> CreateLocalizer()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath);
        return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<DisclosureResource>>();
    }
}
