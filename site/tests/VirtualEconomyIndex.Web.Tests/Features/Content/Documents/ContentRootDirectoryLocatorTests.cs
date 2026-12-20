using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class ContentRootDirectoryLocatorTests : IDisposable
{
    private readonly TemporaryContentRoot root = new();

    public void Dispose() => root.Dispose();

    [Fact]
    public void An_existing_folder_under_the_content_root_is_used()
    {
        var located = ContentRootDirectoryLocator.Locate(new ContentOptions(), new TestHostEnvironment(root.ApplicationDirectory, Environments.Production));

        Assert.Equal(root.ContentDirectory, located);
    }

    [Fact]
    public void In_development_the_nearest_ancestor_with_a_content_readme_is_used()
    {
        root.Write("README.md", "# Content");
        var application = Path.Combine(root.ApplicationDirectory, "site", "src", "Web");
        Directory.CreateDirectory(application);

        var located = ContentRootDirectoryLocator.Locate(new ContentOptions(), new TestHostEnvironment(application, Environments.Development));

        Assert.Equal(root.ContentDirectory, located);
    }

    [Fact]
    public void An_ancestor_content_folder_without_a_readme_is_not_used()
    {
        var application = Path.Combine(root.ApplicationDirectory, "site", "src", "Web");
        Directory.CreateDirectory(application);

        var located = ContentRootDirectoryLocator.Locate(new ContentOptions(), new TestHostEnvironment(application, Environments.Development));

        Assert.Equal(Path.Combine(application, "content"), located);
    }

    [Fact]
    public void Outside_development_no_ancestor_is_searched()
    {
        root.Write("README.md", "# Content");
        var application = Path.Combine(root.ApplicationDirectory, "site", "src", "Web");
        Directory.CreateDirectory(application);

        var located = ContentRootDirectoryLocator.Locate(new ContentOptions(), new TestHostEnvironment(application, Environments.Production));

        Assert.Equal(Path.Combine(application, "content"), located);
    }
}
