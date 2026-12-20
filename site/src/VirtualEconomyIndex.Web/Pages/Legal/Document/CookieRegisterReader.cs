using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>
/// Reads <c>legal/cookie-register.json</c> under the content folder (<see cref="ContentOptions.RootDirectory"/>). The file
/// is read when a legal page's body is built, and the body is cached with the page, so the file is not read per request.
/// </summary>
public sealed partial class CookieRegisterReader(
    IOptions<ContentOptions> options,
    IHostEnvironment environment,
    ILogger<CookieRegisterReader> logger) : ICookieRegisterReader
{
    /// <summary>The file, relative to the content folder.</summary>
    public const string RelativeFilePath = "legal/cookie-register.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async ValueTask<IReadOnlyList<CookieRegisterEntry>?> ReadAsync(CancellationToken cancellationToken)
    {
        var rootDirectory = ContentRootDirectoryLocator.Locate(options.Value, environment);
        var filePath = Path.Combine(rootDirectory, RelativeFilePath.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(filePath))
        {
            LogMissingFile(filePath);
            return null;
        }

        try
        {
            var text = await File.ReadAllTextAsync(filePath, cancellationToken);
            var entries = JsonSerializer.Deserialize<List<CookieRegisterEntry>>(text, JsonOptions);
            if (entries is null)
            {
                LogUnreadableFile(filePath, "The file holds no list.");
                return null;
            }

            return entries;
        }
        catch (JsonException exception)
        {
            LogUnreadableFile(filePath, exception.Message);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The cookie register {FilePath} is missing; the cookie table is left out.")]
    private partial void LogMissingFile(string filePath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The cookie register {FilePath} cannot be read; the cookie table is left out: {Problem}")]
    private partial void LogUnreadableFile(string filePath, string problem);
}
