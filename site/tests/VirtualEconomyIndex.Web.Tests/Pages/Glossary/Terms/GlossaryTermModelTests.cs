using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Glossary.Terms;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;
using static VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms.GlossaryTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

public sealed class GlossaryTermModelTests
{
    [Fact]
    public async Task An_unknown_term_is_not_found()
    {
        var model = CreateModel(new FakeDocumentService([], []));

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("no-such-term", CancellationToken.None));
    }

    [Fact]
    public async Task A_draft_term_is_not_found()
    {
        var model = CreateModel(new FakeDocumentService([Term("float-value", "Float value", ContentStatus.Draft)], []));

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("float-value", CancellationToken.None));
    }

    [Fact]
    public async Task A_term_fills_the_metadata_and_the_layout()
    {
        var definedTermNodeBuilder = new FakeDefinedTermNodeBuilder();
        var model = CreateModel(new FakeDocumentService([Term("float-value", "Float value")], []), definedTermNodeBuilder);

        var result = await model.OnGetAsync("float-value", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Float value: Meaning in CS2 Trading - Virtual Economy Index", model.Metadata.Title);
        Assert.StartsWith("A float value is a number between 0.00 and 1.00 that shows how worn a skin is.", model.Metadata.Description, StringComparison.Ordinal);
        Assert.DoesNotContain("It sets the exterior.", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Equal("/glossary/float-value/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(WebPageTypes.Glossary, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal([("Home", "/"), ("Glossary", "/glossary/"), ("Float value", null)], model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Contains(model.Metadata.StructuredData, node => node["@type"]!.GetValue<string>() == "DefinedTerm");
        Assert.Equal("/glossary/", definedTermNodeBuilder.HubPath);

        var layout = Assert.IsType<GlossaryTermLayoutModel>(model.ViewData[GlossaryTermLayoutModel.ViewDataKey]);
        Assert.Equal("Float value", layout.Term);
        Assert.Equal(ShortDefinition, layout.Definition.ToString());
        Assert.Equal(3, layout.Breadcrumb.Count);
    }

    [Theory]
    [InlineData(ContentGame.All)]
    [InlineData(ContentGame.Warframe)]
    public async Task The_title_of_a_term_without_an_open_game_names_no_game(ContentGame game)
    {
        var document = Term("spread", "Spread");
        document = document with { FrontMatter = document.FrontMatter with { Game = game } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("spread", CancellationToken.None);

        Assert.Equal("Spread: Meaning in Game Item Trading - Virtual Economy Index", model.Metadata.Title);
    }

    [Fact]
    public async Task The_definition_is_html_encoded()
    {
        var document = Term("spread", "Spread");
        document = document with { FrontMatter = document.FrontMatter with { ShortDefinition = "Ask < bid & more." } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("spread", CancellationToken.None);

        Assert.Equal("Ask &lt; bid &amp; more.", model.Layout.Definition.ToString());
    }

    [Fact]
    public async Task Related_terms_are_the_published_ones_with_their_titles_up_to_the_configured_maximum()
    {
        var document = Term("float-value", "Float value", relatedTerms: ["wear", "unpublished", "factory-new", "minimal-wear", "field-tested"]);
        var summaries = new[] { Summary("wear", "Wear (exterior)"), Summary("factory-new", "Factory New"), Summary("minimal-wear", "Minimal Wear"), Summary("field-tested", "Field-Tested") };
        var model = CreateModel(new FakeDocumentService([document], summaries, pageSize: 2));

        await model.OnGetAsync("float-value", CancellationToken.None);

        Assert.Equal(
            [new GlossaryLink("Wear (exterior)", "/glossary/wear/"), new GlossaryLink("Factory New", "/glossary/factory-new/"), new GlossaryLink("Minimal Wear", "/glossary/minimal-wear/")],
            model.Layout.RelatedTerms);
    }

    [Fact]
    public async Task A_tool_that_is_not_registered_is_not_linked()
    {
        var document = Term("float-value", "Float value");
        document = document with { FrontMatter = document.FrontMatter with { RelatedTools = ["float-ranges", "steam-fee"] } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("float-value", CancellationToken.None);

        Assert.Empty(model.Layout.SeeAlso);
    }

    [Fact]
    public async Task The_body_is_split_for_the_layout()
    {
        var model = CreateModel(new FakeDocumentService([Term("float-value", "Float value")], []));

        await model.OnGetAsync("float-value", CancellationToken.None);

        Assert.Single(model.Parts.Explanation.Segments);
        Assert.Single(model.Parts.Example.Segments);
        Assert.Null(model.Parts.LiveExample);
    }

    private static GlossaryTermModel CreateModel(FakeDocumentService service, FakeDefinedTermNodeBuilder? definedTermNodeBuilder = null)
    {
        var model = new GlossaryTermModel(
            service,
            PatternBuilder,
            definedTermNodeBuilder ?? new FakeDefinedTermNodeBuilder(),
            LinkModuleBuilder(),
            new ToolCatalogue([]),
            LocalizerFactory,
            new ArticleTestSupport.FakeShowcaseBuilder(),
            Localizer<GlossaryTermModel>(),
            new FixedGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)));
        model.PageContext = new PageContext
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }
}
