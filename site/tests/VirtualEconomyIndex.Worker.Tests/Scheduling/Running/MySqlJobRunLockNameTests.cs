using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

public sealed class MySqlJobRunLockNameTests
{
    [Fact]
    public void The_lock_name_starts_with_the_database_name()
    {
        Assert.Equal("virtualeconomyindex_com_db:jobs:run", MySqlJobRunLock.BuildLockName("virtualeconomyindex_com_db"));
    }

    [Fact]
    public void A_name_over_64_characters_is_replaced_by_its_hash()
    {
        var databaseName = new string('d', 60);

        var lockName = MySqlJobRunLock.BuildLockName(databaseName);

        Assert.Equal(64, lockName.Length);
        Assert.Matches("^[0-9a-f]{64}$", lockName);
        Assert.NotEqual(lockName, MySqlJobRunLock.BuildLockName(new string('e', 60)));
    }
}
