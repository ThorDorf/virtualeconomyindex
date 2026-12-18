using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FrontMatter;

public sealed class ContentFrontMatterRegistrationTests
{
    [Fact]
    public void The_module_registers_the_parser_and_validator_with_default_limits()
    {
        using var provider = Build(new Dictionary<string, string?>());

        Assert.IsType<ContentFileParser>(provider.GetRequiredService<IContentFileParser>());
        Assert.IsType<ContentFrontMatterValidator>(provider.GetRequiredService<IContentFrontMatterValidator>());
        var options = provider.GetRequiredService<IOptions<ContentFrontMatterOptions>>().Value;
        Assert.Equal(60, options.TitleMaximumLength);
        Assert.Equal(120, options.DescriptionMinimumLength);
        Assert.Equal(155, options.DescriptionMaximumLength);
    }

    [Fact]
    public void The_limits_are_bound_from_configuration()
    {
        using var provider = Build(new Dictionary<string, string?> { ["Content:FrontMatter:TitleMaximumLength"] = "42" });

        Assert.Equal(42, provider.GetRequiredService<IOptions<ContentFrontMatterOptions>>().Value.TitleMaximumLength);
    }

    [Fact]
    public void An_invalid_limit_fails_validation()
    {
        using var provider = Build(new Dictionary<string, string?> { ["Content:FrontMatter:TitleMaximumLength"] = "0" });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ContentFrontMatterOptions>>().Value);
    }

    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        new ContentFrontMatterModule().Register(services, configuration, new TestHostEnvironment());
        return services.BuildServiceProvider();
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
