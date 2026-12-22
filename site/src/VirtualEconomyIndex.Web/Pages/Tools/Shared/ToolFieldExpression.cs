using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>
/// The <c>for</c> argument of the form components for a query string name such as <c>buy-price</c>, which differs from the
/// name of the page model property.
/// </summary>
public static class ToolFieldExpression
{
    private static readonly EmptyModelMetadataProvider MetadataProvider = new();

    public static ModelExpression For(string fieldName, string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(fieldName);

        var metadata = MetadataProvider.GetMetadataForType(typeof(string));
        return new ModelExpression(fieldName, new ModelExplorer(MetadataProvider, metadata, value));
    }
}
