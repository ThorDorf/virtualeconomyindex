using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Crawlers;
using VirtualEconomyIndex.Web.Seo.CrawlerLogging;
using VirtualEconomyIndex.Web.Seo.Pipeline;
using VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerLogging;

[Collection("CrawlerRequestLogMeter")]
public sealed class CrawlerLoggingRegistrationTests
{
    [Fact]
    public void The_shipped_crawler_list_names_Googlebot_Bingbot_and_every_retrieval_and_training_crawler()
    {
        var crawlers = CrawlerListFragment.Bind().Crawlers;
        var robots = new ConfigurationBuilder()
            .AddJsonFile(CrawlerFragments.Path("Web.SeoRobots.json"))
            .Build()
            .GetSection("Robots");

        Assert.Contains("Googlebot", crawlers.Keys);
        Assert.Contains("Bingbot", crawlers.Keys);
        foreach (var token in robots.GetSection("RetrievalCrawlers").Get<string[]>()!.Concat(robots.GetSection("TrainingCrawlers").Get<string[]>()!))
        {
            Assert.Equal(token, crawlers[token].UserAgentToken);
        }
    }

    [Fact]
    public void The_shipped_crawler_request_log_section_holds_no_crawler_list()
    {
        var section = CrawlerListFragment.Load().GetSection(CrawlerRequestLogOptions.SectionName);
        var options = new CrawlerRequestLogOptions();
        section.Bind(options);

        Assert.DoesNotContain(section.GetChildren(), child => child.Key == "Crawlers");
        Assert.True(options.Enabled);
    }

    [Fact]
    public async Task A_configuration_with_only_the_shared_crawler_list_logs_a_Googlebot_request()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["CrawlerLogs:Crawlers:Googlebot:UserAgentToken"] = "Googlebot",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSeoCrawlerLogging(configuration);
        using var provider = services.BuildServiceProvider();

        var logger = new CapturingCrawlerLogger<CrawlerRequestLogMiddleware>();
        var middleware = new CrawlerRequestLogMiddleware(
            _ => Task.CompletedTask,
            provider.GetRequiredService<CrawlerUserAgentClassifier>(),
            provider.GetRequiredService<IOptions<CrawlerRequestLogOptions>>(),
            logger);
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Request.Path = "/";
        context.Request.Headers["User-Agent"] = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("Googlebot", entry.Values["CrawlerName"]);
        Assert.Equal(LogLevel.Information, entry.Level);
    }

    [Fact]
    public void The_module_registers_the_middleware_registration_once()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["CrawlerLogs:Crawlers:Googlebot:UserAgentToken"] = "Googlebot",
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
