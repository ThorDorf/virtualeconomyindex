using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>What the usual amount became in the first well-known item with a long history.</summary>
internal sealed class WhatIfPurchaseHighlight(
    IItemPageQuery itemPageQuery,
    WhatIfPurchaseDays purchaseDays,
    TimeProvider timeProvider,
    IOptions<WhatIfPurchaseOptions> options,
    IDisplayFormatter formatter,
    IStringLocalizer<WhatIfPurchaseModel> text) : IToolHighlight
{
    public string ToolSlug => WhatIfPurchaseModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        foreach (var slug in game.OpeningItems)
        {
            if (await itemPageQuery.FindAsync(gameSlug, slug, cancellationToken) is not { } item || item.DefaultVariant() is not { } variant)
            {
                continue;
            }

            var days = await purchaseDays.GetAsync(item, variant, today.AddDays(-options.Value.MaximumDays), cancellationToken);
            if (days.Count < 2 || purchaseDays.ClearStart(days) is var start && start > today.AddDays(-options.Value.OpeningHistoryDays))
            {
                continue;
            }

            var amountCents = game.DefaultAmountCents ?? options.Value.DefaultAmountCents;
            var result = WhatIfPurchaseCalculator.Calculate(amountCents, days.First(day => day.Date == start).Close, days[^1].Close);
            var amount = formatter.FormatPrice(amountCents / 100m).Replace(".00", string.Empty, StringComparison.Ordinal);
            var worth = formatter.FormatPrice(result.WorthCents / 100m);
            var day = formatter.FormatDate(WhatIfPurchaseModel.AsMoment(start));
            return new ToolHighlight(text["CardAnswer", amount, item.Item.Name, day].Value, worth)
            {
                ImageKey = item.Item.ImageSourceUrl,
                Growth = (amount + " → " + worth, text["CardGrowth", item.Item.Name, day].Value),
            };
        }

        return null;
    }
}
