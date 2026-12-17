using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>A web host environment whose web root is a temporary folder holding the given script files.</summary>
public sealed class TestWebHostEnvironment : IWebHostEnvironment, IDisposable
{
    private readonly PhysicalFileProvider webRootFileProvider;

    public TestWebHostEnvironment(params string[] scriptNames)
    {
        WebRootPath = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-web-root-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(WebRootPath, "scripts"));
        foreach (var scriptName in scriptNames)
        {
            File.WriteAllText(Path.Combine(WebRootPath, "scripts", scriptName + ".js"), "/* size-budget-bytes: 100 */\n");
        }

        webRootFileProvider = new PhysicalFileProvider(WebRootPath);
        WebRootFileProvider = webRootFileProvider;
    }

    public string WebRootPath { get; set; }

    public IFileProvider WebRootFileProvider { get; set; }

    public string ApplicationName { get; set; } = "VirtualEconomyIndex.Web";

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

    public string ContentRootPath { get; set; } = string.Empty;

    public string EnvironmentName { get; set; } = "Development";

    public void Dispose()
    {
        webRootFileProvider.Dispose();
        if (Directory.Exists(WebRootPath))
        {
            Directory.Delete(WebRootPath, recursive: true);
        }
    }
}
