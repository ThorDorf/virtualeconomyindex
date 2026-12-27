using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>
/// The currencies of a game on one logarithmic scale, right below the opening of the hub. The page compares the most valuable
/// one with a well-known one; the script lets the visitor choose any two.
/// </summary>
public sealed class CurrencyLadderSection(
    IMarketMapQuery marketMapQuery,
    IOptions<CurrencyLadderOptions> options,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour) : IPageSection<GameHubContext>
{
    /// <summary>The largest step the stylesheet has a distance for.</summary>
    public const int MaximumGap = 10;

    /// <summary>Six steps are one factor of ten.</summary>
    private const int StepsPerFactorOfTen = 6;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Before section 4 of the hub, so that the page shows it right below the opening.</summary>
    public int Order => 300;

    public string PartialPath => "~/Pages/Games/CurrencyLadder/_CurrencyLadder.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var items = await marketMapQuery.GetAsync(gameSlug, options.Value.ItemReadCount, cancellationToken);
        var priced = items
            .Where(item => game.Plurals.ContainsKey(item.Name) && item.Name != game.Unit && item.Price.Amount > 0m)
            .Select(item => (item.Name, Path: (string?)item.PagePath, Price: item.Price.Amount))
            .Append((Name: game.Unit, Path: null, Price: 1m))
            .OrderByDescending(item => item.Price)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();
        if (priced.Count < options.Value.MinimumRungCount)
        {
            return null;
        }

        var rungs = priced
            .Select((item, index) => new CurrencyLadderRung(
                item.Name,
                game.Plurals.GetValueOrDefault(item.Name, item.Name),
                item.Path,
                item.Price,
                item.Price.ToString(CultureInfo.InvariantCulture),
                formatter.FormatPrice(item.Price),
                index == 0 ? 0 : GapBetween(priced[index - 1].Price, item.Price)))
            .ToList();
        var upper = rungs[0];
        var lower = rungs.Skip(1).FirstOrDefault(rung => rung.Name == game.ComparedWith) ?? rungs[^1];
        return new CurrencyLadderModel(
            rungs,
            upper,
            lower,
            FormatAmount(upper.Price / lower.Price),
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(null, gameSlug)),
            "/" + gameSlug + "/" + game.CategoryPath + "/");
    }

    /// <summary>Three figures are enough for a comparison; the script rounds the same way.</summary>
    internal static string FormatAmount(decimal amount) =>
        amount.ToString(amount >= 100m ? "#,0" : amount >= 10m ? "#,0.#" : "0.##", Culture);

    internal static int GapBetween(decimal upper, decimal lower) =>
        Math.Clamp((int)Math.Round(Math.Log10((double)(upper / lower)) * StepsPerFactorOfTen), 0, MaximumGap);
}
