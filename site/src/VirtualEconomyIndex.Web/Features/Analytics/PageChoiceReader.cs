using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Tells the addresses of one page apart, such as a calculator with one item and with another, by a short mark that says nothing
/// about the choice. Without it a program that opens every link of a calculator looks like many people on one page. Only choices that
/// our own links offer count: a parameter that an app adds differs for every person and is ignored.
/// </summary>
public sealed class PageChoiceReader(IOptions<VisitorOptions> options)
{
    private const int MarkLength = 4;

    /// <summary>The mark of the choices in the address, or an empty text when it holds none.</summary>
    public string Read(IQueryCollection query)
    {
        ArgumentNullException.ThrowIfNull(query);

        List<string> choices =
        [
            .. query.Where(parameter => options.Value.ChoiceParameters.Contains(parameter.Key, StringComparer.OrdinalIgnoreCase))
                .Select(parameter => $"{parameter.Key}={parameter.Value}".ToLowerInvariant())
                .Order(StringComparer.Ordinal),
        ];
        return choices.Count == 0 ? string.Empty : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('&', choices))))[..MarkLength];
    }
}
