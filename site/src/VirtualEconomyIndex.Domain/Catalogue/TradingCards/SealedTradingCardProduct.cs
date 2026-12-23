#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a sealed product of a card game, such as a booster box.</summary>
/// <param name="SealedKind">The kind of product, which is also its category, such as <c>Booster Boxes</c>. No card has this field.</param>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="SetIdentifier">The identifier of the set at TCGplayer.</param>
/// <param name="SetName">The set the product belongs to as the site shows it, or null when it belongs to none.</param>
/// <param name="SetReleasedOn">The day that set came out, or null.</param>
public sealed record SealedTradingCardProduct(
    string? SealedKind,
    int ProductIdentifier,
    int SetIdentifier,
    string? SetName,
    DateOnly? SetReleasedOn) : IItemAttributes
{
    /// <summary>The attributes of a sealed product, or null for a card and for every other item.</summary>
    public static SealedTradingCardProduct? TryRead(string? attributesJson)
    {
        // Most items are none, so the text is only read when it has the field.
        if (attributesJson is null || !attributesJson.Contains("\"sealedKind\"", StringComparison.Ordinal))
        {
            return null;
        }

        return GameAttributeSerializer.Deserialize<SealedTradingCardProduct>(attributesJson) is { SealedKind: not null } product ? product : null;
    }
}
