using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Tests.Seo.Pipeline;

public sealed class SeoPipelineStartupFilterTests
{
    [Fact]
    public void Registrations_are_configured_in_ascending_order_before_the_rest_of_the_pipeline()
    {
        var calls = new List<string>();
        var services = new ServiceCollection();
        services.AddSingleton<ISeoMiddlewareRegistration>(new RecordingRegistration(300, calls));
        services.AddSingleton<ISeoMiddlewareRegistration>(new RecordingRegistration(100, calls));
        services.AddSingleton<ISeoMiddlewareRegistration>(new RecordingRegistration(200, calls));
        using var provider = services.BuildServiceProvider();
        var application = new ApplicationBuilder(provider);

        var configure = new SeoPipelineStartupFilter().Configure(_ => calls.Add("next"));
        configure(application);

        Assert.Equal(["100", "200", "300", "next"], calls);
    }

    [Fact]
    public void Without_registrations_only_the_rest_of_the_pipeline_is_configured()
    {
        var calls = new List<string>();
        using var provider = new ServiceCollection().BuildServiceProvider();

        new SeoPipelineStartupFilter().Configure(_ => calls.Add("next"))(new ApplicationBuilder(provider));

        Assert.Equal(["next"], calls);
    }

    private sealed class RecordingRegistration(int order, List<string> calls) : ISeoMiddlewareRegistration
    {
        public int Order => order;

        public void Configure(IApplicationBuilder application) =>
            calls.Add(order.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
