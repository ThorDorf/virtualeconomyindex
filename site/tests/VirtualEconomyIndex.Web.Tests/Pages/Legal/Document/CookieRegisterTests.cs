using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Legal.Document;
using VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

public sealed class CookieRegisterTests : IDisposable
{
    private const string Register = """
        [
          { "name": "theme", "purpose": "Remembers the theme.", "duration": "12 months", "provider": "virtualeconomyindex.com (this site)", "category": "necessary" },
          { "name": "display-currency", "purpose": "Remembers the currency.", "duration": "12 months", "provider": "virtualeconomyindex.com (this site)", "category": "necessary" }
        ]
        """;

    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "cookie-register-" + Guid.NewGuid().ToString("N"));

    public CookieRegisterTests()
    {
        Directory.CreateDirectory(Path.Combine(contentRoot, "legal"));
    }

    public void Dispose()
    {
        if (Directory.Exists(contentRoot))
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task The_register_file_is_read_into_rows()
    {
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "cookie-register.json"), Register);
        var reader = CreateReader();

        var entries = await reader.ReadAsync(CancellationToken.None);

        Assert.NotNull(entries);
        Assert.Equal(2, entries.Count);
        Assert.Equal(new CookieRegisterEntry("theme", "Remembers the theme.", "12 months", "virtualeconomyindex.com (this site)", "necessary"), entries[0]);
    }

    [Fact]
    public async Task A_missing_file_gives_null()
    {
        var entries = await CreateReader().ReadAsync(CancellationToken.None);

        Assert.Null(entries);
    }

    [Fact]
    public async Task A_file_that_is_not_a_list_of_rows_gives_null()
    {
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "cookie-register.json"), "{ \"name\": \"theme\" }");

        var entries = await CreateReader().ReadAsync(CancellationToken.None);

        Assert.Null(entries);
    }

    [Fact]
    public async Task The_block_code_resolves_to_the_table_partial_with_the_rows()
    {
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "cookie-register.json"), Register);
        var resolver = new CookieRegisterShortCodeResolver(CreateReader());
        var invocation = new ShortCodeInvocation("cookie-register", [], IsBlock: true);

        Assert.True(resolver.CanResolve(invocation));
        var result = await resolver.ResolveAsync(invocation, new ShortCodeContext("/legal/cookies/", null), CancellationToken.None);

        var block = Assert.IsType<BlockShortCodeResult>(result);
        Assert.Equal("~/Pages/Legal/Document/_CookieRegister.cshtml", block.PartialPath);
        var rows = Assert.IsAssignableFrom<IReadOnlyList<CookieRegisterEntry>>(block.Model);
        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public async Task The_block_code_gives_null_when_the_file_is_missing_or_the_code_is_inline()
    {
        var resolver = new CookieRegisterShortCodeResolver(CreateReader());
        var context = new ShortCodeContext("/legal/cookies/", null);

        Assert.Null(await resolver.ResolveAsync(new ShortCodeInvocation("cookie-register", [], IsBlock: true), context, CancellationToken.None));
        Assert.Null(await resolver.ResolveAsync(new ShortCodeInvocation("cookie-register", [], IsBlock: false), context, CancellationToken.None));
        Assert.Null(await resolver.ResolveAsync(new ShortCodeInvocation("cookie-register", ["theme"], IsBlock: true), context, CancellationToken.None));
    }

    [Fact]
    public void The_resolver_answers_only_for_its_own_code()
    {
        var resolver = new CookieRegisterShortCodeResolver(CreateReader());

        Assert.False(resolver.CanResolve(new ShortCodeInvocation("user-agent", [], IsBlock: false)));
        Assert.False(resolver.CanResolve(new ShortCodeInvocation("Cookie-Register", [], IsBlock: true)));
    }

    private CookieRegisterReader CreateReader() =>
        new(
            Options.Create(new ContentOptions { RootDirectory = contentRoot }),
            new TestHostEnvironment(contentRoot, "Production"),
            new Microsoft.Extensions.Logging.Abstractions.NullLogger<CookieRegisterReader>());
}
