using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Items.LastingFlips;
using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>What a visitor gets out of the site, each shown by a real result. One without a result today is left out.</summary>
public sealed class HomeOfferReader(
    MarketsReader marketsReader,
    MoneyReader moneyReader,
    LastingFlipsFeed flipsFeed,
    IEnumerable<IToolHighlight> toolHighlights,
    IStringLocalizer<HomeModel> text,
    IOptions<HomeShellOptions> options,
    IOptions<MySteamItemsOptions> steamItemsOptions)
{
    /// <summary>The offers for <paramref name="games"/>, the ones the home page shows.</summary>
    public async Task<IReadOnlyList<HomeOffer>> ReadAsync(IReadOnlyList<HomeGame> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var settings = options.Value;
        var names = games.ToDictionary(game => game.Slug, game => game.Name, StringComparer.Ordinal);
        var offers = new List<HomeOffer>();
        // Of the largest differences the one of the cheapest item: more players buy that.
        if (names.ContainsKey(settings.PayLessGame)
            && (await marketsReader.ReadAsync(settings.PayLessGame, cancellationToken))?.Differences.Where(gap => gap.ImageKey is not null).MinBy(gap => gap.LowAmount) is { } gap)
        {
            offers.Add(new HomeOffer(
                text["Offer.PayLess"].Value,
                text["Offer.Save", gap.Gap].Value,
                text["Offer.PayLessDetail", gap.Name, gap.LowMarketplace].Value,
                gap.Path,
                gap.ImageKey,
                IsGain: true));
        }

        // The prices of the flips come from outside: the first visitor after a start does not wait for them.
        if (names.TryGetValue(settings.FlipGame, out var flipGameName)
            && flipsFeed.IsReady(settings.FlipGame)
            && await moneyReader.ReadAsync(settings.FlipGame, flipGameName, settings.FlipRowCount, cancellationToken) is { } money)
        {
            var row = money.Rows[0];
            offers.Add(new HomeOffer(text["Offer.Flip"].Value, row.Gain, text["Offer.FlipDetail", row.Name, flipGameName].Value, money.AllPath, row.ImageKey, IsGain: true));
        }

        if (names.ContainsKey(settings.WhatIfGame)
            && toolHighlights.FirstOrDefault(highlight => highlight.ToolSlug == WhatIfPurchaseModel.Slug) is { } whatIf
            && await whatIf.GetAsync(settings.WhatIfGame, cancellationToken) is { Growth: { } growth } answer)
        {
            offers.Add(new HomeOffer(text["Offer.WhatIf"].Value, growth.Amounts, growth.Item, HomeModel.GameHubPath(settings.WhatIfGame) + "tools/" + WhatIfPurchaseModel.Slug + "/", answer.ImageKey, IsGain: false));
        }

        if (steamItemsOptions.Value.IsListed && games.FirstOrDefault(game => game.Slug == settings.PayLessGame) is { } steamGame)
        {
            var picture = steamGame.Set?.Pictures.Skip(settings.SteamItemsPicturePosition).FirstOrDefault() ?? steamGame.ImageKey;
            offers.Add(new HomeOffer(text["Offer.SteamItems"].Value, text["Offer.SteamItemsAnswer"].Value, text["Offer.SteamItemsDetail"].Value, MySteamItemsPaths.Page, picture, IsGain: false));
        }

        return offers;
    }
}
