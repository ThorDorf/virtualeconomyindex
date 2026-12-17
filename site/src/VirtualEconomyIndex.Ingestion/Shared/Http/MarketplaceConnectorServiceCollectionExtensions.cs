using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Registers connectors and their named <see cref="HttpClient"/> (architecture section 5.1). Handler order, outermost
/// first: <see cref="ConnectorPauseHandler"/>, the resilience handler, <see cref="RateLimitingHandler"/>, then a
/// <see cref="SocketsHttpHandler"/> with automatic decompression.
/// </summary>
public static class MarketplaceConnectorServiceCollectionExtensions
{
    private const string ResilienceHandlerName = "ConnectorResilience";

    private static readonly HashSet<HttpStatusCode> RetriedStatusCodes =
    [
        HttpStatusCode.RequestTimeout,
        HttpStatusCode.InternalServerError,
        HttpStatusCode.BadGateway,
        HttpStatusCode.ServiceUnavailable,
        HttpStatusCode.GatewayTimeout,
    ];

    /// <summary>
    /// Binds <c>Connectors:&lt;name&gt;</c> as named <see cref="ConnectorOptions"/>, registers the connector as a
    /// singleton and as <see cref="IMarketplaceConnector"/>, and builds its named client with
    /// <see cref="AddConnectorHttpClient"/>.
    /// </summary>
    public static IServiceCollection AddMarketplaceConnector<TConnector>(this IServiceCollection services, IConfiguration configuration)
        where TConnector : class, IMarketplaceConnector, INamedConnector
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, TConnector.StaticConnectorName);
        services.TryAddSingleton<TConnector>();
        services.AddSingleton<IMarketplaceConnector>(serviceProvider => serviceProvider.GetRequiredService<TConnector>());
        return services;
    }

    /// <summary>
    /// Binds <c>Connectors:&lt;connectorName&gt;</c> as named <see cref="ConnectorOptions"/> with validation on start
    /// and adds the named client: base address from the options, <c>User-Agent</c> from <c>Ingestion:UserAgent</c>,
    /// pause, resilience and rate limit handlers, and automatic decompression. Source clients that are not
    /// marketplaces call this directly.
    /// </summary>
    public static IHttpClientBuilder AddConnectorHttpClient(this IServiceCollection services, IConfiguration configuration, string connectorName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorName);

        AddSharedServices(services, configuration);

        services.AddOptions<ConnectorOptions>(connectorName)
            .Bind(configuration.GetSection($"Connectors:{connectorName}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        IHttpClientBuilder builder = services.AddHttpClient(connectorName)
            .ConfigureHttpClient((serviceProvider, client) =>
            {
                ConnectorOptions options = serviceProvider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(connectorName);
                IngestionOptions ingestionOptions = serviceProvider.GetRequiredService<IOptions<IngestionOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseAddress, UriKind.Absolute);
                client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", ingestionOptions.UserAgent);

                // The resilience handler's total timeout is the only request timeout.
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
            })
            .AddHttpMessageHandler(serviceProvider => new ConnectorPauseHandler(
                connectorName,
                serviceProvider.GetRequiredService<ConnectorPauseRegistry>(),
                serviceProvider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>(),
                serviceProvider.GetRequiredService<TimeProvider>(),
                serviceProvider.GetRequiredService<ILogger<ConnectorPauseHandler>>()));

        builder.AddResilienceHandler(ResilienceHandlerName, (pipeline, context) =>
        {
            ConnectorResilienceOptions resilience = context.ServiceProvider
                .GetRequiredService<IOptions<IngestionOptions>>().Value.Resilience;
            ConfigureResiliencePipeline(pipeline, resilience);
        });

        builder.AddHttpMessageHandler(serviceProvider => new RateLimitingHandler(
            connectorName,
            serviceProvider.GetRequiredService<ConnectorRateLimiterRegistry>()));

        return builder;
    }

    private static void AddSharedServices(IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(ConnectorPauseRegistry)))
        {
            return;
        }

        services.AddOptions<IngestionOptions>()
            .Bind(configuration.GetSection(IngestionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ConnectorPauseRegistry>();
        services.TryAddSingleton<ConnectorRateLimiterRegistry>();
    }

    private static void ConfigureResiliencePipeline(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, ConnectorResilienceOptions resilience)
    {
        pipeline
            .AddTimeout(new HttpTimeoutStrategyOptions
            {
                Name = "TotalTimeout",
                Timeout = TimeSpan.FromSeconds(resilience.TotalTimeoutSeconds),
            })
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = resilience.MaximumRetryAttempts,
                Delay = TimeSpan.FromSeconds(resilience.RetryBaseDelaySeconds),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldRetryAfterHeader = true,
                ShouldHandle = arguments => ValueTask.FromResult(IsTransientFailure(arguments.Outcome)),
            })
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = resilience.CircuitBreakerFailureRatio,
                SamplingDuration = TimeSpan.FromSeconds(resilience.CircuitBreakerSamplingDurationSeconds),
                MinimumThroughput = resilience.CircuitBreakerMinimumThroughput,
                BreakDuration = TimeSpan.FromSeconds(resilience.CircuitBreakerBreakDurationSeconds),
                ShouldHandle = arguments => ValueTask.FromResult(IsTransientFailure(arguments.Outcome)),
            })
            .AddTimeout(new HttpTimeoutStrategyOptions
            {
                Name = "AttemptTimeout",
                Timeout = TimeSpan.FromSeconds(resilience.AttemptTimeoutSeconds),
            });
    }

    /// <summary>HTTP 408, 500, 502, 503, 504 and <see cref="HttpRequestException"/>; never 429 or 403.</summary>
    internal static bool IsTransientFailure(Outcome<HttpResponseMessage> outcome) =>
        outcome.Exception is HttpRequestException
        || (outcome.Result is { } response && RetriedStatusCodes.Contains(response.StatusCode));
}
