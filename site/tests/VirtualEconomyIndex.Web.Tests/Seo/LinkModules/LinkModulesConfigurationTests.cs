using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Tests.Seo.LinkModules;

public sealed class LinkModulesConfigurationTests
{
    [Fact]
    public void The_fragment_binds_and_holds_the_playbook_maximums()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoLinkModules.json");
        if (!File.Exists(path))
        {
            path = Path.Combine(FindRepositoryRoot(), "site", "src", "VirtualEconomyIndex.Web", "Configuration", "Web.SeoLinkModules.json");
        }

        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(path).Build();
        using ServiceProvider provider = new ServiceCollection().AddLogging().AddSeoLinkModules(configuration).BuildServiceProvider();

        LinkModuleOptions options = provider.GetRequiredService<IOptions<LinkModuleOptions>>().Value;

        Assert.Equal(2, options.MinimumCandidates);
        Assert.Equal(5, options.MaximumGlossaryLinksPerPage);
        Assert.Equal(6, options.Maximums["Item:SameCollection"]);
        Assert.Equal(6, options.Maximums["Item:SameWeapon"]);
        Assert.Equal(6, options.Maximums["Item:SamePriceBand"]);
        Assert.Equal(4, options.Maximums["Item:CategoryMovers"]);
        Assert.Equal(3, options.Maximums["Item:ParentCases"]);
        Assert.Equal(10, options.Maximums["Home:TopMovers"]);
        Assert.NotNull(provider.GetRequiredService<ILinkModuleBuilder>());
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "site")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
