namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>The <c>rel</c> values of playbook 6.4 and 4.4.</summary>
public static class LinkRelations
{
    public const string Affiliate = "sponsored nofollow";

    public const string SortOrFilter = "nofollow";

    /// <summary>
    /// The <c>rel</c> value of a link on this site: <c>nofollow</c> for an address with any parameter but <c>page</c>, otherwise none.
    /// Without it search engines follow every range, order and comparison of every item, many times the number of real pages.
    /// </summary>
    public static string? ForInternalLink(string? address)
    {
        var start = address?.IndexOf('?', StringComparison.Ordinal) ?? -1;
        if (start < 0)
        {
            return null;
        }

        var query = address![(start + 1)..].Split('#')[0];
        return query.Split('&').All(parameter => parameter.StartsWith("page=", StringComparison.Ordinal)) ? null : SortOrFilter;
    }
}
