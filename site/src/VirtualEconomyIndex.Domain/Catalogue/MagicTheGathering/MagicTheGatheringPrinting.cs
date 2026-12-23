#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>item_variants.attributes</c> of a Magic: The Gathering card: one printing in one finish.</summary>
/// <param name="ScryfallIdentifier">The Scryfall card identifier of the printing.</param>
/// <param name="SetCode">The set code.</param>
/// <param name="SetName">The set name.</param>
/// <param name="CollectorNumber">The collector number (text).</param>
/// <param name="Finish">The finish; the pilot has only <see cref="MagicTheGatheringFinish.NonFoil"/>.</param>
/// <param name="TcgplayerProductIdentifier">The product at TCGplayer, by which past prices are found, or null.</param>
public sealed record MagicTheGatheringPrinting(
    string ScryfallIdentifier,
    string SetCode,
    string SetName,
    string CollectorNumber,
    MagicTheGatheringFinish Finish,
    int? TcgplayerProductIdentifier) : IVariantAttributes
{
    public const string FinishDimensionKey = "finish";

    public IReadOnlyList<VariantDimensionValue> GetDimensions() =>
        [new VariantDimensionValue(FinishDimensionKey, Finish.ToString(), Finish == MagicTheGatheringFinish.NonFoil ? "Non-foil" : Finish.ToString(), (int)Finish)];
}

/// <summary>The finish of a printing.</summary>
public enum MagicTheGatheringFinish
{
    NonFoil,
}
