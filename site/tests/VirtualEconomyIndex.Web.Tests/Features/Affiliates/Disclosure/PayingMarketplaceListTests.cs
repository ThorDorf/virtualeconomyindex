using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Disclosure;

public sealed class PayingMarketplaceListTests
{
    private static IConfiguration Configuration(params (string Key, string Value)[] entries)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(entries.ToDictionary(entry => entry.Key, entry => (string?)entry.Value))
            .Build();
    }

    private static IPayingMarketplaceListProvider CreateProvider(IConfiguration configuration, params IFeaturedPartnerSource[] featuredPartnerSources)
    {
        var destinationOptions = new AffiliateDestinationOptions();
        foreach (var section in configuration.GetSection(AffiliateDestinationOptions.SectionName).GetChildren())
        {
            destinationOptions.Marketplaces[section.Key] = new AffiliateMarketplaceOptions
            {
                Slug = section["Slug"] ?? string.Empty,
                AffiliateEnabled = bool.TryParse(section["AffiliateEnabled"], out var enabled) && enabled,
            };
        }

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddSingleton(Options.Create(destinationOptions));
        foreach (var source in featuredPartnerSources)
        {
            services.AddSingleton<IFeaturedPartnerSource>(source);
        }

        services.AddSingleton<IPayingMarketplaceListProvider, PayingMarketplaceListProvider>();
        return services.BuildServiceProvider().GetRequiredService<IPayingMarketplaceListProvider>();
    }

    private sealed class FixedFeaturedPartnerSource(params string[] slugs) : IFeaturedPartnerSource
    {
        public bool IsFeaturedPartner(string marketplaceSlug) => slugs.Contains(marketplaceSlug, StringComparer.Ordinal);
    }

    [Fact]
    public void Lists_only_marketplaces_with_affiliate_enabled_ordered_by_name()
    {
        var configuration = Configuration(
            ("Marketplaces:Zeta:Name", "Zeta Market"), ("Marketplaces:Zeta:Slug", "zeta-market"), ("Marketplaces:Zeta:AffiliateEnabled", "true"),
            ("Marketplaces:Alpha:Name", "Alpha Market"), ("Marketplaces:Alpha:Slug", "alpha-market"), ("Marketplaces:Alpha:AffiliateEnabled", "true"),
            ("Marketplaces:Beta:Name", "Beta Market"), ("Marketplaces:Beta:Slug", "beta-market"), ("Marketplaces:Beta:AffiliateEnabled", "false"),
            ("Marketplaces:Gamma:Name", "Gamma Market"), ("Marketplaces:Gamma:Slug", "gamma-market"));

        var list = CreateProvider(configuration).Get();

        Assert.Equal(
            new[]
            {
                new PayingMarketplace("Alpha Market", "alpha-market", false),
                new PayingMarketplace("Zeta Market", "zeta-market", false),
            },
            list);
    }

    [Fact]
    public void Returns_an_empty_list_when_no_programme_is_enabled()
    {
        var configuration = Configuration(("Marketplaces:Beta:Name", "Beta Market"), ("Marketplaces:Beta:Slug", "beta-market"));

        Assert.Empty(CreateProvider(configuration).Get());
    }

    [Fact]
    public void Name_falls_back_to_the_connector_name_when_no_name_is_configured()
    {
        var configuration = Configuration(("Marketplaces:SampleConnector:Slug", "sample-connector"), ("Marketplaces:SampleConnector:AffiliateEnabled", "true"));

        var marketplace = Assert.Single(CreateProvider(configuration).Get());

        Assert.Equal("SampleConnector", marketplace.Name);
    }

    [Fact]
    public void Marks_a_featured_partner_only_when_a_source_reports_it()
    {
        var configuration = Configuration(
            ("Marketplaces:Alpha:Name", "Alpha Market"), ("Marketplaces:Alpha:Slug", "alpha-market"), ("Marketplaces:Alpha:AffiliateEnabled", "true"),
            ("Marketplaces:Zeta:Name", "Zeta Market"), ("Marketplaces:Zeta:Slug", "zeta-market"), ("Marketplaces:Zeta:AffiliateEnabled", "true"));

        var list = CreateProvider(configuration, new FixedFeaturedPartnerSource("zeta-market")).Get();

        Assert.Equal(list.Select(marketplace => marketplace.IsFeaturedPartner), [false, true]);
    }

    [Fact]
    public void Tag_helper_renders_an_unordered_list_with_encoded_names()
    {
        var configuration = Configuration(
            ("Marketplaces:Plain:Name", "Tom & Jerry <Market>"), ("Marketplaces:Plain:Slug", "plain"), ("Marketplaces:Plain:AffiliateEnabled", "true"));
        var helper = new PayingMarketplaceListTagHelper(CreateProvider(configuration), AffiliateDisclosureTagHelperTests.CreateLocalizer());

        var html = Render(helper);

        Assert.Equal("<ul class=\"paying-marketplace-list\"><li>Tom &amp; Jerry &lt;Market&gt;</li></ul>", html);
    }

    [Fact]
    public void Tag_helper_renders_the_empty_sentence_when_the_list_is_empty()
    {
        var helper = new PayingMarketplaceListTagHelper(CreateProvider(Configuration()), AffiliateDisclosureTagHelperTests.CreateLocalizer());

        var html = Render(helper);

        Assert.Equal("<p class=\"paying-marketplace-list-empty\">No marketplace pays us a commission at the moment.</p>", html);
    }

    private static string Render(PayingMarketplaceListTagHelper helper)
    {
        var context = new TagHelperContext(
            "paying-marketplace-list",
            new TagHelperAttributeList(),
            new Dictionary<object, object>(),
            Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(
            "paying-marketplace-list",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        helper.Process(context, output);

        return $"<{output.TagName}{string.Concat(output.Attributes.Select(attribute => $" {attribute.Name}=\"{attribute.Value}\""))}>{output.Content.GetContent()}</{output.TagName}>";
    }
}
