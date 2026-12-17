using System.Globalization;

namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

/// <summary>Reads the <c>page</c> query parameter. Only a missing parameter or an integer of 2 or more is valid.</summary>
public static class PageNumberParser
{
    public const string ParameterName = "page";

    /// <summary>
    /// Returns <c>true</c> with 1 when <c>page</c> is missing and <c>true</c> with the value for an integer of 2 or more.
    /// Returns <c>false</c> (the page model answers <c>NotFound()</c>) for 1, 0, negatives, non-integers, leading zeros and repeated keys.
    /// </summary>
    public static bool TryParse(IQueryCollection query, out int pageNumber)
    {
        ArgumentNullException.ThrowIfNull(query);
        pageNumber = 1;

        if (!query.TryGetValue(ParameterName, out var values))
        {
            return true;
        }

        if (values.Count != 1)
        {
            return false;
        }

        var text = values[0];
        if (string.IsNullOrEmpty(text) || text[0] == '0' || !text.All(char.IsAsciiDigit))
        {
            return false;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed < 2)
        {
            return false;
        }

        pageNumber = parsed;
        return true;
    }
}
