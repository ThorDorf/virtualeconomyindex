using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>What the script of the loadout pages reads: every loadout at once, so that a slide answers at once, and one loadout after a swap.</summary>
public sealed class LoadoutEndpointModule : IEndpointModule
{
    public const string AllPath = "/data/loadouts.json";
    public const string OnePath = "/data/loadout.json";
    public const string ColourParameter = "colour";
    public const string SwapParameter = "swap";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapGet(AllPath, GetAllAsync).AllowAnonymous().WithDisplayName("Loadouts").CacheOutput(OutputCachePolicyNames.Tool);
        endpoints.MapGet(OnePath, GetOneAsync).AllowAnonymous().WithDisplayName("Loadout").CacheOutput(OutputCachePolicyNames.Tool);
    }

    internal static async Task<IResult> GetAllAsync(LoadoutReader reader, IDisplayFormatter formatter, IItemImageUrlProvider images, HttpContext context)
    {
        if (await reader.GetAsync(context.RequestAborted) is not { } sets)
        {
            return Results.NotFound();
        }

        // Only what a loadout shows is sent.
        var used = sets.Picks.Values.SelectMany(ladder => ladder).SelectMany(loadout => loadout).OfType<int>().Distinct().Order().ToList();
        var numbers = used.Select((position, number) => (position, number)).ToDictionary(pair => pair.position, pair => pair.number);
        return Results.Json(new
        {
            Skins = used.Select(position => LoadoutPicture.Of(sets.Offers[position], formatter, images)),
            Loadouts = sets.Picks.ToDictionary(
                colour => colour.Key,
                colour => colour.Value.Select(loadout => loadout.OfType<int>().Select(position => numbers[position]))),
        });
    }

    /// <summary>The loadout around the kept skins. <c>swap</c> names the slot whose skin, given under the name of the slot, makes place for the next.</summary>
    internal static async Task<IResult> GetOneAsync(LoadoutReader reader, IDisplayFormatter formatter, IItemImageUrlProvider images, IOptions<LoadoutOptions> options, HttpContext context)
    {
        var settings = options.Value;
        var query = context.Request.Query;
        var colour = query[ColourParameter].ToString();
        if (!settings.Colours.Contains(colour)
            || !int.TryParse(query[LoadoutPaths.BudgetParameter], NumberStyles.None, CultureInfo.InvariantCulture, out var budget)
            || !settings.Budgets.Contains(budget)
            || await reader.GetAsync(context.RequestAborted) is not { } sets)
        {
            return Results.NotFound();
        }

        var kept = LoadoutModel.KeptOf(query, settings);
        var slot = query[SwapParameter].ToString();
        IReadOnlyList<LoadoutOffer?>? loadout;
        if (slot.Length == 0)
        {
            loadout = LoadoutChooser.Choose(sets.Offers, colour, budget, kept, settings);
        }
        else
        {
            var current = kept.GetValueOrDefault(slot, string.Empty);
            loadout = settings.Slots.Any(candidate => candidate.Key == slot) ? LoadoutReader.Swap(sets, colour, budget, kept, slot, current, settings) : null;
        }

        return loadout is null ? Results.NotFound() : Results.Json(loadout.OfType<LoadoutOffer>().Select(offer => LoadoutPicture.Of(offer, formatter, images)));
    }
}
