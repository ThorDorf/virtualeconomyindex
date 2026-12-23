using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>Writes the page state of a variant of the AK-47 | Redline: the sample data has none, so its variant pages are not served.</summary>
internal static class VariantPageStates
{
    public static async Task SetVariantStateAsync(this DatabaseFixture fixture, string variantSlug, IndexState state)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var itemIdentifier = await database.Set<Item>().Where(candidate => candidate.Slug == "ak-47-redline").Select(candidate => candidate.Identifier).SingleAsync();
        var variant = await database.Set<ItemVariant>()
            .SingleAsync(candidate => candidate.Slug == variantSlug && candidate.ItemIdentifier == itemIdentifier);
        database.Set<PageIndexState>().Add(new PageIndexState
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            PageType = PageType.Variant,
            GameIdentifier = variant.GameIdentifier,
            EntityIdentifier = variant.Identifier,
            UrlPath = $"/cs2/items/ak-47-redline/{variantSlug}/",
            State = state,
            PassesDataQuality = true,
            ContentChangedAtUtc = DatabaseFixture.SampleNowUtc,
        });
        await database.SaveChangesAsync();
    }
}
