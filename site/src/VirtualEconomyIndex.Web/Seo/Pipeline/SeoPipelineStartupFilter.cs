namespace VirtualEconomyIndex.Web.Seo.Pipeline;

/// <summary>
/// Adds every <see cref="ISeoMiddlewareRegistration"/> in ascending <see cref="ISeoMiddlewareRegistration.Order"/>,
/// before everything <c>Program.cs</c> adds.
/// </summary>
public sealed class SeoPipelineStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return application =>
        {
            var registrations = application.ApplicationServices
                .GetServices<ISeoMiddlewareRegistration>()
                .OrderBy(registration => registration.Order);
            foreach (var registration in registrations)
            {
                registration.Configure(application);
            }

            next(application);
        };
    }
}
