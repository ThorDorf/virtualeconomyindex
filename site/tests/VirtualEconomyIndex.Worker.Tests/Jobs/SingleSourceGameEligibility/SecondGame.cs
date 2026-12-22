using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SingleSourceGameEligibility;

/// <summary>
/// An unreleased second game with one item class and its own release cohort, all with identifier 900. The fixture never
/// empties these three tables, so a test removes the rows again after <see cref="DatabaseFixture.ResetAsync"/>.
/// </summary>
internal static class SecondGame
{
    public const string Slug = "second-game";
    public const int Identifier = 900;
    public const int CohortNumber = 990;

    public static Task AddAsync(DatabaseFixture fixture) => ExecuteAsync(fixture, $"""
        INSERT INTO games (identifier, created_at_utc, slug, name, short_name, economy_type, is_released, sort_order)
            VALUES ({Identifier}, '2026-12-01', '{Slug}', 'Second game', 'Second', 'TradingCards', 0, {Identifier});
        INSERT INTO item_classes (identifier, created_at_utc, game_identifier, class_key, name, plural_name, template_name, sort_order)
            VALUES ({Identifier}, '2026-12-01', {Identifier}, 'Card', 'Card', 'Cards', 'Item', {Identifier});
        INSERT INTO release_cohorts (identifier, created_at_utc, cohort_number, status, page_count, indexed_page_count, indexed_share, size_limit)
            VALUES ({Identifier}, '2026-12-01', {CohortNumber}, 'Planned', 0, 0, 0, 500);
        """);

    public static Task RemoveAsync(DatabaseFixture fixture) => ExecuteAsync(fixture, $"""
        DELETE FROM release_cohorts WHERE identifier = {Identifier};
        DELETE FROM item_classes WHERE identifier = {Identifier};
        DELETE FROM games WHERE identifier = {Identifier};
        """);

    private static async Task ExecuteAsync(DatabaseFixture fixture, string statements)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statements;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
