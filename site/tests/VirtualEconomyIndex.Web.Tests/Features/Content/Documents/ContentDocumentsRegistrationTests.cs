using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class ContentDocumentsRegistrationTests
{
    [Fact]
    public void The_configuration_fragment_holds_the_defaults()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(FindWebFile("Configuration/Web.Content.json")).Build();

        var options = configuration.GetSection(ContentOptions.SectionName).Get<ContentOptions>()!;

        Assert.Equal("content", options.RootDirectory);
        Assert.False(options.ShowDrafts);
        Assert.Equal(50, options.ListPageSize);
    }

    [Fact]
    public void The_module_registers_a_scoped_service_the_hybrid_cache_and_the_options()
    {
        var services = CreateServices(new Dictionary<string, string?> { ["Content:ShowDrafts"] = "true" });

        var descriptor = Assert.Single(services, service => service.ServiceType == typeof(IContentDocumentService));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(ContentDocumentService), descriptor.ImplementationType);
        Assert.Contains(services, service => service.ServiceType == typeof(HybridCache));
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ContentOptions>>().Value;
        Assert.True(options.ShowDrafts);
        Assert.Equal("content", options.RootDirectory);
    }

    [Theory]
    [InlineData("Content:ListPageSize", "0")]
    [InlineData("Content:ListPageSize", "501")]
    [InlineData("Content:RootDirectory", "")]
    public void Values_out_of_range_fail_validation(string key, string value)
    {
        using var provider = CreateServices(new Dictionary<string, string?> { [key] = value }).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ContentOptions>>().Value);
    }

    private static ServiceCollection CreateServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        new ContentDocumentsModule().Register(services, configuration, new TestHostEnvironment(AppContext.BaseDirectory, Environments.Development));
        return services;
    }

    private static string FindWebFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "VirtualEconomyIndex.Web", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
