using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Verification (b): ASP.NET Core Identity stores work with <see cref="long"/> keys on MySQL 8.4.</summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class IdentityStoreVerificationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task Users_roles_and_logins_are_stored_with_long_keys()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<IdentityProbeDbContext>().UseMySQL(connectionString).Options;
        await using (var setupContext = new IdentityProbeDbContext(options))
        {
            Assert.True(await setupContext.Database.EnsureCreatedAsync());
        }

        await using var context = new IdentityProbeDbContext(options);
        using var userStore = new UserStore<IdentityUser<long>, IdentityRole<long>, IdentityProbeDbContext, long>(context);
        using var roleStore = new RoleStore<IdentityRole<long>, IdentityProbeDbContext, long>(context);

        var role = new IdentityRole<long>("Owner") { NormalizedName = "OWNER" };
        Assert.True((await roleStore.CreateAsync(role, CancellationToken.None)).Succeeded);

        var user = new IdentityUser<long>("first@example.test")
        {
            NormalizedUserName = "FIRST@EXAMPLE.TEST",
            Email = "first@example.test",
            NormalizedEmail = "FIRST@EXAMPLE.TEST",
            SecurityStamp = Guid.NewGuid().ToString("N"),
        };
        Assert.True((await userStore.CreateAsync(user, CancellationToken.None)).Succeeded);
        Assert.True(user.Id > 0);
        Assert.True(role.Id > 0);

        await userStore.AddToRoleAsync(user, "OWNER", CancellationToken.None);
        await userStore.AddLoginAsync(user, new UserLoginInfo("Steam", "76561197960287930", "Steam"), CancellationToken.None);
        await userStore.UpdateAsync(user, CancellationToken.None);

        await using var readContext = new IdentityProbeDbContext(options);
        using var readStore = new UserStore<IdentityUser<long>, IdentityRole<long>, IdentityProbeDbContext, long>(readContext);
        var found = await readStore.FindByIdAsync(user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), CancellationToken.None);
        var foundByLogin = await readStore.FindByLoginAsync("Steam", "76561197960287930", CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal(user.Id, foundByLogin?.Id);
        Assert.Equal("first@example.test", (await readStore.FindByEmailAsync("FIRST@EXAMPLE.TEST", CancellationToken.None))?.Email);
        Assert.True(await readStore.IsInRoleAsync(found, "OWNER", CancellationToken.None));
    }

    [Fact]
    public async Task Identity_keys_are_bigint_and_columns_are_snake_case()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<IdentityProbeDbContext>().UseMySQL(connectionString).Options;
        await using (var context = new IdentityProbeDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();
        }

        var users = await DatabaseQueries.ReadColumnsAsync(connectionString, "AspNetUsers");
        var userRoles = await DatabaseQueries.ReadColumnsAsync(connectionString, "AspNetUserRoles");

        Assert.Equal("bigint", users["id"].ColumnType);
        Assert.Contains("normalized_user_name", users.Keys);
        Assert.Equal("bigint", userRoles["user_id"].ColumnType);
        Assert.Equal("bigint", userRoles["role_id"].ColumnType);
    }
}
