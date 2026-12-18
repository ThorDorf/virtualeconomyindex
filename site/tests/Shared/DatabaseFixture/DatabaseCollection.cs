namespace VirtualEconomyIndex.Testing;

/// <summary>
/// The xUnit collection of every integration test class that needs the sample database. All classes in it share the one
/// <see cref="DatabaseFixture"/> (one container) of the test assembly. Because the fixture files are shared as source, each
/// test project that imports the targets file gets its own copy of this class.
/// </summary>
[CollectionDefinition(Name)]
#pragma warning disable CA1711 // The name is the one every task uses: DatabaseCollection.Name.
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
#pragma warning restore CA1711
{
    public const string Name = "Database";
}
