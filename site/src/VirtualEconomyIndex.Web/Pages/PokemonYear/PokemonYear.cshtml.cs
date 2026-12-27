using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.TradingCardSets;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>
/// <c>/pokemon/pokemon-of-the-year-2026/</c>: which Pokémon's cards rose most in 2026, and where any other one stands
/// (<c>?pokemon=charizard</c>).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class PokemonYearModel(
    PokemonYearRanking ranking,
    IPagePatternBuilder pagePatternBuilder,
    IItemPictureColour pictureColour,
    IItemImageUrlProvider imageUrls,
    IDisplayFormatter formatter,
    IOptions<TradingCardSetOptions> cardOptions,
    IStringLocalizer<PokemonYearModel> text) : PublicPageModel
{
    public const string Path = "/pokemon/pokemon-of-the-year-2026/";
    public const string PokemonParameter = "pokemon";
    private const string GameSlug = "pokemon";
    private const int TopCount = 14;
    private const int BottomCount = 7;

    /// <summary>The picture size for a browser that does not choose one itself.</summary>
    private const int PictureSize = 256;

    /// <summary>The favourites people look for first.</summary>
    private static readonly string[] Favourites = ["charizard", "pikachu", "eevee", "mewtwo", "gengar", "umbreon", "snorlax"];

    public static DateTime CountedAtUtc { get; } = new(2026, 12, 23, 20, 0, 0, DateTimeKind.Utc);

    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<PokemonYearRow> Rows { get; private set; } = [];

    /// <summary>Every name, for the suggestions of the search field.</summary>
    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>What the visitor typed when no Pokémon matches it.</summary>
    public string? Unknown { get; private set; }

    /// <summary>The Pokémon on the stage.</summary>
    public string ShownName { get; private set; } = string.Empty;

    public IStringLocalizer<PokemonYearModel> Text => text;

    public IActionResult OnGet([FromQuery(Name = PokemonParameter)] string? pokemon)
    {
        var entries = ranking.Entries;
        var chosen = ranking.Find(pokemon);
        Unknown = chosen is null && !string.IsNullOrWhiteSpace(pokemon) ? pokemon.Trim() : null;
        var shown = chosen ?? entries[0];

        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", entries.Count].Value;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = CountedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbGame"].Value, $"/{GameSlug}/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.OpenGraph.Card = new PageShareCard(
            text["ShareCardTitle", shown.Name, Times(shown), ranking.RankOf(shown), entries.Count].Value,
            (chosen is null ? entries.Take(PageShareCard.DefaultTileCount * 2) : [chosen])
                .Select(entry => new PageShareCardTile(AddressOf(entry), Times(entry))));

        ShownName = shown.Name;
        Stage = StageOf(shown);
        Names = [.. entries.Select(entry => entry.Name).Order(StringComparer.Ordinal)];
        Rows =
        [
            RowOf("favourites", entries.Where(entry => Favourites.Contains(entry.Slug, StringComparer.Ordinal)).OrderBy(entry => Array.IndexOf(Favourites, entry.Slug))),
            RowOf("top", entries.Take(TopCount)),
            RowOf("bottom", entries.TakeLast(BottomCount)),
        ];
        return Page();
    }

    private StageContent StageOf(PokemonYearEntry entry)
    {
        var hue = pictureColour.GetHueStep(AddressOf(entry));
        return new StageContent(
            entry.Name,
            Kind: text["Heading"].Value,
            Lead: text["Rank", Number(ranking.RankOf(entry)), Number(ranking.Entries.Count)].Value,
            Tint: hue,
            Number: Times(entry),
            Unit: text["TimesUnit"].Value,
            Note: text["Note", entry.Card, entry.Set, formatter.FormatPrice(entry.Before), formatter.FormatPrice(entry.After)].Value,
            Trail: Metadata.Breadcrumb.Select(part => new BreadcrumbItem(part.Text, part.Path)).ToList(),
            Cards: PictureOf(entry) is { } picture
                ? [new TradingCardContent(entry.Card, null, null, entry.Set, [], new TradingCardLook(hue, TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.None)) { Picture = picture with { IsMain = true } }]
                : null)
        {
            HasSmallKind = true,
        };
    }

    private PokemonYearRow RowOf(string identifier, IEnumerable<PokemonYearEntry> entries) => new(
        identifier,
        text[identifier + ".Heading"].Value,
        [.. entries.Select(entry => new PokemonYearTile(
            entry.Name,
            $"{Path}?{PokemonParameter}={entry.Slug}",
            text["ShortRank", Number(ranking.RankOf(entry))].Value,
            Times(entry),
            PictureOf(entry)))]);

    private string Times(PokemonYearEntry entry) => text["Times", entry.Times.ToString("0.0", CultureInfo.InvariantCulture)].Value;

    private static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private TradingCardPicture? PictureOf(PokemonYearEntry entry) =>
        imageUrls.GetUrl(AddressOf(entry), PictureSize) is { } url && imageUrls.GetCardSourceSet(AddressOf(entry)) is { } sourceSet
            ? new TradingCardPicture(url, sourceSet)
            : null;

    private string AddressOf(PokemonYearEntry entry) => string.Format(CultureInfo.InvariantCulture, cardOptions.Value.PictureAddress, entry.Product);
}
