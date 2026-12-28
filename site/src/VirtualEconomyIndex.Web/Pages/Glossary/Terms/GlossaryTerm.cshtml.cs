using System.Net;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Glossary.Rarities;
using VirtualEconomyIndex.Web.Pages.Glossary.Wears;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>
/// <c>/glossary/{termSlug}/</c>: one file of <c>content/glossary/</c> in <c>_GlossaryTermLayout</c> (task WEB-042, specification
/// section 3.18). A draft or unknown term is a 404.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class GlossaryTermModel : EditorialPageModel
{
    private const string LinkModulePageType = "Glossary";
    private const string RelatedTermsModuleName = "RelatedTerms";
    private const string AppliedPagesModuleName = "AppliedPages";
    private const string ArticlesModuleName = "Articles";

    /// <summary>The title wording of a term that belongs to no single open game.</summary>
    private const string EveryGameWording = "EveryGame";


    private readonly IContentDocumentService contentDocumentService;
    private readonly IPagePatternBuilder pagePatternBuilder;
    private readonly IDefinedTermNodeBuilder definedTermNodeBuilder;
    private readonly ILinkModuleBuilder linkModuleBuilder;
    private readonly ToolCatalogue toolCatalogue;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IEditorialShowcaseBuilder showcaseBuilder;
    private readonly IGameListQuery gameListQuery;
    private readonly WearPageBuilder wearPageBuilder;
    private readonly RarityPageBuilder rarityPageBuilder;
    private readonly IStringLocalizer<GlossaryTermModel> text;

    public GlossaryTermModel(
        IContentDocumentService contentDocumentService,
        IPagePatternBuilder pagePatternBuilder,
        IDefinedTermNodeBuilder definedTermNodeBuilder,
        ILinkModuleBuilder linkModuleBuilder,
        ToolCatalogue toolCatalogue,
        IStringLocalizerFactory localizerFactory,
        IEditorialShowcaseBuilder showcaseBuilder,
        IGameListQuery gameListQuery,
        WearPageBuilder wearPageBuilder,
        RarityPageBuilder rarityPageBuilder,
        IStringLocalizer<GlossaryTermModel> text)
        : base(contentDocumentService, pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(definedTermNodeBuilder);
        ArgumentNullException.ThrowIfNull(linkModuleBuilder);
        ArgumentNullException.ThrowIfNull(toolCatalogue);
        ArgumentNullException.ThrowIfNull(localizerFactory);
        ArgumentNullException.ThrowIfNull(showcaseBuilder);
        ArgumentNullException.ThrowIfNull(gameListQuery);
        ArgumentNullException.ThrowIfNull(wearPageBuilder);
        ArgumentNullException.ThrowIfNull(rarityPageBuilder);
        ArgumentNullException.ThrowIfNull(text);

        this.contentDocumentService = contentDocumentService;
        this.pagePatternBuilder = pagePatternBuilder;
        this.definedTermNodeBuilder = definedTermNodeBuilder;
        this.linkModuleBuilder = linkModuleBuilder;
        this.toolCatalogue = toolCatalogue;
        this.localizerFactory = localizerFactory;
        this.showcaseBuilder = showcaseBuilder;
        this.gameListQuery = gameListQuery;
        this.wearPageBuilder = wearPageBuilder;
        this.rarityPageBuilder = rarityPageBuilder;
        this.text = text;
    }

    /// <summary>The body split into explanation, example and live example.</summary>
    public GlossaryBodyParts Parts { get; private set; } = null!;

    /// <summary>The page of a wear, or null for every other term.</summary>
    public WearPage? Wear { get; private set; }

    /// <summary>The page of the rarity colours, or null for every other term.</summary>
    public RarityPage? Rarity { get; private set; }

    /// <summary>The articles to read next, those that use the term first.</summary>
    public IReadOnlyList<EditorialTile> Articles { get; private set; } = [];

    /// <summary>The data of the layout, also stored in the view data under <see cref="GlossaryTermLayoutModel.ViewDataKey"/>.</summary>
    public GlossaryTermLayoutModel Layout { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string termSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(termSlug);

        var path = GlossaryPaths.Term(termSlug);
        var notFound = await LoadDocumentAsync(path, cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        this.SetPageType(WebPageTypes.Glossary);
        var frontMatter = Document.FrontMatter;
        var term = string.IsNullOrWhiteSpace(frontMatter.Term) ? frontMatter.Title : frontMatter.Term;
        var shortDefinition = string.IsNullOrWhiteSpace(frontMatter.ShortDefinition) ? frontMatter.Description : frontMatter.ShortDefinition;

        var patternValues = new Dictionary<string, string>
        {
            ["term"] = term,
            ["definition"] = FirstSentence(shortDefinition),
        };
        var games = await gameListQuery.GetAsync(cancellationToken);
        if (games.Games.FirstOrDefault(game => game.Slug == frontMatter.Game?.ToGameSlug()) is { } game)
        {
            patternValues["gameTag"] = game.ShortName;
        }
        else
        {
            patternValues["wording"] = EveryGameWording;
        }

        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.GlossaryTerm, patternValues);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.GlossaryTerm, patternValues);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbGlossary"].Value, GlossaryPaths.Hub),
            new BreadcrumbEntry(term, null),
        ];
        foreach (var node in definedTermNodeBuilder.Build(Metadata, term, shortDefinition, GlossaryPaths.Hub))
        {
            Metadata.StructuredData.Add(node);
        }

        var relatedTerms = await BuildRelatedTermsAsync(frontMatter, path, games, cancellationToken);
        var seeAlso = BuildSeeAlso(frontMatter, path);

        var trail = Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList();
        Wear = await wearPageBuilder.BuildAsync(termSlug, trail, cancellationToken);
        Rarity = await rarityPageBuilder.BuildAsync(termSlug, trail, cancellationToken);
        Parts = GlossaryBodySplitter.Split(Document.Body, frontMatter.ShortDefinition);
        Articles = await showcaseBuilder.BuildTilesAsync(await FindArticlePathsAsync(termSlug, path, isOnlyNaming: Wear is not null || Rarity is not null, cancellationToken), cancellationToken);
        if (Wear is not null)
        {
            Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(wearPageBuilder.TitleOf(Wear));
            Metadata.Description = wearPageBuilder.DescriptionOf(Wear);
            Metadata.OpenGraph.Card = new PageShareCard(term, [new PageShareCardTile(Wear.ExamplePicture)]);
            return Page();
        }

        if (Rarity is not null)
        {
            Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(rarityPageBuilder.Title);
            Metadata.Description = rarityPageBuilder.Description;
            Metadata.OpenGraph.Card = new PageShareCard(term, [.. Rarity.Steps.TakeLast(3).Select(step => new PageShareCardTile(step.Example.ImageSourceUrl))]);
            return Page();
        }

        var showcase = await showcaseBuilder.BuildAsync(Document, cancellationToken);
        Layout = new GlossaryTermLayoutModel(
            term,
            trail,
            new HtmlString(WebUtility.HtmlEncode(shortDefinition)),
            relatedTerms,
            seeAlso,
            showcase.ToStage(term, shortDefinition, trail));
        ViewData[GlossaryTermLayoutModel.ViewDataKey] = Layout;
        return Page();
    }

    /// <summary>The related terms of the front matter that are published, each with the title of its file.</summary>
    private async Task<IReadOnlyList<GlossaryLink>> BuildRelatedTermsAsync(ContentFrontMatter frontMatter, string currentPath, GameListReadModel games, CancellationToken cancellationToken)
    {
        if (frontMatter.RelatedTerms.Count == 0)
        {
            return [];
        }

        var termByPath = (await GlossaryTermList.ReadAllAsync(contentDocumentService, cancellationToken))
            .Where(summary => summary.GameSlug == frontMatter.Game?.ToGameSlug() || GameGroups.IsOpen(summary.GameSlug, games))
            .GroupBy(summary => summary.UrlPath, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var candidates = frontMatter.RelatedTerms
            .Select(GlossaryPaths.Term)
            .Where(termByPath.ContainsKey)
            .Select(termPath => new LinkCandidate(termByPath[termPath].Title, termPath, IndexState.Indexable));
        var module = linkModuleBuilder.Build(LinkModulePageType, RelatedTermsModuleName, currentPath, candidates);
        return module is null
            ? []
            : await GlossaryTermList.BuildLinksAsync(contentDocumentService, showcaseBuilder, module.Entries.Select(entry => termByPath[entry.Path]), cancellationToken);
    }

    /// <summary>The articles that name the term in <c>related-terms</c>, then the newest others unless <paramref name="isOnlyNaming"/>.</summary>
    private async Task<IReadOnlyList<string>> FindArticlePathsAsync(string termSlug, string currentPath, bool isOnlyNaming, CancellationToken cancellationToken)
    {
        var naming = new List<LinkCandidate>();
        var others = new List<LinkCandidate>();
        var games = await gameListQuery.GetAsync(cancellationToken);
        foreach (var summary in (await ArticleList.ReadAllAsync(contentDocumentService, cancellationToken)).Where(article => GameGroups.IsOpen(article.GameSlug, games)))
        {
            var article = await contentDocumentService.GetOutlineAsync(summary.UrlPath, cancellationToken);
            var isNaming = article?.FrontMatter.RelatedTerms.Contains(termSlug, StringComparer.Ordinal) == true;
            (isNaming ? naming : others).Add(new LinkCandidate(summary.Title, summary.UrlPath, IndexState.Indexable));
        }

        var module = linkModuleBuilder.Build(LinkModulePageType, ArticlesModuleName, currentPath, isOnlyNaming ? naming : naming.Concat(others));
        return module is null ? [] : [.. module.Entries.Select(entry => entry.Path)];
    }

    /// <summary>The registered tools of the front matter's <c>related-tools</c>; a tool that is not built yet is left out.</summary>
    private List<GlossaryLink> BuildSeeAlso(ContentFrontMatter frontMatter, string currentPath)
    {
        var candidates = frontMatter.RelatedTools
            .SelectMany(toolCatalogue.FindInEveryGame)
            .Where(tool => frontMatter.Game == ContentGame.All || tool.GameSlug == frontMatter.Game?.ToGameSlug())
            .DistinctBy(tool => tool.ToolSlug)
            .Select(tool => new LinkCandidate(
                localizerFactory.Create(tool.ResourceType)[tool.TitleResourceKey].Value,
                GlossaryPaths.Tool(tool.GameSlug, tool.ToolSlug),
                IndexState.Indexable));
        return ToLinks(linkModuleBuilder.Build(LinkModulePageType, AppliedPagesModuleName, currentPath, candidates));
    }

    private static List<GlossaryLink> ToLinks(LinkModule? module) =>
        module is null ? [] : module.Entries.Select(entry => new GlossaryLink(entry.Text, entry.Path)).ToList();

    /// <summary>The first sentence of the definition (playbook section 3.2, row Glossary); the pattern builder trims it to 155 characters.</summary>
    private static string FirstSentence(string definition)
    {
        var trimmed = definition.Trim();
        var end = trimmed.IndexOf(". ", StringComparison.Ordinal);
        return end < 0 ? trimmed : trimmed[..(end + 1)];
    }
}
