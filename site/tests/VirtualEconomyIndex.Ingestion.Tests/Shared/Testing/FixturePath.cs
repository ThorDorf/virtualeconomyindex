namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

/// <summary>Locates recorded fixture files copied to the output folder of the test project.</summary>
internal static class FixturePath
{
    /// <summary>The path of <c>Connectors/&lt;connectorName&gt;/Fixtures/&lt;fileName&gt;</c> under the output folder.</summary>
    public static string For(string connectorName, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorName);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        return Path.Combine(AppContext.BaseDirectory, "Connectors", connectorName, "Fixtures", fileName);
    }
}
