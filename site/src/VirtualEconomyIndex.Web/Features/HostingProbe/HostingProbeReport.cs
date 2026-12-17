using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>
/// Collects the lines of the hosting probe (task OPS-021). Every check catches its own failure and prints the error text
/// instead, so one closed door (the database, the network, a read-only folder) never hides the other answers.
/// </summary>
public sealed class HostingProbeReport(
    IOptions<HostingProbeOptions> options,
    IHostEnvironment environment,
    IServer server,
    IHttpClientFactory httpClientFactory,
    MySqlDataSource dataSource)
{
    private const double BytesPerMegabyte = 1024 * 1024;

    private const string ErrorPrefix = "error: ";

    private const string InServerTypeName = "IISHttpServer";

    private const string OutOfProcessTokenVariable = "ASPNETCORE_TOKEN";

    private const string TemporaryTableName = "hosting_probe_rows";

    private const string ServerSettingsStatement =
        "SELECT VERSION(), @@local_infile, @@max_connections, @@max_user_connections, @@max_allowed_packet, @@time_zone";

    private const string DatabaseSizeStatement =
        "SELECT DATABASE(), COUNT(*), COALESCE(SUM(data_length + index_length), 0) FROM information_schema.tables WHERE table_schema = DATABASE()";

    private const string CreateTemporaryTableStatement =
        "CREATE TEMPORARY TABLE " + TemporaryTableName + " (row_key INT NOT NULL PRIMARY KEY, row_value INT NOT NULL)";

    private const string DropTemporaryTableStatement = "DROP TEMPORARY TABLE IF EXISTS " + TemporaryTableName;

    private readonly HostingProbeOptions settings = options.Value;

    public async Task<IReadOnlyList<string>> CreateAsync(HttpContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var lines = new List<string>
        {
            Line(HostingProbeLabels.Process, DescribeProcess()),
            Line(HostingProbeLabels.HostingModel, DescribeHostingModel()),
            Line(HostingProbeLabels.WorkingSet, FormatMegabytes(Environment.WorkingSet)),
            Line(HostingProbeLabels.AppDataWritable, await CheckAppDataAsync(cancellationToken).ConfigureAwait(false)),
        };

        lines.AddRange(await CreateDatabaseLinesAsync(cancellationToken).ConfigureAwait(false));

        foreach (var url in settings.EffectiveOutboundUrls)
        {
            lines.Add(Line($"{HostingProbeLabels.OutboundHttps} {url}", await CallOutboundAsync(url, cancellationToken).ConfigureAwait(false)));
        }

        lines.Add(Line(HostingProbeLabels.ClientAddress, DescribeClientAddress(context)));
        return lines;
    }

    private static string Line(string label, string value) => $"{label}: {value}";

    private static string DescribeProcess()
    {
        var bitness = Environment.Is64BitProcess ? "64-bit" : "32-bit";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{bitness} ({RuntimeInformation.ProcessArchitecture}), {RuntimeInformation.FrameworkDescription}, runtime identifier {RuntimeInformation.RuntimeIdentifier}, {RuntimeInformation.OSDescription}");
    }

    private string DescribeHostingModel()
    {
        var serverTypeName = server.GetType().Name;
        using var process = Process.GetCurrentProcess();
        var model = serverTypeName.Contains(InServerTypeName, StringComparison.Ordinal)
            ? "in process"
            : string.IsNullOrEmpty(Environment.GetEnvironmentVariable(OutOfProcessTokenVariable))
                ? "not under IIS"
                : "out of process (behind the ASP.NET Core Module)";
        return $"{model} (server {serverTypeName}, process {process.ProcessName})";
    }

    private async Task<string> CheckAppDataAsync(CancellationToken cancellationToken)
    {
        var directory = Path.GetFullPath(settings.AppDataDirectory, environment.ContentRootPath);
        try
        {
            Directory.CreateDirectory(directory);
            var filePath = Path.Combine(directory, $"hosting-probe-{Guid.NewGuid():N}.tmp");
            await File.WriteAllTextAsync(filePath, "hosting probe", cancellationToken).ConfigureAwait(false);
            File.Delete(filePath);
            return $"yes (created and deleted a file in {directory})";
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return $"no ({directory}): {Describe(exception)}";
        }
    }

    private async Task<IReadOnlyList<string>> CreateDatabaseLinesAsync(CancellationToken cancellationToken)
    {
        MySqlConnection connection;
        try
        {
            connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var error = ErrorPrefix + Describe(exception);
            return
            [
                Line(HostingProbeLabels.MySqlServer, error),
                Line(HostingProbeLabels.DatabaseSize, error),
                Line(HostingProbeLabels.RoundTripMedian, error),
                Line(HostingProbeLabels.BulkInsert, error),
            ];
        }

        await using (connection.ConfigureAwait(false))
        {
            return
            [
                Line(HostingProbeLabels.MySqlServer, await RunCheckAsync(() => ReadServerSettingsAsync(connection, cancellationToken), cancellationToken).ConfigureAwait(false)),
                Line(HostingProbeLabels.DatabaseSize, await RunCheckAsync(() => ReadDatabaseSizeAsync(connection, cancellationToken), cancellationToken).ConfigureAwait(false)),
                Line(HostingProbeLabels.RoundTripMedian, await RunCheckAsync(() => MeasureRoundTripsAsync(connection, cancellationToken), cancellationToken).ConfigureAwait(false)),
                Line(HostingProbeLabels.BulkInsert, await RunCheckAsync(() => MeasureBulkInsertAsync(connection, cancellationToken), cancellationToken).ConfigureAwait(false)),
            ];
        }
    }

    private static async Task<string> RunCheckAsync(Func<Task<string>> check, CancellationToken cancellationToken)
    {
        try
        {
            return await check().ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return ErrorPrefix + Describe(exception);
        }
    }

    private static async Task<string> ReadServerSettingsAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(ServerSettingsStatement, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"version {reader.GetValue(0)}, local_infile {reader.GetValue(1)}, max_connections {reader.GetValue(2)}, max_user_connections {reader.GetValue(3)}, max_allowed_packet {reader.GetValue(4)} bytes, time_zone {reader.GetValue(5)}");
    }

    private static async Task<string> ReadDatabaseSizeAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(DatabaseSizeStatement, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        var databaseName = reader.IsDBNull(0) ? "none" : reader.GetString(0);
        var tableCount = Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture);
        var bytes = Convert.ToDouble(reader.GetValue(2), CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"{FormatMegabytes(bytes)} in {tableCount} tables (database {databaseName})");
    }

    private async Task<string> MeasureRoundTripsAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand("SELECT 1", connection);
        var milliseconds = new List<double>(settings.RoundTripCount);
        for (var roundTrip = 0; roundTrip < settings.RoundTripCount; roundTrip++)
        {
            var started = Stopwatch.GetTimestamp();
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            milliseconds.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{FormatMilliseconds(Median(milliseconds))} ({milliseconds.Count} round trips, fastest {FormatMilliseconds(milliseconds.Min())}, slowest {FormatMilliseconds(milliseconds.Max())})");
    }

    private async Task<string> MeasureBulkInsertAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        await using (var create = new MySqlCommand(CreateTemporaryTableStatement, connection))
        {
            await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        try
        {
            await using var insert = CreateBulkInsertCommand(connection, settings.InsertRowCount);
            var started = Stopwatch.GetTimestamp();
            var affectedRows = await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"succeeded, {settings.InsertRowCount} rows into a temporary table in {FormatMilliseconds(elapsed)} ({affectedRows} rows affected)");
        }
        finally
        {
            await using var drop = new MySqlCommand(DropTemporaryTableStatement, connection);
            await drop.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <summary>One statement, <paramref name="rowCount"/> rows, every value a parameter (decision TECH-3).</summary>
    internal static MySqlCommand CreateBulkInsertCommand(MySqlConnection? connection, int rowCount)
    {
        var command = new MySqlCommand { Connection = connection };
        var text = new System.Text.StringBuilder("INSERT INTO " + TemporaryTableName + " (row_key, row_value) VALUES ");
        for (var row = 0; row < rowCount; row++)
        {
            if (row > 0)
            {
                text.Append(", ");
            }

            text.Append(CultureInfo.InvariantCulture, $"(@key{row}, @value{row})");
            command.Parameters.AddWithValue($"@key{row}", row);
            command.Parameters.AddWithValue($"@value{row}", row);
        }

        text.Append(" AS new_rows ON DUPLICATE KEY UPDATE row_value = new_rows.row_value");
#pragma warning disable CA2100 // The statement holds only constant text and parameter names; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    private async Task<string> CallOutboundAsync(string url, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(HostingProbeServiceCollectionExtensions.HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(settings.OutboundTimeoutSeconds);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(url, UriKind.Absolute));
        request.Headers.TryAddWithoutValidation(HeaderNames.UserAgent, settings.OutboundUserAgent);

        var started = Stopwatch.GetTimestamp();
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            return string.Create(CultureInfo.InvariantCulture, $"{(int)response.StatusCode} {response.ReasonPhrase} in {FormatMilliseconds(elapsed)}");
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            return string.Create(CultureInfo.InvariantCulture, $"{ErrorPrefix}{Describe(exception)} after {FormatMilliseconds(elapsed)}");
        }
    }

    private static string DescribeClientAddress(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress?.ToString() ?? "none";
        return $"{address} (X-Forwarded-For header: {HeaderValue(context, "X-Forwarded-For")}; X-Original-For header: {HeaderValue(context, "X-Original-For")})";
    }

    private static string HeaderValue(HttpContext context, string headerName)
    {
        var value = context.Request.Headers[headerName].ToString();
        return string.IsNullOrEmpty(value) ? "none" : OneLine(value);
    }

    internal static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private static string Describe(Exception exception)
    {
        var description = $"{exception.GetType().Name}: {exception.Message}";
        if (exception.InnerException is { } inner)
        {
            description += $" ({inner.GetType().Name}: {inner.Message})";
        }

        return OneLine(description);
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ");

    private static string FormatMegabytes(double bytes) => string.Create(CultureInfo.InvariantCulture, $"{bytes / BytesPerMegabyte:0.0} MB");

    private static string FormatMilliseconds(double milliseconds) => string.Create(CultureInfo.InvariantCulture, $"{milliseconds:0.00} ms");
}
