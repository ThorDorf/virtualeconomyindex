namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// The first middleware of every request, before anything <c>Program.cs</c> adds: forwarded headers (trusted only from
/// <c>ForwardedHeaders:KnownNetworks</c>), the exception handler <c>/errors/500/</c> and the status code pages
/// <c>/errors/{0}/</c> (architecture section 3.7). The error pages themselves belong to workstream DES.
/// </summary>
public sealed class HostPipelineStartupFilter : IStartupFilter
{
    public const string ExceptionHandlerPath = "/errors/500/";

    public const string StatusCodePagePathFormat = "/errors/{0}/";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return application =>
        {
            application.UseForwardedHeaders();
            application.UseExceptionHandler(ExceptionHandlerPath);
            application.UseStatusCodePagesWithReExecute(StatusCodePagePathFormat);
            next(application);
        };
    }
}
