using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

public sealed class ContentShortCodesRegistrationTests
{
    private static readonly string[] SpecificationNames =
    [
        "price", "lowest-ask", "change", "case-price", "case-expected-value", "case-return", "key-price",
        "index-value", "index-change", "index-base-date", "market-capitalisation", "fee", "fee-checked", "count",
        "statistic", "first-observation-date", "as-of", "marketplace-link", "chart", "table", "items", "figure", "stattrak", "training",
    ];

    [Fact]
    public void The_configuration_fragment_lists_every_code_name_of_the_content_guide_plus_the_two_legal_page_codes()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(FindFile("Configuration/Web.ContentShortCodes.json")).Build();

        var options = configuration.GetSection(ShortCodeOptions.SectionName).Get<ShortCodeOptions>()!;

        Assert.Equal([.. SpecificationNames, "cookie-register", "user-agent"], options.KnownNames);
    }

    [Fact]
    public void The_module_registers_a_scoped_body_builder_and_binds_the_known_names()
    {
        using var provider = Build(new Dictionary<string, string?> { ["Content:ShortCodes:KnownNames:0"] = "price" });

        var descriptor = Assert.Single(CreateServices(new Dictionary<string, string?>()), service => service.ServiceType == typeof(IContentBodyBuilder));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(ContentBodyBuilder), descriptor.ImplementationType);
        Assert.Equal(["price"], provider.GetRequiredService<IOptions<ShortCodeOptions>>().Value.KnownNames);
    }

    [Fact]
    public void An_empty_list_of_known_names_fails_validation()
    {
        using var provider = Build(new Dictionary<string, string?>());

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ShortCodeOptions>>().Value);
    }

    private static ServiceProvider Build(Dictionary<string, string?> settings) => CreateServices(settings).BuildServiceProvider();

    private static ServiceCollection CreateServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        new ContentShortCodesModule().Register(services, configuration, new TestHostEnvironment());
        return services;
    }

    private static string FindFile(string relativePath)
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

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
