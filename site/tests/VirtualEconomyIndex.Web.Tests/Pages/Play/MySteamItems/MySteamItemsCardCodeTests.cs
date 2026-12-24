using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.MySteamItems;

public sealed class MySteamItemsCardCodeTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();

    public void Dispose() => directory.Delete(recursive: true);

    [Fact]
    public void ReadsWhatItWroteAlsoAfterARestart()
    {
        var card = new MySteamItemsCard(new DateOnly(2026, 12, 24), 12345.67m, -100, [new(70000, 1), new(3, 100000)], new MySteamItemsCardBest(9, 0));

        var read = Create().Read(Create().Write(card));

        Assert.NotNull(read);
        Assert.Equal(card.Items, read.Items);
        Assert.Equal(card with { Items = read.Items }, read);
    }

    [Fact]
    public void RefusesASumThatWasChanged()
    {
        var code = Create().Write(new MySteamItemsCard(new DateOnly(2026, 12, 24), 10m, null, [new(5, 1)], null));

        for (var position = 0; position < code.Length - 1; position++)
        {
            Assert.Null(Create().Read(code[..position] + (code[position] == 'a' ? 'b' : 'a') + code[(position + 1)..]));
        }

        Assert.Null(Create().Read("example"));
    }

    private MySteamItemsCardCode Create() => new(new MySteamItemsLinkKey(
        Microsoft.Extensions.Options.Options.Create(new DataProtectionHostOptions { KeysDirectory = directory.FullName }),
        new Surroundings(directory.FullName),
        NullLogger<MySteamItemsLinkKey>.Instance));

    private sealed class Surroundings(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = root;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
