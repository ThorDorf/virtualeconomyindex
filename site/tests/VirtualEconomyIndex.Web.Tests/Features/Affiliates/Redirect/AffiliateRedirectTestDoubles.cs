using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

/// <summary>Knows the marketplace <c>sample</c> and the item <c>sample-item</c> with the variant <c>sample-variant</c> (identifier 7001).</summary>
public sealed class FixedVariantResolver : IAffiliateRedirectVariantResolver
{
    public const int VariantIdentifier = 7001;

    public Task<AffiliateRedirectVariant> ResolveAsync(string? itemSlug, string? variantSlug, CancellationToken cancellationToken)
    {
        var result = (itemSlug ?? string.Empty, variantSlug ?? string.Empty) switch
        {
            ("", "") => AffiliateRedirectVariant.NoVariant,
            ("sample-item", "") => AffiliateRedirectVariant.NoVariant,
            ("sample-item", "sample-variant") => new AffiliateRedirectVariant(true, VariantIdentifier),
            _ => AffiliateRedirectVariant.NotFound,
        };
        return Task.FromResult(result);
    }
}

/// <summary>Builds <c>https://sample.example.test/listing/{variant}</c> for the marketplace <c>sample</c>; nothing for any other slug.</summary>
public sealed class FixedDestinationBuilder : IAffiliateDestinationBuilder
{
    public const short MarketplaceIdentifier = 77;

    public List<(string Slug, int? Variant)> Calls { get; } = [];

    public Task<AffiliateDestination?> BuildAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)
    {
        lock (Calls)
        {
            Calls.Add((marketplaceSlug, variantIdentifier));
        }

        var destination = marketplaceSlug == "sample"
            ? new AffiliateDestination(MarketplaceIdentifier, new Uri($"https://sample.example.test/listing/{variantIdentifier?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "home"}"), true)
            : null;
        return Task.FromResult(destination);
    }
}

public sealed class RecordingClickWriter : IAffiliateClickWriter
{
    public List<AffiliateClick> Clicks { get; } = [];

    public Task WriteAsync(AffiliateClick click, CancellationToken cancellationToken)
    {
        lock (Clicks)
        {
            Clicks.Add(click);
        }

        return Task.CompletedTask;
    }
}

public sealed class ThrowingClickWriter : IAffiliateClickWriter
{
    public int Attempts { get; private set; }

    public Task WriteAsync(AffiliateClick click, CancellationToken cancellationToken)
    {
        Attempts++;
        throw new InvalidOperationException("The sample database is down.");
    }
}
