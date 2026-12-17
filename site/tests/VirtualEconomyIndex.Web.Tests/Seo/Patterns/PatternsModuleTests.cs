using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Tests.Seo.Patterns;

public sealed class PatternsModuleTests
{
    [Fact]
    public void ModuleRegistersBothBuilders()
    {
        var services = new ServiceCollection().AddLogging();
        new PatternsModule().Register(services, new ConfigurationBuilder().Build(), new TestEnvironment());
        using var provider = services.BuildServiceProvider();

        Assert.IsType<PagePatternBuilder>(provider.GetRequiredService<IPagePatternBuilder>());
        Assert.IsType<ImageAlternativeTextBuilder>(provider.GetRequiredService<IImageAlternativeTextBuilder>());
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
