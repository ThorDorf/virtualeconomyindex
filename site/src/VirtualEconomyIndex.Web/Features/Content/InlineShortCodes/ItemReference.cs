namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>The argument <c>&lt;item-slug&gt;</c> or <c>&lt;item-slug&gt;/&lt;variant-slug&gt;</c> of a price code.</summary>
public sealed record ItemReference(string ItemSlug, string? VariantSlug)
{
    private const char Separator = '/';

    public static bool TryParse(string argument, out ItemReference reference)
    {
        reference = new ItemReference(string.Empty, null);
        if (string.IsNullOrWhiteSpace(argument))
        {
            return false;
        }

        var parts = argument.Split(Separator);
        if (parts.Length > 2 || parts.Any(string.IsNullOrWhiteSpace))
        {
            return false;
        }

        reference = new ItemReference(parts[0], parts.Length == 2 ? parts[1] : null);
        return true;
    }
}
