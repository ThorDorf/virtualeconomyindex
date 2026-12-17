using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Fixture;

[CollectionDefinition(Name)]
#pragma warning disable CA1711 // The name is the one every task uses: MySqlContainerCollection.Name.
public sealed class MySqlContainerCollection : ICollectionFixture<MySqlContainerFixture>
#pragma warning restore CA1711
{
    public const string Name = "MySqlContainer";
}
