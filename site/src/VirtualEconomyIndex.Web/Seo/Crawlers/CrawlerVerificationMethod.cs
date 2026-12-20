namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>How a request that names a crawler is checked to come from that crawler (architecture section 9.7).</summary>
public enum CrawlerVerificationMethod
{
    /// <summary>The reverse lookup of the address ends with one of the host name suffixes and the forward lookup returns the address.</summary>
    ReverseDns,

    /// <summary>The address lies in a prefix of the JSON list the vendor publishes.</summary>
    AddressRanges,

    /// <summary>The vendor publishes no method; the request is accepted as named.</summary>
    None,
}
