namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

[CollectionDefinition(Name)]
public sealed class MySqlContainerDefinition : ICollectionFixture<MySqlContainerFixture>
{
    public const string Name = "Provider verification MySQL container";
}
