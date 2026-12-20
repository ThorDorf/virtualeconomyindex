namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>What architecture section 2.4 asks to verify after the first publish.</summary>
public sealed record DatabaseFacts(string Version, bool LocalInfileEnabled, long MaximumConnections, long MaximumUserConnections, double RoundTripMilliseconds);
