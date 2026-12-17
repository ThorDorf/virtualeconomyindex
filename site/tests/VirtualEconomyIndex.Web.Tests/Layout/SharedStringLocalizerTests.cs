using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Tests.Layout;

public sealed class SharedStringLocalizerTests
{
    [Theory]
    [InlineData("SkipToMainContent", "Skip to main content")]
    [InlineData("TitleSuffix", " | Virtual Economy Index")]
    [InlineData("SidebarLabel", "Sidebar")]
    [InlineData("SiteName", "Virtual Economy Index")]
    public void Reads_every_key_of_the_shared_resource_file(string key, string expected)
    {
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        try
        {
            var text = new SharedStringLocalizer(NullLoggerFactory.Instance)[key];

            Assert.False(text.ResourceNotFound, $"{key} was not found in {text.SearchedLocation}.");
            Assert.Equal(expected, text.Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public void Resolves_the_embedded_name_of_the_shared_resource_file()
    {
        var baseName = SharedStringLocalizer.ResolveBaseName(typeof(Shared).Assembly);

        Assert.True(
            baseName is "VirtualEconomyIndex.Web.Resources.Shared" or "VirtualEconomyIndex.Web.Shared",
            $"Unexpected resource name {baseName}.");
    }

    [Fact]
    public void The_layout_registers_it_for_the_shared_marker_type()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLayout(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        Assert.IsType<SharedStringLocalizer>(provider.GetRequiredService<IStringLocalizer<Shared>>());
    }
}
