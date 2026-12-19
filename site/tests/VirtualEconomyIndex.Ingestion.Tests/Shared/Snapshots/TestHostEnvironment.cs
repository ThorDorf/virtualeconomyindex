using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Snapshots;

/// <summary>A host environment with only a content root, for <see cref="VirtualEconomyIndex.Ingestion.Shared.ConnectorDataDirectory"/>.</summary>
internal sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = Environments.Development;

    public string ApplicationName { get; set; } = "VirtualEconomyIndex.Ingestion.Tests";

    public string ContentRootPath { get; set; } = contentRootPath;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
