using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>Places <see cref="ApiKeyMiddleware"/> before everything else in the pipeline.</summary>
internal sealed class ApiKeyStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => application =>
    {
        application.UseMiddleware<ApiKeyMiddleware>();
        next(application);
    };
}
