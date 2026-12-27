using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// At most 5 statements besides the cached game list: the inputs named by slugs, the inputs named by market hash name, and
/// the variants of every item one rarity above in the same collections (for Covert inputs: which knives and gloves
/// their cases hold, and the variants of those). A kind of reference nobody used costs no statement;
/// references without an input cost one more for the slugs and one more for the names, which tells an unusable item from an
/// unknown one.
/// </summary>
internal sealed class TradeUpContractQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IGameListQuery gameListQuery) : ITradeUpContractQuery
{
    private const string CacheKeyPrefix = "TradeUpContract";

    public async Task<TradeUpContractReadModel?> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> variantReferences,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(variantReferences);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(variantReferences.Count, ITradeUpContractQuery.MaximumReferences);

        var games = await gameListQuery.GetAsync(cancellationToken);
        var game = games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, gameSlug, StringComparison.Ordinal));
        if (game is null)
        {
            return null;
        }

        var references = variantReferences.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(references)));

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{hash}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(game.GameIdentifier), CacheTags.Catalogue(game.GameIdentifier)],
            token => ReadAsync(game.GameIdentifier, references, token),
            cancellationToken);
    }

    public async Task<TradeUpContractReadModel?> GetByRarityAsync(string gameSlug, string rarityName, TradeUpInputKind kind, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(rarityName);

        var games = await gameListQuery.GetAsync(cancellationToken);
        var game = games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, gameSlug, StringComparison.Ordinal));
        if (game is null)
        {
            return null;
        }

        return await ReadRarityAsync(game.GameIdentifier, rarityName, kind, cancellationToken);
    }

    private async Task<TradeUpContractReadModel?> ReadRarityAsync(short gameIdentifier, string rarityName, TradeUpInputKind kind, CancellationToken cancellationToken)
    {
        var isStatTrak = kind == TradeUpInputKind.StatTrak;
        var rows = Rows(context.Set<ItemVariant>().AsNoTracking().Where(variant => variant.GameIdentifier == gameIdentifier))
            .Where(row => row.ReferencePrice != null);
        var inputRows = await rows.Where(row => row.RarityName == rarityName).ToListAsync(cancellationToken);
        var inputs = inputRows
            .GroupBy(row => (row.ItemSlug, row.VariantSlug))
            .Select(group => group.MinBy(row => row.CollectionIdentifier)!)
            .Select(row => ToInput($"{row.ItemSlug}.{row.VariantSlug}", row))
            .OfType<TradeUpContractInputReadModel>()
            .Where(input => input.IsStatTrak == isStatTrak && input.IsSouvenir == (kind == TradeUpInputKind.Souvenir))
            .ToList();
        if (inputs.Count == 0)
        {
            return new TradeUpContractReadModel([], []);
        }

        if (rarityName == ITradeUpContractQuery.CovertRarityName)
        {
            var specialItems = await ReadSpecialItemsAsync(gameIdentifier, inputs, cancellationToken);
            return new TradeUpContractReadModel([.. inputs.Where(input => specialItems.Any(item => item.CollectionIdentifier == input.CollectionIdentifier))], specialItems);
        }

        // Items without a price stay among the results: leaving them out would raise the chance of the others.
        var outputRanks = inputs.Select(input => (short)(input.RarityRank + 1)).Distinct().ToList();
        var candidateRows = await Rows(context.Set<ItemVariant>().AsNoTracking().Where(variant => variant.GameIdentifier == gameIdentifier))
            .Where(row => outputRanks.Contains(row.RarityRank))
            .ToListAsync(cancellationToken);
        var itemClassIdentifiers = inputRows.Select(row => row.ItemClassIdentifier).ToHashSet();
        var candidates = BuildCandidates(inputs, candidateRows.Where(row => itemClassIdentifiers.Contains(row.ItemClassIdentifier)))
            .Select(candidate => candidate with { Variants = [.. candidate.Variants.Where(variant => variant.IsStatTrak == isStatTrak)] })
            .ToList();
        var collections = candidates.Select(candidate => candidate.CollectionIdentifier).ToHashSet();
        return new TradeUpContractReadModel([.. inputs.Where(input => collections.Contains(input.CollectionIdentifier))], candidates);
    }

    private async Task<TradeUpContractReadModel?> ReadAsync(short gameIdentifier, List<string> references, CancellationToken cancellationToken)
    {
        var slugPairs = references.Select(SplitSlugs).Where(pair => pair is not null).Select(pair => pair!.Value).ToList();
        var names = references.Where(reference => SplitSlugs(reference) is null).ToList();

        var variants = context.Set<ItemVariant>().AsNoTracking().Where(variant => variant.GameIdentifier == gameIdentifier);
        var inputRows = new List<TradeUpContractRow>();
        if (slugPairs.Count > 0)
        {
            var itemSlugs = slugPairs.Select(pair => pair.ItemSlug).Distinct().ToList();
            var variantSlugs = slugPairs.Select(pair => pair.VariantSlug).Distinct().ToList();
            inputRows.AddRange(await Rows(variants.Where(variant =>
                    variant.Item!.GameIdentifier == gameIdentifier
                    && itemSlugs.Contains(variant.Item.Slug)
                    && variantSlugs.Contains(variant.Slug)))
                .ToListAsync(cancellationToken));
        }

        if (names.Count > 0)
        {
            var marketHashNames = WithEveryExterior(names);
            inputRows.AddRange(await Rows(variants.Where(variant => marketHashNames.Contains(variant.MarketHashName))).ToListAsync(cancellationToken));
        }

        var inputs = BuildInputs(references, inputRows);
        var unusableReferences = await ReadUnusableReferencesAsync(
            variants,
            references.Except(inputs.Select(input => input.Reference), StringComparer.Ordinal).ToList(),
            cancellationToken);
        if (inputs.Count == 0)
        {
            return new TradeUpContractReadModel([], []) { UnusableReferences = unusableReferences };
        }

        var covertInputs = inputs.Where(IsCovert).ToList();
        var specialCandidates = covertInputs.Count > 0 ? await ReadSpecialItemsAsync(gameIdentifier, covertInputs, cancellationToken) : [];
        var collectionIdentifiers = inputs.Where(input => !IsCovert(input)).Select(input => input.CollectionIdentifier).Distinct().ToList();
        var outputRanks = inputs.Where(input => !IsCovert(input)).Select(input => (short)(input.RarityRank + 1)).Distinct().ToList();
        var candidateRows = collectionIdentifiers.Count == 0 ? [] : await Rows(variants)
            .Where(row => collectionIdentifiers.Contains(row.CollectionIdentifier) && outputRanks.Contains(row.RarityRank))
            .ToListAsync(cancellationToken);

        var itemClassIdentifiers = inputRows.Select(row => row.ItemClassIdentifier).ToHashSet();
        return new TradeUpContractReadModel(
            inputs,
            [.. BuildCandidates([.. inputs.Where(input => !IsCovert(input))], candidateRows.Where(row => itemClassIdentifiers.Contains(row.ItemClassIdentifier))), .. specialCandidates])
        {
            UnusableReferences = unusableReferences,
        };
    }

    private static bool IsCovert(TradeUpContractInputReadModel input) => input.RarityName == ITradeUpContractQuery.CovertRarityName;

    /// <summary>The knives and gloves of the cases whose skins are in the collections of the inputs. A collection without such a case has none.</summary>
    private async Task<IReadOnlyList<TradeUpContractCandidateReadModel>> ReadSpecialItemsAsync(
        short gameIdentifier,
        IReadOnlyList<TradeUpContractInputReadModel> inputs,
        CancellationToken cancellationToken)
    {
        var collectionNames = inputs.DistinctBy(input => input.CollectionIdentifier).ToDictionary(input => input.CollectionIdentifier, input => input.CollectionName);
        var collectionIdentifiers = collectionNames.Keys.ToList();
        var pairs = await (
            from normal in context.Set<ContainerContent>().AsNoTracking()
            where !normal.IsSpecialItem
            join collectionItem in context.Set<CollectionItem>() on normal.ItemIdentifier equals collectionItem.ItemIdentifier
            where collectionIdentifiers.Contains(collectionItem.CollectionIdentifier)
            join special in context.Set<ContainerContent>() on normal.ContainerIdentifier equals special.ContainerIdentifier
            where special.IsSpecialItem
            select new { collectionItem.CollectionIdentifier, special.ItemIdentifier })
            .Distinct()
            .ToListAsync(cancellationToken);
        if (pairs.Count == 0)
        {
            return [];
        }

        var itemIdentifiers = pairs.Select(pair => pair.ItemIdentifier).Distinct().ToList();
        var rows = await (
            from variant in context.Set<ItemVariant>().AsNoTracking()
            where variant.GameIdentifier == gameIdentifier && itemIdentifiers.Contains(variant.ItemIdentifier)
            join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
            join referencePrice in context.Set<ReferencePrice>() on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
            from referencePrice in referencePrices.DefaultIfEmpty()
            select new
            {
                variant.ItemIdentifier,
                Row = new TradeUpContractRow
                {
                    VariantAttributesJson = variant.AttributesJson,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    ItemImageSourceUrl = item.ImageSourceUrl,
                    ItemAttributesJson = item.AttributesJson,
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    MarketplaceCount = (int?)referencePrice.MarketplaceCount,
                    LowestPrice = referencePrice.LowestPrice,
                    HighestPrice = referencePrice.HighestPrice,
                },
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .GroupBy(entry => entry.ItemIdentifier)
            .ToDictionary(group => group.Key, group => ToCandidate([.. group.Select(entry => entry.Row)], isSpecialItem: true));
        return pairs
            .Where(pair => items.ContainsKey(pair.ItemIdentifier))
            .Select(pair => items[pair.ItemIdentifier] with { CollectionIdentifier = pair.CollectionIdentifier, CollectionName = collectionNames[pair.CollectionIdentifier] })
            .OrderBy(candidate => candidate.CollectionIdentifier)
            .ThenBy(candidate => candidate.ItemName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>An item from its rows. A knife without a finish has no exterior; a weapon skin without one is left out.</summary>
    private static TradeUpContractCandidateReadModel ToCandidate(IReadOnlyList<TradeUpContractRow> rows, bool isSpecialItem)
    {
        var first = rows[0];
        var variants = rows
            .Select(row => (Attributes: ReadVariant(row), Price: ToPrice(row), Evidence: ToEvidence(row)))
            .Where(variant => variant.Attributes is { IsSouvenir: false } attributes && (isSpecialItem || attributes.Exterior is not null))
            .Select(variant => new TradeUpContractVariantReadModel(variant.Attributes!.Exterior, variant.Attributes.IsStatTrak, variant.Price) { Evidence = variant.Evidence })
            .OrderBy(variant => variant.IsStatTrak)
            .ThenBy(variant => variant.Exterior)
            .ToList();
        var range = ReadFloatRange(first);
        return new TradeUpContractCandidateReadModel(
            first.CollectionIdentifier,
            first.CollectionName,
            first.ItemName,
            first.ItemSlug,
            range?.Minimum,
            range?.Maximum,
            variants)
        {
            ImageSourceUrl = first.ItemImageSourceUrl,
        };
    }

    private static async Task<IReadOnlyList<string>> ReadUnusableReferencesAsync(
        IQueryable<ItemVariant> variants,
        List<string> references,
        CancellationToken cancellationToken)
    {
        if (references.Count == 0)
        {
            return [];
        }

        var known = new HashSet<string>(StringComparer.Ordinal);
        var itemSlugs = references.Select(SplitSlugs).Where(pair => pair is not null).Select(pair => pair!.Value.ItemSlug).ToList();
        if (itemSlugs.Count > 0)
        {
            known.UnionWith(await variants
                .Where(variant => itemSlugs.Contains(variant.Item!.Slug))
                .Select(variant => variant.Item!.Slug + "." + variant.Slug)
                .ToListAsync(cancellationToken));
        }

        var names = references.Where(reference => SplitSlugs(reference) is null).ToList();
        if (names.Count > 0)
        {
            var marketHashNames = WithEveryExterior(names);
            known.UnionWith(await variants
                .Where(variant => marketHashNames.Contains(variant.MarketHashName))
                .Select(variant => variant.MarketHashName!)
                .ToListAsync(cancellationToken));
        }

        return references.Where(reference => known.Contains(reference) || WithEveryExterior([reference]).Exists(name => known.Contains(name!))).ToList();
    }

    private IQueryable<TradeUpContractRow> Rows(IQueryable<ItemVariant> variants) =>
        from variant in variants
        join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
        join rarity in context.Set<Rarity>() on item.RarityIdentifier equals (short?)rarity.Identifier
        join collectionItem in context.Set<CollectionItem>() on item.Identifier equals collectionItem.ItemIdentifier
        join collection in context.Set<Collection>() on collectionItem.CollectionIdentifier equals collection.Identifier
        join referencePrice in context.Set<ReferencePrice>() on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
        from referencePrice in referencePrices.DefaultIfEmpty()
        select new TradeUpContractRow
        {
            VariantIdentifier = variant.Identifier,
            MarketHashName = variant.MarketHashName,
            VariantLabel = variant.Label,
            VariantSlug = variant.Slug,
            VariantAttributesJson = variant.AttributesJson,
            ItemName = item.Name,
            ItemSlug = item.Slug,
            ItemImageSourceUrl = item.ImageSourceUrl,
            ItemAttributesJson = item.AttributesJson,
            ItemClassIdentifier = item.ItemClassIdentifier,
            CollectionIdentifier = collection.Identifier,
            CollectionName = collection.Name,
            RarityName = rarity.Name,
            RarityRank = rarity.SortOrder,
            ReferencePrice = referencePrice!.Price,
            CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
            MarketplaceCount = (int?)referencePrice.MarketplaceCount,
            LowestPrice = referencePrice.LowestPrice,
            HighestPrice = referencePrice.HighestPrice,
        };

    /// <summary>The names as they are and with each exterior behind them.</summary>
    private static List<string?> WithEveryExterior(IReadOnlyCollection<string> names) =>
        [.. names, .. names.SelectMany(name => Enum.GetValues<Exterior>().Select(exterior => WithExterior(name, exterior)))];

    private static string WithExterior(string name, Exterior exterior) => $"{name} ({ExteriorFloatBands.GetLabel(exterior)})";

    /// <summary>
    /// One input per reference that matches a usable variant, or one per exterior for a name without one. An item in several
    /// collections counts for the first one.
    /// </summary>
    internal static IReadOnlyList<TradeUpContractInputReadModel> BuildInputs(IReadOnlyList<string> references, IReadOnlyList<TradeUpContractRow> rows)
    {
        var inputs = new List<TradeUpContractInputReadModel>();
        foreach (var reference in references)
        {
            var exact = rows.Where(row => string.Equals(reference, $"{row.ItemSlug}.{row.VariantSlug}", StringComparison.Ordinal) || HasName(row, reference)).ToList();
            var named = exact.Count > 0 ? [exact] : Enum.GetValues<Exterior>().Select(exterior => rows.Where(row => HasName(row, WithExterior(reference, exterior))).ToList());
            inputs.AddRange(named
                .Select(matches => matches.MinBy(row => row.CollectionIdentifier))
                .Select(row => row is null ? null : ToInput(reference, row))
                .OfType<TradeUpContractInputReadModel>());
        }

        return inputs;
    }

    private static bool HasName(TradeUpContractRow row, string name) => string.Equals(row.MarketHashName, name, StringComparison.Ordinal);

    private static TradeUpContractInputReadModel? ToInput(string reference, TradeUpContractRow row)
    {
        if (ReadFloatRange(row) is not { } range || ReadVariant(row) is not { Exterior: { } exterior } attributes)
        {
            return null;
        }

        return new TradeUpContractInputReadModel(
            reference,
            row.ItemName,
            row.ItemSlug,
            row.VariantLabel,
            row.VariantSlug,
            row.CollectionIdentifier,
            row.CollectionName,
            row.RarityName,
            row.RarityRank,
            attributes.IsStatTrak,
            attributes.IsSouvenir,
            exterior,
            range.Minimum,
            range.Maximum,
            ToPrice(row))
        {
            VariantIdentifier = row.VariantIdentifier,
            MarketHashName = row.MarketHashName,
            ImageSourceUrl = row.ItemImageSourceUrl,
            Evidence = ToEvidence(row),
        };
    }

    /// <summary>The items one rarity above an input of their own collection, by collection and name. Souvenir variants are left out.</summary>
    internal static IReadOnlyList<TradeUpContractCandidateReadModel> BuildCandidates(
        IReadOnlyList<TradeUpContractInputReadModel> inputs,
        IEnumerable<TradeUpContractRow> rows)
    {
        var wanted = inputs.Select(input => (input.CollectionIdentifier, input.RarityRank + 1)).ToHashSet();
        var candidates = new List<TradeUpContractCandidateReadModel>();
        foreach (var group in rows
            .Where(row => wanted.Contains((row.CollectionIdentifier, row.RarityRank)))
            .GroupBy(row => (row.CollectionIdentifier, row.ItemSlug)))
        {
            // An item without a range stays: leaving it out would raise the chance of every other result.
            if (ToCandidate([.. group], isSpecialItem: false) is { Variants.Count: > 0 } candidate)
            {
                candidates.Add(candidate);
            }
        }

        return candidates
            .OrderBy(candidate => candidate.CollectionIdentifier)
            .ThenBy(candidate => candidate.ItemName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The two slugs of <c>{itemSlug}.{variantSlug}</c>, or <c>null</c> when the text has another form.</summary>
    internal static (string ItemSlug, string VariantSlug)? SplitSlugs(string reference)
    {
        var parts = reference.Split('.');
        return parts.Length == 2 && parts.All(part => part.Length > 0 && part.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-'))
            ? (parts[0], parts[1])
            : null;
    }

    private static (decimal Minimum, decimal Maximum)? ReadFloatRange(TradeUpContractRow row) =>
        GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(row.ItemAttributesJson)
            is { MinimumFloat: { } minimum, MaximumFloat: { } maximum } && minimum >= 0m && minimum < maximum && maximum <= 1m
            ? (minimum, maximum)
            : null;

    private static CounterStrike2VariantAttributes? ReadVariant(TradeUpContractRow row) =>
        GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(row.VariantAttributesJson);

    private static TradeUpPriceEvidence? ToEvidence(TradeUpContractRow row) =>
        row is { ReferencePrice: not null, MarketplaceCount: { } count } ? new TradeUpPriceEvidence(count, row.LowestPrice, row.HighestPrice) : null;

    private static PriceReadModel? ToPrice(TradeUpContractRow row) =>
        row is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, CurrencyCode.UnitedStatesDollar.Value, null, null, DateTime.SpecifyKind(calculatedAtUtc, DateTimeKind.Utc))
            : null;
}
