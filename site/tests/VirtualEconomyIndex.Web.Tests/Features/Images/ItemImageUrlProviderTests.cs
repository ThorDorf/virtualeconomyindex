using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Tests.Features.Images;

public sealed class ItemImageUrlProviderTests
{
    private const string SteamBaseUrl = "https://images.example.test/economy/image/";

    private static ItemImageUrlProvider Create(ItemImageMode mode, params int[] sizes) =>
        new(Options.Create(new ItemImageOptions
        {
            Mode = mode,
            SteamBaseUrl = SteamBaseUrl,
            Sizes = sizes.Length == 0 ? [64, 128, 256] : [.. sizes],
            SelfHostedBasePath = "/images/items/",
            ScryfallBaseUrl = "https://cards.example.test/",
        }));

    [Fact]
    public void A_picture_of_a_game_database_is_served_from_its_folder_and_enlarged_in_pixels()
    {
        var options = new ItemImageOptions { SteamBaseUrl = SteamBaseUrl, Sizes = [64, 256] };
        options.StoredPictures.Add("osrs", "https://database.example.test/picture.gif?id=");
        options.WholePictureBaseUrls.Add("https://art.example.test/");
        var provider = new ItemImageUrlProvider(Microsoft.Extensions.Options.Options.Create(options));

        Assert.Equal("/images/games/osrs/536.gif", provider.GetUrl("https://database.example.test/picture.gif?id=536", 256));
        Assert.True(provider.IsPixelPicture("https://database.example.test/picture.gif?id=536"));
        Assert.Equal("https://art.example.test/orb.png", provider.GetUrl("https://art.example.test/orb.png", 64));
        Assert.Null(provider.GetUrl("https://elsewhere.example.test/orb.png", 64));
    }

    [Theory]
    [InlineData(64, "thumb")]
    [InlineData(256, "thumb")]
    [InlineData(512, "grid")]
    public void A_card_picture_stays_on_its_own_host_in_the_size_that_fits(int width, string size)
    {
        var provider = BuildHost([]).GetRequiredService<IItemImageUrlProvider>();

        Assert.Equal($"https://cards.scryfall.io/{size}/front/7/1/71357a3d.webp", provider.GetUrl("https://cards.scryfall.io/normal/front/7/1/71357a3d.jpg", width));
    }

    [Theory]
    [InlineData(64, "48")]
    [InlineData(128, "96")]
    [InlineData(256, "192")]
    public void Steam_hot_link_uses_width_and_height_at_four_to_three(int width, string height)
    {
        var provider = Create(ItemImageMode.SteamHotLink);

        Assert.Equal($"{SteamBaseUrl}abc123/{width}fx{height}f", provider.GetUrl("abc123", width));
        Assert.Equal(ItemImageMode.SteamHotLink, provider.Mode);
    }

    [Theory]
    [InlineData(ItemImageFormat.Default, "webp")]
    [InlineData(ItemImageFormat.WebP, "webp")]
    [InlineData(ItemImageFormat.Avif, "avif")]
    public void Self_hosted_uses_the_format_extension(ItemImageFormat format, string extension)
    {
        var provider = Create(ItemImageMode.SelfHosted);

        Assert.Equal($"/images/items/abc123-128.{extension}", provider.GetUrl("abc123", 128, format));
    }

    [Theory]
    [InlineData(ItemImageFormat.Default)]
    [InlineData(ItemImageFormat.WebP)]
    [InlineData(ItemImageFormat.Avif)]
    public void Placeholder_mode_returns_null_for_every_format(ItemImageFormat format)
    {
        var provider = Create(ItemImageMode.Placeholder);

        Assert.Null(provider.GetUrl("abc123", 128, format));
    }

    [Theory]
    [InlineData(ItemImageMode.SteamHotLink)]
    [InlineData(ItemImageMode.SelfHosted)]
    [InlineData(ItemImageMode.Placeholder)]
    public void Our_own_drawing_is_one_file_in_every_mode_and_size(ItemImageMode mode)
    {
        var provider = Create(mode);

        Assert.Equal("/images/drawn/party-hat-blue.webp", provider.GetUrl("/images/drawn/party-hat-blue.webp", 64));
        Assert.Equal("/images/drawn/party-hat-blue.webp", provider.GetUrl("/images/drawn/party-hat-blue.webp", 1024, ItemImageFormat.Avif));
    }

