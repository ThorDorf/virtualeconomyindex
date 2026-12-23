using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Glossary.Terms;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms.GlossaryTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

public sealed class GlossaryHubModelTests
{
    [Fact]
    public async Task The_hub_groups_every_term_by_first_letter_across_all_list_pages()
    {
        var service = new FakeDocumentService([], [Summary("spread", "Spread"), Summary("float-value", "Float value"), Summary("souvenir", "Souvenir")], pageSize: 2);
        var model = CreateModel(service);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(["F", "S"], model.Groups.Select(group => group.Letter));
        Assert.Equal(["Souvenir", "Spread"], model.Groups[1].Terms.Select(term => term.Title));
        Assert.Equal(3, service.ListCalls);
    }

    [Fact]
    public async Task The_hub_leaves_out_the_terms_of_a_game_that_is_not_open()
    {
        var model = CreateModel(new FakeDocumentService([], [
            Summary("wear", "Wear") with { GameSlug = "cs2" },
            Summary("ducat", "Ducat") with { GameSlug = "warframe" },
            Summary("spread", "Spread") with { GameSlug = null },
        ]));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["Spread", "Wear"], model.Groups.SelectMany(group => group.Terms).Select(term => term.Title));
    }

    [Fact]
    public async Task The_hub_fills_the_metadata()
    {
        var model = CreateModel(new FakeDocumentService([], [Summary("spread", "Spread", new DateOnly(2027, 1, 5))]));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("Glossary of Game Item Trading - Virtual Economy Index", model.Metadata.Title);
        Assert.Equal("/glossary/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(WebPageTypes.EditorialHub, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal(new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc), model.Metadata.ContentModifiedAtUtc);
        Assert.Equal([("Home", "/"), ("Glossary", null)], model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
    }

    [Fact]
    public async Task An_empty_glossary_has_no_groups()
    {
        var model = CreateModel(new FakeDocumentService([], []));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Empty(model.Groups);
    }

    [Fact]
    public async Task The_footer_entry_is_glossary_under_learn()
    {
        var entry = Assert.Single(await new GlossaryNavigationEntryProvider().GetEntriesAsync(CancellationToken.None));

        Assert.Equal(NavigationArea.Footer, entry.Area);
        Assert.Equal("/glossary/", entry.Path);
        Assert.Equal("/learn/", entry.ParentPath);
        Assert.Equal("Glossary", Localizer<GlossaryNavigationEntryProvider>()[entry.LabelResourceKey].Value);
    }

    [Fact]
    public async Task The_sitemap_lists_the_hub_only_when_a_term_is_published()
    {
        Assert.Empty(await ReadSitemapAsync(new FakeDocumentService([], [])));
        Assert.Equal(
            [new SitemapUrl("/glossary/", new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc))],
            await ReadSitemapAsync(new FakeDocumentService([], [Summary("spread", "Spread", new DateOnly(2027, 1, 5))])));
    }

    private static async Task<List<SitemapUrl>> ReadSitemapAsync(FakeDocumentService service)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in new GlossarySitemapPathSource(service, NullLogger<GlossarySitemapPathSource>.Instance).GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }

    private static GlossaryHubModel CreateModel(FakeDocumentService service)
    {
        var model = new GlossaryHubModel(service, PatternBuilder, new FakeWebPageNodeBuilder(), new FixedGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)), Localizer<GlossaryHubModel>());
        model.PageContext = new PageContext
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }
}
