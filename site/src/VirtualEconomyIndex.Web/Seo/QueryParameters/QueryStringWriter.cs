using System.Text;

namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

public static class QueryStringWriter
{
    /// <summary>
    /// Emits <c>name=value</c> pairs joined by <c>&amp;</c>, without a leading <c>?</c>, in ordinal alphabetical order of name and URL-encoded.
    /// Null and empty values are skipped, and so is <c>page</c> when it is <c>1</c>. Returns an empty string when nothing remains.
    /// </summary>
    public static string Write(IEnumerable<KeyValuePair<string, string?>> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var builder = new StringBuilder();
        foreach (var parameter in parameters
            .Where(candidate => !string.IsNullOrEmpty(candidate.Value))
            .Where(candidate => !(string.Equals(candidate.Key, PageNumberParser.ParameterName, StringComparison.Ordinal)
                && string.Equals(candidate.Value, "1", StringComparison.Ordinal)))
            .OrderBy(candidate => candidate.Key, StringComparer.Ordinal))
        {
            if (builder.Length > 0)
            {
                builder.Append('&');
            }

            builder.Append(Uri.EscapeDataString(parameter.Key)).Append('=').Append(Uri.EscapeDataString(parameter.Value!));
        }

        return builder.ToString();
    }
}
