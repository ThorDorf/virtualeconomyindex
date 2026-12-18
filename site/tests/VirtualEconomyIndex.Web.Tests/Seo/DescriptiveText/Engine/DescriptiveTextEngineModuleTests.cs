using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

public sealed class DescriptiveTextEngineModuleTests
{
    [Fact]
    public void ModuleRegistersTheBuilderAsAScopedOpenGeneric()
    {
        var services = new ServiceCollection().AddLogging();
        new DescriptiveTextEngineModule().Register(services, new ConfigurationBuilder().Build(), new TestEnvironment());
        services.AddSingleton<ISentenceFamily<TestSummaryFacts>>(new TestSentenceFamily("Trend", 10));

        var descriptor = Assert.Single(services, service => service.ServiceType == typeof(IDataSummaryBuilder<>));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(DataSummaryBuilder<>), descriptor.ImplementationType);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        Assert.IsType<DataSummaryBuilder<TestSummaryFacts>>(scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<TestSummaryFacts>>());
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
