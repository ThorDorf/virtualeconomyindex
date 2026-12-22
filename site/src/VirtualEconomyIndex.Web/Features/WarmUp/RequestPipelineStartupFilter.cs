namespace VirtualEconomyIndex.Web.Features.WarmUp;

/// <summary>Hands the pipeline to <see cref="RequestPipeline"/> while it is built; it adds nothing to a request.</summary>
public sealed class RequestPipelineStartupFilter(RequestPipeline requestPipeline) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return application =>
        {
            application.Use(requestPipeline.Keep);
            next(application);
        };
    }
}
