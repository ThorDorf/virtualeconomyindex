using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PageSupportModuleTests
{
    [Fact]
    public async Task The_module_registers_the_section_host_for_any_context_as_a_scoped_service()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        new PageSupportModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());
        services.AddScoped<IPageSection<ModuleContext>, ModuleSection>();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        await using var scope = provider.CreateAsyncScope();
        var loader = scope.ServiceProvider.GetRequiredService<IPageSectionLoader<ModuleContext>>();
        var sections = await loader.LoadAsync(new ModuleContext(), CancellationToken.None);

        Assert.IsType<PageSectionLoader<ModuleContext>>(loader);
        Assert.Same(loader, scope.ServiceProvider.GetRequiredService<IPageSectionLoader<ModuleContext>>());
        Assert.Equal("module section", Assert.Single(sections).Model);
    }

    public sealed record ModuleContext;

    private sealed class ModuleSection : IPageSection<ModuleContext>
    {
        public int Order => 100;

        public string PartialPath => "~/Pages/Testing/_Module.cshtml";

        public ValueTask<object?> BuildModelAsync(ModuleContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<object?>("module section");
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "VirtualEconomyIndex.Web";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
