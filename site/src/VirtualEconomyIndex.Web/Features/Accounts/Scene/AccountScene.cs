using VirtualEconomyIndex.Web.Features.Accounts.Alerts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Scene;

/// <summary>The coloured half of an account page: one real item, its price and its line. It stays in place while the other half asks and answers.</summary>
/// <param name="Name">The name without its first part, such as "Asiimov".</param>
/// <param name="Kind">What it is, such as "AWP, Field-Tested", or null.</param>
/// <param name="Path">The page of the item.</param>
/// <param name="ImageSourceUrl">The picture, or null.</param>
/// <param name="Tint">The hue step of the ground.</param>
/// <param name="Price">The price now as printed; empty when there is none.</param>
/// <param name="Graph">The line, or null.</param>
/// <param name="CanSetPrice">Whether the level on the line can be dragged.</param>
/// <param name="Change">The change below the price, such as "▲ +4.2% this week", or null.</param>
/// <param name="Email">The subject of the email an alert at this price sends, or null.</param>
public sealed record AccountScene(
    string Name,
    string? Kind,
    string Path,
    string? ImageSourceUrl,
    int? Tint,
    string Price,
    AlertGraph? Graph = null,
    bool CanSetPrice = false,
    string? Change = null,
    string? Email = null)
{
    private const string Bar = " | ";

    /// <summary>"AWP | Asiimov" and "Field-Tested" are "Asiimov" and "AWP, Field-Tested", as on the page of the item.</summary>
    public static (string Name, string? Kind) Split(string itemName, string? versionLabel)
    {
        ArgumentNullException.ThrowIfNull(itemName);
        var name = itemName.TrimStart('★', ' ');
        var bar = name.IndexOf(Bar, StringComparison.Ordinal);
        string?[] kind = [bar > 0 ? name[..bar] : null, string.IsNullOrEmpty(versionLabel) ? null : versionLabel];
        var words = string.Join(", ", kind.OfType<string>());
        return (bar > 0 ? name[(bar + Bar.Length)..] : name, words.Length == 0 ? null : words);
    }
}
