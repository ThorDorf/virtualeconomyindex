using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

/// <summary><c>/price item</c>: the price of one item, its changes, the cheapest marketplaces and the picture of its page.</summary>
public sealed class PriceSlashCommand(
    IPricedItemFinder finder,
    IItemPageQuery items,
    IMarketplaceComparisonQuery marketplaces,
    IPriceTextFormatter prices,
    IStringLocalizer<DiscordBotText> words,
    IOptions<DiscordBotOptions> options,
    IOptions<DistributionOptions> distribution,
    IConfiguration configuration) : IDiscordSlashCommand
{
    private const string LinkSource = "DiscordBot";
    private const int TextField = 3;
    private const int MaximumChoiceLength = 100;
    private const int Rise = 0x30d158;
    private const int Fall = 0xff6961;
    private const int Neutral = 0x8e8e93;

    /// <summary>Added by a server or by one member, and usable on servers, with the bot and in private conversations.</summary>
    public DiscordCommandDefinition Definition => new(
        "price",
        words["PriceDescription"].Value,
        [0, 1],
        [0, 1, 2],
        [new DiscordCommandOption(TextField, "item", words["PriceItemDescription"].Value, true, true, MaximumChoiceLength)]);

    public async Task<IReadOnlyList<DiscordChoice>> SuggestAsync(string text, CancellationToken cancellationToken) =>
        [.. (await finder.SuggestAsync(text, cancellationToken).ConfigureAwait(false))
            .Where(item => item.PagePath.Length <= MaximumChoiceLength)
            .Select(item => new DiscordChoice(ChoiceNameOf(item), item.PagePath))];

    public async Task<DiscordAnswer> AnswerAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        var found = await finder.FindAsync(text.Trim(), cancellationToken).ConfigureAwait(false);
        var page = found is null ? null : await items.GetAsync(found.GameSlug, found.ItemSlug, cancellationToken).ConfigureAwait(false);
        var variant = page?.Variants.FirstOrDefault(candidate => candidate.Identifier == page.DefaultVariantIdentifier) ?? page?.Variants.FirstOrDefault(candidate => candidate.ReferencePrice is not null);
        if (page is null || variant is null)
        {
            return DiscordMessages.Private(words["NotFound"].Value);
        }

        var name = page.Variants.Count > 1 ? $"{page.Item.Name} ({variant.Label})" : page.Item.Name;
        if (variant.ReferencePrice is not { } price)
        {
            return DiscordMessages.Private(words["NoPrice", name].Value);
        }

        var comparison = await marketplaces.GetAsync(variant.Identifier, cancellationToken).ConfigureAwait(false);
        return DiscordMessages.Embed(new DiscordEmbed(
            name,
            DistributionLinkBuilder.Build(distribution.Value.SiteBaseUrl, found!.PagePath, LinkSource, "Price"),
            DescriptionOf(variant, price),
            ColourOf(variant.ChangePercent24Hours),
            CheapestOf(comparison),
            PictureOf(found.PagePath),
            new DiscordEmbedFooter(words["Footer", page.Game.Name].Value),
            price.ObservedAtUtc));
    }

    private string DescriptionOf(ItemPageVariantReadModel variant, PriceReadModel price)
    {
        List<string> lines = [$"**{prices.FormatPrice(price.Amount, price.CurrencyCode)}**"];
        List<string> changes = [];
        AddChange(changes, "Change24Hours", variant.ChangePercent24Hours);
        AddChange(changes, "Change7Days", variant.ChangePercent7Days);
        AddChange(changes, "Change30Days", variant.ChangePercent30Days);
        if (changes.Count > 0)
        {
            lines.Add(string.Join(" · ", changes));
        }

        return string.Join('\n', lines);
    }

    private void AddChange(List<string> changes, string key, decimal? percent)
    {
        if (percent is { } value)
        {
            changes.Add(words[key, prices.FormatChangePercent(value)].Value);
        }
    }

    /// <summary>What a buyer pays in the end, cheapest first. A game with one marketplace needs no list.</summary>
    private List<DiscordEmbedField>? CheapestOf(MarketplaceComparisonReadModel? comparison)
    {
        var rows = comparison?.Rows.Where(row => row.TotalBuyerPrice is not null).Take(options.Value.MaximumMarketplaces).ToList();
        return rows is not { Count: > 1 }
            ? null
            : [new DiscordEmbedField(
                words["Cheapest"].Value,
                string.Join('\n', rows.Select(row => $"{row.MarketplaceName}: {prices.FormatPrice(row.TotalBuyerPrice!.Amount, row.TotalBuyerPrice.CurrencyCode)}")))];
    }

    /// <summary>The picture a link to the page shows; the site draws it for items and cases.</summary>
    private DiscordEmbedImage? PictureOf(string pagePath) => configuration.GetValue<bool>("Features:ShareCards")
        ? new DiscordEmbedImage($"{distribution.Value.SiteBaseUrl.TrimEnd('/')}/images/share-cards{pagePath.TrimEnd('/')}.png")
        : null;

    private static int ColourOf(decimal? change) => change switch { > 0 => Rise, < 0 => Fall, _ => Neutral };

    private static string ChoiceNameOf(ItemSuggestion item)
    {
        var name = $"{item.Title} · {item.GameName}";
        return name.Length <= MaximumChoiceLength ? name : name[..(MaximumChoiceLength - 1)] + "…";
    }
}
