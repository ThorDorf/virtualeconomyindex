using System.Diagnostics.CodeAnalysis;

namespace VirtualEconomyIndex.Data.Fees;

/// <summary>The one place where fee settings are read from configuration.</summary>
public interface IMarketplaceFeeScheduleProvider
{
    /// <summary>The fees of one marketplace; an unknown connector gives an unconfirmed schedule without fees.</summary>
    /// <exception cref="InvalidOperationException">A configured value is not valid; the message names the key.</exception>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "The method name is fixed by task DAT-024; the library is used from C# only.")]
    MarketplaceFeeSettings Get(string connectorName);

    /// <summary>The fees of every marketplace that has a <c>Marketplaces:&lt;Name&gt;</c> section, ordered by connector name.</summary>
    IReadOnlyList<MarketplaceFeeSettings> GetAll();
}
