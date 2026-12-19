using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;

/// <summary>
/// Maps <c>GET /data/exchange-rates.json</c>, the rates the currency selector converts with. Public, never sets a cookie,
/// output-cached for <c>MaximumAgeSeconds</c> under the <c>exchange-rates</c> tag. It is not switched off with
/// <c>Features:CurrencySelector</c>, which only hides the control.
/// </summary>
public sealed class ExchangeRatesEndpointModule : IFeatureModule, IEndpointModule
{
    public const string Path = "/data/exchange-rates.json";
    public const string ContentType = "application/json";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddExchangeRatesEndpoint(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var maximumAgeSeconds = endpoints.ServiceProvider
            .GetRequiredService<IOptions<ExchangeRatesEndpointOptions>>().Value.MaximumAgeSeconds;
        var cacheControl = $"public, max-age={maximumAgeSeconds}, s-maxage={maximumAgeSeconds}";

        endpoints
            .MapGet(Path, async (IExchangeRatesQuery query, HttpContext context, CancellationToken cancellationToken) =>
            {
                var rates = await query.GetAsync(cancellationToken);
                context.Response.Headers.CacheControl = cacheControl;
                return Results.Bytes(ExchangeRatesJsonWriter.Write(rates), ContentType);
            })
            .CacheOutput(policy => policy
                .Expire(TimeSpan.FromSeconds(maximumAgeSeconds))
                .Tag(CacheTags.ExchangeRates))
            .WithDisplayName("Exchange rates");
    }
}
