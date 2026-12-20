namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>Reads the sections of architecture section 9.7. The one reader outside the query layer (WEB-058 step 3).</summary>
public interface IOwnerStatusReader
{
    Task<OwnerStatusReport> ReadAsync(CancellationToken cancellationToken);
}
