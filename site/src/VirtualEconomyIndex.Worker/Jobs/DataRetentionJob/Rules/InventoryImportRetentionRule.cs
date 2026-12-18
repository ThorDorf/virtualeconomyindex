using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>inventory_imports</c> whose <c>expires_at_utc</c> is past (data model section 2.5).</summary>
public sealed class InventoryImportRetentionRule(MySqlDataSource dataSource) : SqlRetentionRule(dataSource)
{
    public override string TableName => "inventory_imports";

    protected override string Statement =>
        "DELETE FROM inventory_imports WHERE expires_at_utc IS NOT NULL AND expires_at_utc < @now LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        parameters.AddWithValue("@now", nowUtc);
    }
}
