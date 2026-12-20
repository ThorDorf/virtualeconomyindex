using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.UrlRedirects;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.SlugAllocator;

[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SlugAllocatorTests
{
    private const string EntityType = "Item";

    private static int nextTestNumber = 100;

    private readonly MySqlContainerFixture fixture;

    public SlugAllocatorTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    // Every test uses its own game number, so tests never see each other's rows in the shared container.
    private static short NextGame() => (short)Interlocked.Increment(ref nextTestNumber);

    private static string PathFor(short game, string slug) =>
        string.Create(CultureInfo.InvariantCulture, $"/g{game}/items/{slug}/");

    private (ISlugAllocator Allocator, VirtualEconomyIndexDbContext Context) Create()
    {
        var context = fixture.CreateContext();
        return (new Data.Writers.SlugAllocator(context, TimeProvider.System, NullLogger<Data.Writers.SlugAllocator>.Instance), context);
    }

    [Fact]
    public async Task Two_items_with_one_name_in_one_scope_get_a_suffix()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        var first = await allocator.AllocateAsync(scope, "AK-47 | Redline", EntityType, 1, CancellationToken.None);
        var second = await allocator.AllocateAsync(scope, "AK-47 | Redline", EntityType, 2, CancellationToken.None);

        Assert.Equal("ak-47-redline", first.Value);
        Assert.Equal("ak-47-redline-2", second.Value);
    }

    [Fact]
    public async Task The_same_name_in_another_scope_gets_the_plain_slug()
    {
        var (allocator, context) = Create();
        await using var _ = context;

        var first = await allocator.AllocateAsync(ScopeKeys.ForItems(NextGame()), "AK-47 | Redline", EntityType, 1, CancellationToken.None);
        var second = await allocator.AllocateAsync(ScopeKeys.ForItems(NextGame()), "AK-47 | Redline", EntityType, 1, CancellationToken.None);

        Assert.Equal("ak-47-redline", first.Value);
        Assert.Equal("ak-47-redline", second.Value);
    }

    [Fact]
    public async Task A_root_category_named_Cases_gets_a_suffix_but_a_nested_one_does_not()
    {
        var game = NextGame();
        var (allocator, context) = Create();
        await using var _ = context;

        var root = await allocator.AllocateAsync(ScopeKeys.ForCategories(game, null), "Cases", "ItemCategory", 1, CancellationToken.None);
        var nested = await allocator.AllocateAsync(ScopeKeys.ForCategories(game, 7), "Cases", "ItemCategory", 2, CancellationToken.None);

        Assert.Equal("cases-2", root.Value);
        Assert.Equal("cases", nested.Value);
    }

    [Fact]
    public async Task Allocating_twice_for_one_entity_returns_the_same_slug_and_one_row()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        var first = await allocator.AllocateAsync(scope, "AK-47 | Redline", EntityType, 5, CancellationToken.None);
        var second = await allocator.AllocateAsync(scope, "A different name", EntityType, 5, CancellationToken.None);

        Assert.Equal(first, second);
        Assert.Equal(1, await context.Set<SlugRecord>().CountAsync(record => record.ScopeKey == scope));
    }

    [Fact]
    public async Task After_a_rename_the_old_slug_is_retired_never_reissued_and_redirected()
    {
        var game = NextGame();
        var scope = ScopeKeys.ForItems(game);
        var (allocator, context) = Create();
        await using var _ = context;

        await allocator.AllocateAsync(scope, "Old Name", EntityType, 1, CancellationToken.None);
        var renamed = await allocator.RenameAsync(
            scope,
            EntityType,
            1,
            "New Name",
            [new RedirectRule(PathFor(game, "old-name"), PathFor(game, "new-name"), 301)],
            "Renamed by the game",
            CancellationToken.None);
        var third = await allocator.AllocateAsync(scope, "Old Name", EntityType, 2, CancellationToken.None);

        Assert.Equal("new-name", renamed.Value);
        Assert.Equal("old-name-2", third.Value);

        await using var verification = fixture.CreateContext();
        var retired = await verification.Set<SlugRecord>().SingleAsync(record => record.ScopeKey == scope && record.Slug == "old-name");
        Assert.False(retired.IsCurrent);
        Assert.Equal(1, retired.EntityIdentifier);
        var current = await verification.Set<SlugRecord>().SingleAsync(record => record.ScopeKey == scope && record.Slug == "new-name");
        Assert.True(current.IsCurrent);

        var redirect = await verification.Set<UrlRedirect>().SingleAsync(row => row.FromPath == PathFor(game, "old-name"));
        Assert.Equal(PathFor(game, "new-name"), redirect.ToPath);
        Assert.Equal(301, redirect.StatusCode);
        Assert.Equal("Renamed by the game", redirect.Reason);
    }

    [Fact]
    public async Task Renaming_twice_points_both_old_paths_at_the_newest_path()
    {
        var game = NextGame();
        var scope = ScopeKeys.ForItems(game);
        var (allocator, context) = Create();
        await using var _ = context;

        await allocator.AllocateAsync(scope, "First", EntityType, 1, CancellationToken.None);
        await allocator.RenameAsync(
            scope, EntityType, 1, "Second",
            [new RedirectRule(PathFor(game, "first"), PathFor(game, "second"), 301)],
            "First rename",
            CancellationToken.None);
        var last = await allocator.RenameAsync(
            scope, EntityType, 1, "Third",
            [new RedirectRule(PathFor(game, "second"), PathFor(game, "third"), 301)],
            "Second rename",
            CancellationToken.None);

        Assert.Equal("third", last.Value);

        await using var verification = fixture.CreateContext();
        var redirects = await verification.Set<UrlRedirect>()
            .Where(row => row.FromPath.StartsWith($"/g{game}/"))
            .ToDictionaryAsync(row => row.FromPath, StringComparer.Ordinal);
        Assert.Equal(2, redirects.Count);
        Assert.Equal(PathFor(game, "third"), redirects[PathFor(game, "first")].ToPath);
        Assert.Equal(PathFor(game, "third"), redirects[PathFor(game, "second")].ToPath);

        var resolution = RedirectResolver.Resolve(
            redirects.Values.ToDictionary(row => row.FromPath, row => new RedirectRule(row.FromPath, row.ToPath, row.StatusCode), StringComparer.Ordinal),
            PathFor(game, "first"));
        Assert.Equal(new RedirectResolution(301, PathFor(game, "third")), resolution);
    }

    [Fact]
    public async Task A_rename_that_keeps_the_slug_changes_nothing()
    {
        var game = NextGame();
        var scope = ScopeKeys.ForItems(game);
        var (allocator, context) = Create();
        await using var _ = context;

        await allocator.AllocateAsync(scope, "Same Name", EntityType, 1, CancellationToken.None);
        var result = await allocator.RenameAsync(scope, EntityType, 1, "SAME name", [], "Case only", CancellationToken.None);

        Assert.Equal("same-name", result.Value);
        Assert.Equal(1, await context.Set<SlugRecord>().CountAsync(record => record.ScopeKey == scope));
    }

    [Fact]
    public async Task Renaming_an_entity_without_a_slug_throws()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => allocator.RenameAsync(scope, EntityType, 99, "Name", [], "Reason", CancellationToken.None));
    }

    [Fact]
    public async Task A_rule_without_target_is_rejected()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        await Assert.ThrowsAsync<ArgumentException>(
            () => allocator.RenameAsync(scope, EntityType, 1, "Name", [new RedirectRule("/a/", null, 410)], "Reason", CancellationToken.None));
    }

    [Fact]
    public async Task The_allocation_joins_the_callers_transaction_and_rolls_back_with_it()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        await using (var transaction = await context.Database.BeginTransactionAsync())
        {
            await allocator.AllocateAsync(scope, "Rolled Back", EntityType, 1, CancellationToken.None);
            await transaction.RollbackAsync();
        }

        await using var verification = fixture.CreateContext();
        Assert.False(await verification.Set<SlugRecord>().AnyAsync(record => record.ScopeKey == scope));
    }

    [Fact]
    public async Task Allocating_many_gives_the_slugs_of_one_by_one_allocation_in_list_order()
    {
        var oneByOneScope = ScopeKeys.ForItems(NextGame());
        var manyScope = ScopeKeys.ForItems(NextGame());
        var requests = new List<SlugRequest>
        {
            new("AK-47 | Redline", 10),
            new("AK-47 | Redline", 11),
            new("Sticker | Team", 12),
            new("Sticker | Team 2", 13),
            new("Sticker | Team", 14),
            new("Already Here", 3),
            new("★ Karambit | Fade", 15),
            new("™", 16),
            new("AK-47 | Redline", 10),
        };
        for (var number = 0; number < 40; number++)
        {
            requests.Add(new SlugRequest("Sealed Graffiti | Many", 100 + number));
        }

        var (oneByOne, oneByOneContext) = Create();
        await using var _ = oneByOneContext;
        var (many, manyContext) = Create();
        await using var __ = manyContext;
        await SeedAsync(oneByOneContext, oneByOneScope);
        await SeedAsync(oneByOneContext, manyScope);

        var expected = new List<string>();
        foreach (var request in requests)
        {
            expected.Add((await oneByOne.AllocateAsync(oneByOneScope, request.DisplayName, EntityType, request.EntityIdentifier, CancellationToken.None)).Value);
        }

        var actual = await many.AllocateManyAsync(manyScope, EntityType, requests, CancellationToken.None);

        Assert.Equal(expected, actual.Select(slug => slug.Value));
        Assert.Contains("ak-47-redline-3", expected);
        Assert.Contains("sealed-graffiti-many-41", expected);
        await using var verification = fixture.CreateContext();
        Assert.Equal(await RowsAsync(verification, oneByOneScope), await RowsAsync(verification, manyScope));
    }

    [Fact]
    public async Task Allocating_many_uses_a_number_of_statements_that_does_not_grow_with_the_batch()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;
        var requests = Enumerable.Range(1, 250)
            .Select(number => new SlugRequest(string.Create(CultureInfo.InvariantCulture, $"Item {number % 200}"), number))
            .ToList();

        var before = fixture.StatementCounter.Count;
        var slugs = await allocator.AllocateManyAsync(scope, EntityType, requests, CancellationToken.None);
        var statements = fixture.StatementCounter.Count - before;

        Assert.Equal(250, slugs.Select(slug => slug.Value).Distinct(StringComparer.Ordinal).Count());
        Assert.True(statements <= 12, $"AllocateManyAsync ran {statements} statements for 250 requests.");
    }

    [Fact]
    public async Task Allocating_many_again_returns_the_same_slugs_and_adds_no_row()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;
        SlugRequest[] requests = [new("Same", 1), new("Same", 2), new("Other", 3)];

        var first = await allocator.AllocateManyAsync(scope, EntityType, requests, CancellationToken.None);
        var second = await allocator.AllocateManyAsync(scope, EntityType, requests, CancellationToken.None);

        Assert.Equal(["same", "same-2", "other"], first.Select(slug => slug.Value));
        Assert.Equal(first, second);
        Assert.Equal(3, await context.Set<SlugRecord>().CountAsync(record => record.ScopeKey == scope));
    }

    [Fact]
    public async Task Allocating_many_in_a_root_category_scope_skips_the_reserved_slugs()
    {
        var scope = ScopeKeys.ForCategories(NextGame(), null);
        var (allocator, context) = Create();
        await using var _ = context;

        var slugs = await allocator.AllocateManyAsync(scope, "ItemCategory", [new("Cases", 1), new("Cases", 2)], CancellationToken.None);

        Assert.Equal(["cases-2", "cases-3"], slugs.Select(slug => slug.Value));
    }

    [Fact]
    public async Task Allocating_many_joins_the_callers_transaction_and_rolls_back_with_it()
    {
        var scope = ScopeKeys.ForItems(NextGame());
        var (allocator, context) = Create();
        await using var _ = context;

        await using (var transaction = await context.Database.BeginTransactionAsync())
        {
            await allocator.AllocateManyAsync(scope, EntityType, [new("Rolled Back", 1)], CancellationToken.None);
            await transaction.RollbackAsync();
        }

        await using var verification = fixture.CreateContext();
        Assert.False(await verification.Set<SlugRecord>().AnyAsync(record => record.ScopeKey == scope));
    }

    /// <summary>A current slug of entity 3, a retired slug, and a taken slug that forces later suffixes.</summary>
    private static async Task SeedAsync(VirtualEconomyIndexDbContext context, string scope)
    {
        var now = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        context.Set<SlugRecord>().AddRange(
            new SlugRecord { CreatedAtUtc = now, ScopeKey = scope, Slug = "already-here-old", EntityType = EntityType, EntityIdentifier = 3, IsCurrent = true },
            new SlugRecord { CreatedAtUtc = now, ScopeKey = scope, Slug = "ak-47-redline", EntityType = EntityType, EntityIdentifier = 4, IsCurrent = false },
            new SlugRecord { CreatedAtUtc = now, ScopeKey = scope, Slug = "sealed-graffiti-many-3", EntityType = EntityType, EntityIdentifier = 5, IsCurrent = true });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }

    private static async Task<List<string>> RowsAsync(VirtualEconomyIndexDbContext context, string scope)
    {
        var rows = await context.Set<SlugRecord>()
            .Where(record => record.ScopeKey == scope)
            .Select(record => new { record.Slug, record.EntityIdentifier, record.IsCurrent })
            .ToListAsync();
        return rows
            .Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Slug}|{row.EntityIdentifier}|{row.IsCurrent}"))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    [Fact]
    public void The_module_registers_the_allocator()
    {
        var services = new ServiceCollection();

        new SlugAllocatorModule().Register(services, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), null!);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ISlugAllocator) && descriptor.Lifetime == ServiceLifetime.Scoped);
    }
}
