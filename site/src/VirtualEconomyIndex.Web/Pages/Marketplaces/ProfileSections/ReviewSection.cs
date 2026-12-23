using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>Our text about the marketplace, from <c>content/marketplaces/</c> (task WEB-037). Left out while there is no published one.</summary>
public sealed class ReviewSection(IContentDocumentService contentDocumentService) : IPageSection<MarketplaceProfileContext>
{
    public int Order => 500;

    public string PartialPath => "~/Pages/Marketplaces/ProfileSections/_Review.cshtml";

    public async ValueTask<object?> BuildModelAsync(MarketplaceProfileContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var marketplace = context.Marketplace.Marketplace;
        var document = await contentDocumentService.GetByUrlPathAsync($"{MarketplaceProfileModel.MarketplaceListPath}{marketplace.Slug}/", cancellationToken);
        return document is null
            ? null
            : new ReviewModel(marketplace.Name, new ContentBodyViewModel(document.Body, 0), DateOnly.FromDateTime(document.ModifiedAtUtc));
    }
}
