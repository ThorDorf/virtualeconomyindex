using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

internal sealed class TestHostEnvironment(string contentRootPath, string environmentName) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;

    public string ApplicationName { get; set; } = "Test";

    public string ContentRootPath { get; set; } = contentRootPath;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
