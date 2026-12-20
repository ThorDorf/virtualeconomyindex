namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>The size of one table from <c>information_schema.tables</c> (an estimate for InnoDB).</summary>
public sealed record TableSizeRow(string TableName, long RowCount, long DataBytes, long IndexBytes)
{
    public long TotalBytes => DataBytes + IndexBytes;
}
