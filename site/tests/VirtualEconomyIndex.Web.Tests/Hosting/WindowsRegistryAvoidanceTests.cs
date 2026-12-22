using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Hosting;
using VirtualEconomyIndex.Web.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>The site starts and calls out without the Windows registry.</summary>
public sealed class WindowsRegistryAvoidanceTests
{
    /// <summary>Fails when a framework update renames the service, which would silently bring the registry read back.</summary>
    private static readonly Type ResolverType = typeof(IDataProtectionBuilder).Assembly
        .GetType(WindowsRegistryAvoidance.RegistryPolicyResolverTypeName, throwOnError: true)!;

    [Fact]
    public void Data_protection_works_without_the_registry_policy()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        AddThrowingResolver(services);

        services.RemoveDataProtectionRegistryPolicy();

        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == ResolverType);
        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.AuthenticatedEncryptorConfiguration);
    }

    [Fact]
    public void Data_protection_reads_the_policy_when_the_service_stays()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        AddThrowingResolver(services);

        using var provider = services.BuildServiceProvider();

        Assert.Throws<FileNotFoundException>(() => provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value);
    }

    [Fact]
    public void The_host_registers_no_registry_policy_and_drops_the_default_log_providers()
    {
        var builder = WebApplication.CreateBuilder();
        // Stands in for the Windows event log provider, which CreateBuilder adds on Windows only.
        builder.Logging.AddProvider(NullLoggerProvider.Instance);
        builder.AddWebHostServices();
        builder.AddVirtualEconomyIndexHostDefaults();

        Assert.DoesNotContain(builder.Services, descriptor => descriptor.ServiceType == ResolverType);
        Assert.DoesNotContain(builder.Services, descriptor => descriptor.ImplementationInstance is NullLoggerProvider);
    }

    [Fact]
    public void An_empty_web_proxy_means_a_direct_connection()
    {
        Assert.True(new WebProxy().IsBypassed(new Uri("https://example.com/")));
    }

    private static void AddThrowingResolver(ServiceCollection services) =>
        services.AddSingleton(ResolverType, _ => throw new FileNotFoundException("Microsoft.Win32.Registry"));
}
