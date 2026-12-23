using System.Diagnostics;
using System.Globalization;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Web.Features.ServerTiming;

/// <summary>
/// Writes the <c>Server-Timing</c> header of every page: the whole time on the server and the part the database took. It is how
/// the speed of the live site is measured from outside; a page from the output cache shows no statements.
/// </summary>
public sealed class ServerTimingStartupFilter : IStartupFilter
{
    private const string HeaderName = "Server-Timing";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return application =>
        {
            application.Use(async (context, following) =>
            {
                var start = Stopwatch.GetTimestamp();
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers[HeaderName] = Format(Stopwatch.GetElapsedTime(start), DatabaseTimes.Of(context.RequestServices.GetRequiredService<VirtualEconomyIndexDbContext>()));
                    return Task.CompletedTask;
                });
                await following(context);
            });
            next(application);
        };
    }

    private static string Format(TimeSpan total, DatabaseTimes database) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"total;dur={total.TotalMilliseconds:0}, connect;dur={database.Connecting.TotalMilliseconds:0}, answer;dur={database.Answering.TotalMilliseconds:0};desc=\"{database.Statements} statements\", read;dur={database.Reading.TotalMilliseconds:0}");
}
