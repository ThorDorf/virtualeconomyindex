using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.CrawlerLogging;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerLogging;

public sealed class CrawlerLoggingRegistrationTests
{
    [Fact]
    public void The_shipped_configuration_names_Googlebot_Bingbot_and_every_retrieval_and_training_crawler()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoCrawlerLogging.json"))
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoRobots.json"))
            .Build();
        var options = new CrawlerRequestLogOptions();
        configuration.GetSection(CrawlerRequestLogOptions.SectionName).Bind(options);
        var robots = configuration.GetSection("Robots");

        Assert.Contains("Googlebot", options.Crawlers.Keys);
        Assert.Contains("Bingbot", options.Crawlers.Keys);
        foreach (var token in robots.GetSection("RetrievalCrawlers").Get<string[]>()!.Concat(robots.GetSection("TrainingCrawlers").Get<string[]>()!))
        {
            Assert.Equal(token, options.Crawlers[token]);
        }
    }

    [Fact]
    public void The_module_registers_the_middleware_registration_once()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["CrawlerRequestLog:Crawlers:Googlebot"] = "Googlebot",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();

        new CrawlerLoggingModule().Register(services, configuration, new TestHostEnvironment());

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ISeoMiddlewareRegistration)
            && descriptor.ImplementationType == typeof(CrawlerRequestLogMiddlewareRegistration));
    }

    private sealed class TestHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
