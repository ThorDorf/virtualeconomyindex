using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;

/// <summary>The <c>PublicData:ExchangeRates</c> configuration section, with its defaults in <c>Configuration/Web.ExchangeRatesEndpoint.json</c>.</summary>
public sealed class ExchangeRatesEndpointOptions
{
    public const string SectionName = "PublicData:ExchangeRates";

    /// <summary>The browser and shared cache lifetime of <c>/data/exchange-rates.json</c>, and the output cache duration (DATA-7).</summary>
    [Range(1, int.MaxValue)]
    public int MaximumAgeSeconds { get; set; }
}
