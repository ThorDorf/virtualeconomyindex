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
    public void The_module_registers_the_allocator()
    {
        var services = new ServiceCollection();

        new SlugAllocatorModule().Register(services, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), null!);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ISlugAllocator) && descriptor.Lifetime == ServiceLifetime.Scoped);
    }
}