    [Theory]
    [InlineData(ItemImageMode.SteamHotLink)]
    [InlineData(ItemImageMode.SelfHosted)]
    [InlineData(ItemImageMode.Placeholder)]
    public void Our_own_drawing_of_a_kind_of_things_come_from_this_site_in_every_mode(ItemImageMode mode)
    {
        var provider = Create(mode, 64, 256, 512, 1024);

        Assert.Equal("/images/objects/potion-red-256.webp", provider.GetUrl("object:potion-red", 64));
        Assert.Equal("/images/objects/potion-red-512.webp", provider.GetUrl("object:potion-red", 512));
        Assert.Null(provider.GetUrl("object:potion-red", 1024));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_key_returns_null(string? key)
    {
        Assert.Null(Create(ItemImageMode.SteamHotLink).GetUrl(key, 128));
    }

    [Theory]
    [InlineData(ItemImageMode.SteamHotLink)]
    [InlineData(ItemImageMode.SelfHosted)]
    public void A_width_outside_the_configured_sizes_returns_null(ItemImageMode mode)
    {
        Assert.Null(Create(mode).GetUrl("abc123", 100));
    }

    [Fact]
    public void Characters_that_need_encoding_are_encoded()
    {
        var provider = Create(ItemImageMode.SelfHosted);

        Assert.Equal("/images/items/a%20b%3Fc%23d-64.webp", provider.GetUrl("a b?c#d", 64));
        Assert.Equal($"{SteamBaseUrl}a%20b%3Fc/64fx48f", Create(ItemImageMode.SteamHotLink).GetUrl("a b?c", 64));
    }

    [Fact]
    public void A_slash_in_the_key_stays_a_path_separator()
    {
        Assert.Equal($"{SteamBaseUrl}one/two%20x/64fx48f", Create(ItemImageMode.SteamHotLink).GetUrl("one/two x", 64));
    }

    /// <summary>The catalogue import stores the whole address that the data set gives, on whichever Steam host.</summary>
    [Theory]
    [InlineData("https://community.akamai.steamstatic.com/economy/image/abc-1_2")]
    [InlineData("https://community.cloudflare.steamstatic.com/economy/image/abc-1_2")]
    public void A_whole_steam_address_is_cut_back_to_its_key(string address)
    {
        Assert.Equal($"{SteamBaseUrl}abc-1_2/256fx192f", Create(ItemImageMode.SteamHotLink).GetUrl(address, 256));
        Assert.Equal("/images/items/abc-1_2-256.webp", Create(ItemImageMode.SelfHosted).GetUrl(address, 256));
    }

    [Fact]
    public void An_address_on_another_host_returns_null()
    {
        var provider = Create(ItemImageMode.SteamHotLink);

        Assert.Null(provider.GetUrl("https://cdn.steamstatic.com/apps/730/icons/econ/tools/key.png", 256));
    }

    [Fact]
    public void The_defaults_file_configures_steam_hot_link_with_the_sizes_steam_fills()
    {
        var provider = BuildHost(new Dictionary<string, string?>()).GetRequiredService<IItemImageUrlProvider>();

        Assert.Equal(ItemImageMode.SteamHotLink, provider.Mode);
        foreach (var width in new[] { 64, 128, 256, 512 })
        {
            Assert.NotNull(provider.GetUrl("key", width));
        }

        // Above 512 pixels Steam only adds empty space around the picture, so a sharp screen would show it smaller.
        Assert.Null(provider.GetUrl("key", 1024));
        Assert.Null(provider.GetUrl("key", 100));
    }

    [Fact]
    public void Setting_the_mode_to_placeholder_in_configuration_makes_every_call_return_null()
    {
        var provider = BuildHost(new Dictionary<string, string?> { ["Images:Mode"] = "Placeholder" })
            .GetRequiredService<IItemImageUrlProvider>();

        Assert.Equal(ItemImageMode.Placeholder, provider.Mode);
        foreach (var width in new[] { 64, 128, 256, 512 })
        {
            Assert.Null(provider.GetUrl("key", width));
        }
    }

    [Fact]
    public void An_empty_size_list_is_rejected_at_validation()
    {
        var services = BuildServices(new Dictionary<string, string?> { ["Images:Sizes:0"] = null });
        services.AddOptions<ItemImageOptions>().Configure(options => options.Sizes.Clear());
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ItemImageOptions>>().Value);
    }

    [Fact]
    public void The_module_registers_the_provider_as_a_singleton()
    {
        using var provider = BuildServices(new Dictionary<string, string?>()).BuildServiceProvider();

        Assert.Same(
            provider.GetRequiredService<IItemImageUrlProvider>(),
            provider.GetRequiredService<IItemImageUrlProvider>());
    }

    private static ServiceProvider BuildHost(Dictionary<string, string?> overrides) =>
        BuildServices(overrides).BuildServiceProvider();

    private static ServiceCollection BuildServices(Dictionary<string, string?> overrides)
    {
        var defaultsPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.Images.json");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(defaultsPath, optional: false)
            .AddInMemoryCollection(overrides)
            .Build();
        var services = new ServiceCollection();
        new ImagesModule().Register(services, configuration, new TestEnvironment());
        return services;
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
