using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Features.Accounts.Scene;

/// <summary>Builds the item beside the forms of the account pages.</summary>
public sealed class AccountSceneBuilder(
    IAlertService alertService,
    AlertGraphReader graphReader,
    AlertText alertText,
    IPriceTextFormatter priceFormatter,
    IItemPictureColour pictureColour,
    IHomePageQuery homePageQuery,
    MoveEmailService moveEmailService,
    IStringLocalizer<AccountSceneBuilder> text)
{
    /// <summary>How many of the best-known items are tried for one with a line.</summary>
    private const int FeaturedCandidates = 3;

    /// <summary>The item of an alert. The level stands at <paramref name="target"/>, if there is one.</summary>
    public async Task<AccountScene> ForItemAsync(AlertItem item, decimal? target, bool canSetPrice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        var (name, kind) = AccountScene.Split(item.ItemName, item.HasOtherVariants ? item.VariantLabel : null);
        return new AccountScene(
            name,
            kind,
            item.Path,
            item.ImageSourceUrl,
            pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
            alertText.Price(item),
            await graphReader.ReadAsync(item, target, cancellationToken),
            canSetPrice);
    }

    /// <summary>The item that the return path sets an alert for, otherwise a well-known one that moved.</summary>
    public async Task<AccountScene?> ForReturnPathAsync(string returnPath, CancellationToken cancellationToken) =>
        await moveEmailService.FindAskAsync(returnPath, cancellationToken) is { } ask
            ? await ForItemAsync(ask.FirstItem, target: null, canSetPrice: false, cancellationToken)
        : AlertDraft.FromReturnPath(returnPath) is { } draft && await alertService.FindItemAsync(draft.ItemPath, cancellationToken) is { } item
            ? await ForItemAsync(item, draft.Choice is { IsPercentage: false } && draft.TryReadThreshold(out var threshold) ? threshold : null, canSetPrice: false, cancellationToken)
            : await FeaturedAsync(cancellationToken);

    /// <summary>A well-known item that moved in 24 hours, with the email that an alert at its price sends; null while no item has a price.</summary>
    public async Task<AccountScene?> FeaturedAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        AccountScene? first = null;
        foreach (var candidate in overview.TopItems
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl) && !pictureColour.IsFramed(item.ImageSourceUrl))
            .OrderByDescending(item => Math.Abs(item.ChangePercent24Hours ?? 0m) >= 0.5m)
            .Take(FeaturedCandidates))
        {
            if (await alertService.FindItemAsync(HomeModel.ItemPath(candidate.GameSlug, candidate.ItemSlug), cancellationToken) is not { ReferencePrice: { } price } item)
            {
                continue;
            }

            var scene = await ForItemAsync(item, price, canSetPrice: false, cancellationToken) with
            {
                // An item that did not move is shown without an email about it.
                Email = item.ChangePercent24Hours is null or 0m
                    ? null
                    : text[item.ChangePercent24Hours > 0m ? "Rose" : "Fell", item.ItemName.TrimStart('★', ' '), alertText.Price(item)].Value,
            };
            if (scene.Graph is not null)
            {
                return scene;
            }

            first ??= scene;
        }

        return first;
    }

    /// <summary>The move of the week, for the pages of the weekly email; a well-known item in a week without one.</summary>
    public async Task<AccountScene?> ForMoveAsync(WeeklyMoveReadModel? move, CancellationToken cancellationToken)
    {
        if (move is null)
        {
            return await FeaturedAsync(cancellationToken) is { } featured ? featured with { Email = null } : null;
        }

        var (name, kind) = AccountScene.Split(move.ItemName, move.VersionLabel);
        return new AccountScene(
            name,
            kind,
            move.PagePath,
            move.ImageSourceUrl,
            pictureColour.GetHueStep(move.ImageSourceUrl, move.GameSlug),
            priceFormatter.FormatPrice(move.Price, move.CurrencyCode),
            Change: text[move.ChangePercent > 0m ? "WeekUp" : "WeekDown", priceFormatter.FormatChangePercent(Math.Abs(move.ChangePercent)).TrimStart('+')].Value);
    }
}
