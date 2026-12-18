using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

/// <summary>Reads the catalogue with two read-only queries. It never inserts into <c>items</c>, <c>item_variants</c> or <c>marketplace_variant_mappings</c>.</summary>
public sealed class VariantMatcher : IVariantMatcher
{
    private readonly VirtualEconomyIndexDbContext context;

    public VariantMatcher(VirtualEconomyIndexDbContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<VariantMatchIndex> LoadAsync(short gameIdentifier, short marketplaceIdentifier, CancellationToken cancellationToken)
    {
        var variants = await context.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => variant.GameIdentifier == gameIdentifier && variant.MarketHashName != null)
            .Select(variant => new { variant.Identifier, variant.MarketHashName })
            .ToListAsync(cancellationToken);

        var mappings = await context.Set<MarketplaceVariantMapping>()
            .AsNoTracking()
            .Where(mapping => mapping.MarketplaceIdentifier == marketplaceIdentifier)
            .Select(mapping => new { mapping.ExternalItemIdentifier, mapping.VariantIdentifier })
            .ToListAsync(cancellationToken);

        return new VariantMatchIndex(
            variants.Select(variant => KeyValuePair.Create(variant.MarketHashName!, variant.Identifier)),
            mappings.Select(mapping => KeyValuePair.Create(mapping.ExternalItemIdentifier, mapping.VariantIdentifier)));
    }
}
