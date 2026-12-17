namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>Writes one entry to <c>application_log</c>. Called only by the consumer task of <see cref="ApplicationLogLoggerProvider"/>.</summary>
public interface IApplicationLogWriter
{
    Task WriteAsync(ApplicationLogEntry entry, CancellationToken cancellationToken);
}
