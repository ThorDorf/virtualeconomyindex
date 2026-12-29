namespace VirtualEconomyIndex.Web.Features.Advertising.SlotPolicy;

/// <summary>Pages that never show advertising, whatever the configuration says (decision MON-4 and plan section 3.3). A constant on purpose.</summary>
public static class ForbiddenAdvertisingPaths
{
    public static IReadOnlyList<string> Prefixes { get; } =
    [
        "/account/", "/pricing/", "/legal/", "/about/", "/press/", "/contact/", "/style-guide/", "/share/", "/go/", "/webhooks/", "/owner/", "/embed/",

        // The address holds what the visitor typed, and an advertisement would send it on.
        "/search/",

        // Many players of Roblox are children.
        "/roblox/",
    ];

    public static bool Contains(PathString path)
    {
        var value = (path.Value ?? string.Empty).TrimEnd('/') + "/";
        return Prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}
