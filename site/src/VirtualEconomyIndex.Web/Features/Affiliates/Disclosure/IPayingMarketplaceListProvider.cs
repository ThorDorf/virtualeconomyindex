using System.Diagnostics.CodeAnalysis;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>Lists every marketplace whose affiliate programme is switched on, ordered by name.</summary>
public interface IPayingMarketplaceListProvider
{
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "The method name is fixed by task MON-007; the library is used from C# only.")]
    IReadOnlyList<PayingMarketplace> Get();
}
