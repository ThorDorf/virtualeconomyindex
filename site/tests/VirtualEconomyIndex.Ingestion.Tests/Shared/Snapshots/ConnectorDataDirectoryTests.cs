using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Snapshots;

public sealed class ConnectorDataDirectoryTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(Path.GetTempPath(), "connector-data-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void A_relative_setting_is_under_the_content_root_and_the_directory_is_created()
    {
        using var provider = CreateProvider("App_Data/connector-data");
        var dataDirectory = provider.GetRequiredService<IConnectorDataDirectory>();

        var directory = dataDirectory.GetDirectory("Scryfall");

        Assert.Equal(Path.GetFullPath(Path.Combine(temporaryDirectory, "App_Data", "connector-data", "Scryfall")), directory);
        Assert.True(Directory.Exists(directory));
    }

    [Fact]
    public void An_absolute_setting_is_used_as_it_is()
    {
        var root = Path.Combine(temporaryDirectory, "elsewhere");
        using var provider = CreateProvider(root);
        var dataDirectory = provider.GetRequiredService<IConnectorDataDirectory>();

        var directory = dataDirectory.GetDirectory("Scryfall");

        Assert.Equal(Path.GetFullPath(Path.Combine(root, "Scryfall")), directory);
        Assert.True(Directory.Exists(directory));
    }

    [Fact]
    public void An_existing_directory_is_returned_with_its_files()
    {
        using var provider = CreateProvider("App_Data/connector-data");
        var dataDirectory = provider.GetRequiredService<IConnectorDataDirectory>();
        var first = dataDirectory.GetDirectory("Scryfall");
        File.WriteAllText(Path.Combine(first, "staged.jsonl"), "{}");

        var second = dataDirectory.GetDirectory("Scryfall");

        Assert.Equal(first, second);
        Assert.True(File.Exists(Path.Combine(second, "staged.jsonl")));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("..")]
    [InlineData("Scry..fall")]
    [InlineData("../Scryfall")]
    [InlineData("Scry/fall")]
    [InlineData("Scry\\fall")]
    [InlineData("Scry\0fall")]
    public void An_invalid_connector_name_throws(string connectorName)
    {
        using var provider = CreateProvider("App_Data/connector-data");
        var dataDirectory = provider.GetRequiredService<IConnectorDataDirectory>();

        Assert.Throws<ArgumentException>(() => dataDirectory.GetDirectory(connectorName));
        Assert.False(Directory.Exists(Path.Combine(temporaryDirectory, "App_Data", "connector-data", "Scry")));
    }

    [Fact]
    public void The_fragment_binds_the_default_folder()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.ConnectorStorage.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        var services = new ServiceCollection();
        services.AddConnectorSnapshots(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Equal("App_Data/connector-data", provider.GetRequiredService<IOptions<ConnectorStorageOptions>>().Value.ConnectorDataDirectory);
    }

    [Fact]
    public void An_empty_setting_fails_validation()
    {
        using var provider = CreateProvider(string.Empty);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ConnectorStorageOptions>>().Value);
    }

    [Fact]
    public void No_file_of_the_contract_folder_references_the_database()
    {
        var folder = SourceFolder();
        var files = Directory.GetFiles(folder, "*.cs");

        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("EntityFrameworkCore", text, StringComparison.Ordinal);
            Assert.DoesNotContain("MySqlConnector", text, StringComparison.Ordinal);
        }
    }

    private static string SourceFolder([CallerFilePath] string sourceFilePath = "") =>
        Path.GetFullPath(Path.Combine(
            Path.GetDirectoryName(sourceFilePath)!, "..", "..", "..", "..", "src", "VirtualEconomyIndex.Ingestion", "Shared", "Snapshots"));

    private ServiceProvider CreateProvider(string connectorDataDirectory)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:ConnectorDataDirectory"] = connectorDataDirectory })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment(temporaryDirectory));
        services.AddConnectorSnapshots(configuration);
        return services.BuildServiceProvider();
    }
}
