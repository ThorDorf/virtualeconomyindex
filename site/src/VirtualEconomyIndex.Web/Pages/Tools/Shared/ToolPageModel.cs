using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>
/// The base of every tool page. A derived class carries <c>[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]</c>,
/// binds its query string names as <c>string?</c> properties, parses them with <see cref="ToolInputReader"/> and reports a
/// bad value with <see cref="AddFieldError"/>, so a bad value never produces status 400.
/// </summary>
public abstract class ToolPageModel(ToolPageContext context) : PublicPageModel
{
    /// <summary>The value of the layout's page type, by which the advertising slots of tools are chosen.</summary>
    public const string PageType = "Tool";

    private readonly Dictionary<string, string> fieldErrors = new(StringComparer.Ordinal);
    private IStringLocalizer? toolLocalizer;
    private GameListEntryReadModel? game;

    [BindProperty(SupportsGet = true)]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The literal slug of the tool, the same as <see cref="IToolDescriptor.ToolSlug"/>.</summary>
    public abstract string ToolSlug { get; }

    /// <summary>The descriptor of this tool; set by <see cref="PrepareToolPageAsync"/>.</summary>
    public IToolDescriptor? Descriptor { get; private set; }

    public bool HasFieldErrors => fieldErrors.Count > 0;

    public IReadOnlyDictionary<string, string> FieldErrors => fieldErrors;

    protected ToolPageContext Context { get; } = context;

    /// <summary>The game of the page, once <see cref="PrepareToolPageAsync"/> found it.</summary>
    protected short GameIdentifier => game!.GameIdentifier;

    /// <summary>
    /// Returns <c>NotFound</c> for an unknown game or tool. Otherwise fills <see cref="PublicPageModel.Metadata"/> (the bare
    /// canonical path, indexable, breadcrumb, cache tag <c>prices:{gameIdentifier}</c>) and returns <see langword="null"/>.
    /// The game list is read through a cached query that the route constraint has already loaded.
    /// </summary>
    protected async Task<IActionResult?> PrepareToolPageAsync(CancellationToken cancellationToken)
    {
        var descriptor = Context.Catalogue.Find(GameSlug, ToolSlug);
        if (descriptor is null)
        {
            return NotFound();
        }

        var games = await Context.GameListQuery.GetAsync(cancellationToken);
        game = games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, GameSlug, StringComparison.Ordinal));
        if (game is null)
        {
            return NotFound();
        }

        Descriptor = descriptor;
        toolLocalizer = Context.LocalizerFactory.Create(descriptor.ResourceType);

        Metadata.CanonicalPath = $"/{GameSlug}/tools/{ToolSlug}/";
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(CacheTags.Prices(game.GameIdentifier));
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(Context.SharedLocalizer["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, $"/{GameSlug}/"),
            new BreadcrumbEntry(Context.SharedLocalizer["BreadcrumbTools"].Value, Context.Catalogue.GetTools(GameSlug).Count > 1 ? ToolsDiscoveryPaths.HubPath(GameSlug) : ToolsDiscoveryPaths.OverviewPath),
            new BreadcrumbEntry(toolLocalizer[descriptor.TitleResourceKey].Value, null),
        ];
        var cards = await Context.Cards.GetAsync(GameSlug, exceptToolSlug: null, cancellationToken);
        var own = cards.FirstOrDefault(card => card.Url == Metadata.CanonicalPath);
        OtherTools = [.. cards.Where(card => card != own).Select(card => card with { Summary = string.Empty })];
        Metadata.OpenGraph.Card = new PageShareCard(toolLocalizer["Heading"].Value, [new PageShareCardTile(own?.ImageKey)]);
        return null;
    }

    /// <summary>
    /// Sets what the head and the layout need after <see cref="PrepareToolPageAsync"/>: title and description (keys
    /// <c>Title</c> and <c>Description</c> of the tool's resource file, with the name of the game and its short name), the current game and the update time:
    /// the change date of the tool, or <paramref name="dataUpdatedAtUtc"/> when the prices of the page are newer. A later call replaces an earlier one.
    /// </summary>
    protected void DescribePage(DateTime? dataUpdatedAtUtc = null)
    {
        Metadata.Title = toolLocalizer!["Title", game!.Name, game.ShortName].Value;
        Metadata.Description = toolLocalizer["Description", game.Name, game.ShortName].Value;
        var changedAtUtc = Descriptor!.LastModifiedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        Metadata.ContentModifiedAtUtc = dataUpdatedAtUtc > changedAtUtc ? dataUpdatedAtUtc : changedAtUtc;
        Metadata.StructuredData.Clear();
        Metadata.StructuredData.Add(Context.WebPageNodeBuilder.Build(Metadata, description: Metadata.Description));
        ViewData[LayoutViewDataKeys.Title] = Metadata.Title;
        ViewData[LayoutViewDataKeys.CurrentGameSlug] = GameSlug;
        ViewData[LayoutViewDataKeys.PageType] = PageType;
    }

    /// <summary>The cards of the other tools of the game; set by <see cref="PrepareToolPageAsync"/>.</summary>
    public IReadOnlyList<ToolCard> OtherTools { get; private set; } = [];

    /// <summary>The marketplaces that sell the item of the tool, or null.</summary>
    protected ToolShops? Shops { get; set; }

    /// <summary>Fills <see cref="Shops"/> with the cheapest marketplaces of a version of an item.</summary>
    protected async Task FindShopsAsync(ItemPageReadModel item, ItemPageVariantReadModel? variant, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        Shops = variant is null
            ? null
            : await Context.Shops.FindAsync(GameSlug, item.Item.Slug, variant.Identifier, variant.Slug, variant.ReferencePrice?.Amount, cancellationToken);
    }

    /// <summary>What the tool layout prints around the tool: the heading, the trail, the marketplaces and the other tools.</summary>
    /// <param name="tint">The colour of the ground, usually that of the item on it; null for the colour of the tool.</param>
    /// <param name="answer">The answer, or null when a value is wrong.</param>
    public ToolFrame BuildFrame(int? tint, ToolAnswer? answer) => new(
        toolLocalizer!["Heading"].Value,
        Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList(),
        tint ?? Descriptor!.Tint,
        answer,
        OtherTools,
        Shops);

    /// <summary>Forgets every recorded message, before a page tries its next example.</summary>
    protected void ForgetFieldErrors()
    {
        fieldErrors.Clear();
        ModelState.Clear();
    }

    /// <summary>A text of the tool's own resource file.</summary>
    protected string Localise(string resourceKey, params object[] arguments) => toolLocalizer![resourceKey, arguments].Value;

    /// <summary>
    /// Records a message beside the input <paramref name="fieldName"/>. The text is read from the resource file of the tool
    /// (and from <c>ToolShared.resx</c> when the tool's file has no such key).
    /// </summary>
    protected void AddFieldError(string fieldName, string resourceKey, params object[] arguments)
    {
        ArgumentException.ThrowIfNullOrEmpty(fieldName);
        ArgumentException.ThrowIfNullOrEmpty(resourceKey);

        var message = toolLocalizer?[resourceKey];
        if (message is null || message.ResourceNotFound)
        {
            message = Context.SharedLocalizer[resourceKey];
        }

        var text = arguments.Length == 0 ? message.Value : string.Format(CultureInfo.InvariantCulture, message.Value, arguments);
        fieldErrors[fieldName] = text;

        // The form components read the message and the entered text from the model state.
        ModelState.AddModelError(fieldName, text);
    }
}
