#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public interface IVariantAttributes
{
    IReadOnlyList<VariantDimensionValue> GetDimensions();
}
