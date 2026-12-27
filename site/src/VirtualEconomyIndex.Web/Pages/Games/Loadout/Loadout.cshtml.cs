using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>The loadout of one budget in the list below the stage.</summary>
public sealed record LoadoutRow(int Budget, IReadOnlyList<LoadoutPicture> Pictures);

/// <summary>
/// <c>/cs2/loadouts/{colour}/</c>: a knife, gloves and five weapons of one colour within a budget. The budget and the skins a visitor
/// swapped stand in the query, so that an address shows the same loadout to a friend.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class LoadoutModel(
    LoadoutReader reader,
    IGameListQuery gameListQuery,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IItemImageUrlProvider images,
    IOptions<LoadoutOptions> options,
    IStringLocalizer<LoadoutModel> text) : PublicPageModel
{
    private const int ShareCardTileCount = 4;
    private const string BudgetFormat = "$#,##0";

    public IStringLocalizer<LoadoutModel> Text => text;

    public LoadoutOptions Settings => options.Value;

    public string Colour { get; private set; } = string.Empty;

    public int Budget { get; private set; }

    /// <summary>The loadout, in the order of the slots; empty while there are no prices.</summary>
    public IReadOnlyList<LoadoutPicture> Pictures { get; private set; } = [];

    public IReadOnlyList<LoadoutRow> Rows { get; private set; } = [];

    /// <summary>The slots whose skin the address names.</summary>
    public IReadOnlyDictionary<string, string> Kept { get; private set; } = new Dictionary<string, string>();

    public int BudgetPosition => Settings.Budgets.IndexOf(Budget);

    public async Task<IActionResult> OnGetAsync(string gameSlug, string? colour, int? budget, CancellationToken cancellationToken)
    {
        if (gameSlug != Settings.GameSlug || (await gameListQuery.GetAsync(cancellationToken)).Games.FirstOrDefault(candidate => candidate.Slug == gameSlug) is not { } game)
        {
            return NotFound();
        }

        if (colour is null)
        {
            return RedirectPermanent(LoadoutPaths.Of(gameSlug, Settings.DefaultColour));
        }

        if (!Settings.Colours.Contains(colour))
        {
            return NotFound();
        }

        Colour = colour;
        Budget = budget is { } wanted ? Settings.Budgets.MinBy(stop => Math.Abs((long)stop - wanted)) : Settings.DefaultBudget;
        Kept = KeptOf(Request.Query, Settings);
        var sets = await reader.GetAsync(cancellationToken);
        if (sets is not null)
        {
            // Prices move: a swapped skin that no longer fits gives way.
            var kept = Kept.Count > 0 ? LoadoutChooser.Choose(sets.Offers, colour, Budget, Kept, Settings) : null;
            Kept = kept is null ? new Dictionary<string, string>() : Kept;
            Pictures = kept is null ? PicturesOf(sets, Budget) : [.. kept.OfType<LoadoutOffer>().Select(PictureOf)];
            Rows = [.. Settings.ListedBudgets.Select(listed => new LoadoutRow(listed, PicturesOf(sets, listed)))];
            Metadata.OpenGraph.Card = new PageShareCard(
                text["Name", ColourName(colour)].Value,
                sets.Picks[colour][Settings.Budgets.IndexOf(Settings.DefaultBudget)]
                    .OfType<int>()
                    .Select(position => sets.Offers[position])
                    .OrderByDescending(offer => offer.Skin.Matches[colour])
                    .ThenByDescending(offer => offer.Cents)
                    .Take(ShareCardTileCount)
                    .Select(offer => formatter.Priced(offer.ImageSourceUrl, offer.Price)));
        }

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, game.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(TitleOf(colour));
        Metadata.Description = text["PageDescription", ColourName(colour).ToLowerInvariant()].Value;
        Metadata.CanonicalPath = LoadoutPaths.Of(gameSlug, colour);
        Metadata.IndexState = sets is null || Request.Query.Count > 0 ? IndexState.NoIndex : IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, GameHubPaths.Hub(gameSlug)),
            new BreadcrumbEntry(text["Name", ColourName(colour)].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }

    public string ColourName(string colour) => text["Colour." + colour].Value;

    public string TitleOf(string colour) => text["PageTitle", ColourName(colour)].Value;

    /// <summary>A whole budget, such as $1,250.</summary>
    public static string BudgetText(int budget) => budget.ToString(BudgetFormat, CultureInfo.InvariantCulture);

    public string TotalOf(IReadOnlyList<LoadoutPicture> pictures) => formatter.FormatPrice(pictures.Sum(picture => picture.Cents) / 100m);

    /// <summary>The skins that the query keeps, by slot.</summary>
    internal static Dictionary<string, string> KeptOf(IQueryCollection query, LoadoutOptions settings) => settings.Slots
        .Select(slot => (slot.Key, Slug: query[slot.Key].ToString()))
        .Where(kept => kept.Slug.Length > 0)
        .ToDictionary(kept => kept.Key, kept => kept.Slug, StringComparer.Ordinal);

    private IReadOnlyList<LoadoutPicture> PicturesOf(LoadoutSets sets, int budget) =>
        [.. sets.Picks[Colour][Settings.Budgets.IndexOf(budget)].OfType<int>().Select(position => PictureOf(sets.Offers[position]))];

    private LoadoutPicture PictureOf(LoadoutOffer offer) => LoadoutPicture.Of(offer, formatter, images);
}
