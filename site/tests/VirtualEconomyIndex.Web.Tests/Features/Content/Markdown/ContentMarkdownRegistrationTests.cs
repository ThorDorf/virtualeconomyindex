using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Web.Features.Content.Markdown;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Markdown;

public sealed class ContentMarkdownRegistrationTests
{
    [Fact]
    public void The_module_registers_one_shared_renderer()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        new ContentMarkdownModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());
        using var provider = services.BuildServiceProvider();

        var renderer = provider.GetRequiredService<IMarkdownRenderer>();
        Assert.IsType<MarkdownRenderer>(renderer);
        Assert.Same(renderer, provider.GetRequiredService<IMarkdownRenderer>());
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
