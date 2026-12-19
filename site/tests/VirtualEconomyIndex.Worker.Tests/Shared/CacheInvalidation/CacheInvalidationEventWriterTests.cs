using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.Tests.CacheInvalidation;

public sealed class CacheInvalidationEventWriterTests
{
    private static readonly DateTime CreatedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // A data source that is never opened: these tests must not reach a database.
    private static CacheInvalidationEventWriter CreateWriter(TimeProvider timeProvider)
    {
        var dataSource = new MySqlDataSourceBuilder("Server=127.0.0.1;Port=1;Database=unused;User ID=unused;Password=unused;").Build();
        return new CacheInvalidationEventWriter(dataSource, timeProvider, NullLogger<CacheInvalidationEventWriter>.Instance);
    }

    [Fact]
    public void Three_tags_give_three_value_tuples_in_one_statement()
    {
        var tags = CacheInvalidationEventWriter.DistinctValidTags([CacheTags.Home, CacheTags.Content, CacheTags.Sitemap]);

        using var connection = new MySqlConnection();
        using var command = CacheInvalidationEventWriter.BuildCommand(connection, tags, purgesEdge: false, CreatedAtUtc);

        Assert.Equal(3, tags.Count);
        Assert.Equal(1, command.CommandText.Split("INSERT INTO").Length - 1);
        Assert.Equal(3, command.CommandText.Split("@purgesEdge, @createdAtUtc)").Length - 1);
        Assert.Equal(5, command.Parameters.Count);
    }

    [Fact]
    public void Statement_holds_no_tag_text_only_parameters()
    {
        var tags = CacheInvalidationEventWriter.DistinctValidTags([CacheTags.Home, CacheTags.Item(42)]);

        using var connection = new MySqlConnection();
        using var command = CacheInvalidationEventWriter.BuildCommand(connection, tags, purgesEdge: true, CreatedAtUtc);

        Assert.DoesNotContain("home", command.CommandText, StringComparison.Ordinal);
        Assert.DoesNotContain("item:42", command.CommandText, StringComparison.Ordinal);
        Assert.Equal("home", command.Parameters["@tag0"].Value);
        Assert.Equal("item:42", command.Parameters["@tag1"].Value);
    }

    [Fact]
    public void Purges_edge_and_creation_time_are_stored_as_parameters()
    {
        var tags = CacheInvalidationEventWriter.DistinctValidTags([CacheTags.Home]);

        using var connection = new MySqlConnection();
        using var command = CacheInvalidationEventWriter.BuildCommand(connection, tags, purgesEdge: true, CreatedAtUtc);

        Assert.Equal(true, command.Parameters["@purgesEdge"].Value);
        Assert.Equal(CreatedAtUtc, command.Parameters["@createdAtUtc"].Value);
    }

    [Fact]
    public void Duplicate_tags_collapse_and_keep_first_occurrence_order()
    {
        var tags = CacheInvalidationEventWriter.DistinctValidTags([CacheTags.Home, CacheTags.Content, CacheTags.Home, CacheTags.Content]);

        Assert.Equal([CacheTags.Home, CacheTags.Content], tags);
    }

    [Fact]
    public void Duplicate_detection_is_case_sensitive()
    {
        var tags = CacheInvalidationEventWriter.DistinctValidTags(["Home", "home"]);

        Assert.Equal(2, tags.Count);
    }

    [Fact]
    public async Task Empty_collection_writes_nothing_and_does_not_connect()
    {
        var writer = CreateWriter(new FakeTimeProvider());

        await writer.WriteAsync(Array.Empty<string>(), purgesEdge: true, CancellationToken.None);
    }

    [Fact]
    public void A_tag_of_one_hundred_characters_is_accepted()
    {
        var longest = new string('a', CacheInvalidationEventWriter.MaximumTagLength);

        var tags = CacheInvalidationEventWriter.DistinctValidTags([longest]);

        Assert.Single(tags);
    }

    [Fact]
    public async Task A_tag_of_one_hundred_and_one_characters_throws_before_connecting()
    {
        var writer = CreateWriter(new FakeTimeProvider());
        var tooLong = new string('a', CacheInvalidationEventWriter.MaximumTagLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            writer.WriteAsync([CacheTags.Home, tooLong], purgesEdge: false, CancellationToken.None));
    }

    [Fact]
    public async Task An_empty_tag_throws_before_connecting()
    {
        var writer = CreateWriter(new FakeTimeProvider());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            writer.WriteAsync([string.Empty], purgesEdge: false, CancellationToken.None));
    }

    [Fact]
    public void Creation_time_has_no_fraction_of_a_second()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, 750, TimeSpan.Zero));

        var createdAtUtc = CacheInvalidationEventWriter.CurrentSecondUtc(timeProvider);

        Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), createdAtUtc);
    }
}
