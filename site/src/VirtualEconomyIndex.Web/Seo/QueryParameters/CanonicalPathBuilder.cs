using System.Globalization;

namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

public sealed class CanonicalPathBuilder : ICanonicalPathBuilder
{
    public string Build(string barePath, IQueryCollection query)
    {
        ArgumentException.ThrowIfNullOrEmpty(barePath);
        ArgumentNullException.ThrowIfNull(query);

        if (query.Count == 1
            && query.ContainsKey(PageNumberParser.ParameterName)
            && PageNumberParser.TryParse(query, out var pageNumber)
            && pageNumber >= 2)
        {
            return barePath + "?" + PageNumberParser.ParameterName + "=" + pageNumber.ToString(CultureInfo.InvariantCulture);
        }

        return barePath;
    }
}
