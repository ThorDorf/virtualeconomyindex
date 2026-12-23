using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Features.Content.Validation;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Press;

/// <summary>The site with real files of the repository's <c>content/</c> folder published, so that the texts are tested with the pages.</summary>
internal sealed class PublishedContentHost : IDisposable
{
    private readonly HostingWebApplicationFactory factory;

    private PublishedContentHost(string connectionString)
    {
        factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Content:RootDirectory"] = ContentFolderLocator.ContentDirectory,
        });
    }

    /// <param name="fixture">The sample database.</param>
    /// <param name="pages">The content type, the file below <c>content/</c> and the address of each page.</param>
    public static async Task<PublishedContentHost> CreateAsync(DatabaseFixture fixture, params (string ContentType, string File, string UrlPath)[] pages)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        foreach (var (contentType, file, urlPath) in pages)
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
                + "VALUES (@now, @contentType, @sourcePath, @urlPath, 'Title', 'Description', 'editorial-team', NULL, NULL, NULL, '2026-12-22', '2026-12-22', 0, @hash)";
            command.Parameters.AddWithValue("@now", DatabaseFixture.SampleNowUtc);
            command.Parameters.AddWithValue("@contentType", contentType);
            command.Parameters.AddWithValue("@sourcePath", "content/" + file);
            command.Parameters.AddWithValue("@urlPath", urlPath);
            command.Parameters.AddWithValue("@hash", new string('a', 64));
            await command.ExecuteNonQueryAsync();
        }

        return new PublishedContentHost(fixture.ConnectionString);
    }

    public HttpClient CreateClient() => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public void Dispose() => factory.Dispose();
}
