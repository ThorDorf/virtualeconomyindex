namespace VirtualEconomyIndex.Domain.Site;

public sealed class ReleaseCohort
{
    public short Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public short CohortNumber { get; set; }
    public int SizeLimit { get; set; }
    public ReleaseCohortStatus Status { get; set; }
    public DateTime? OpenedAtUtc { get; set; }
    public int PageCount { get; set; }
    public int IndexedPageCount { get; set; }
    public decimal IndexedShare { get; set; }
    public DateTime? ShareCheckedAtUtc { get; set; }
}
