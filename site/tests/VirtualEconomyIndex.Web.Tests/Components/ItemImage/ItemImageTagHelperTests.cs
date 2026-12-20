using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Tests.Components.ItemImage;

public sealed class ItemImageTagHelperTests
{
    private const string SteamBaseUrl = "https://images.example.test/economy/image/";

    private static ItemImageUrlProvider CreateProvider(ItemImageMode mode) =>
        new(Options.Create(new ItemImageOptions
        {
            Mode = mode,
            SteamBaseUrl = SteamBaseUrl,
            Sizes = [64, 128, 256, 512, 1024],
            SelfHostedBasePath = "/images/items/",
        }));

    private static async Task<string> RenderAsync(ItemImageMode mode, string? key, string alt, int size, bool priority = false, TagHelperAttributeList? attributes = null)
    {
        var helper = new ItemImageTagHelper(CreateProvider(mode)) { ImageKey = key, Alt = alt, Size = size, Priority = priority };
        var context = new TagHelperContext("item-image", new TagHelperAttributeList(), new Dictionary<object, object>(), Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(
            "item-image",
            attributes ?? [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        await helper.ProcessAsync(context, output);

        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    [Theory]
    [InlineData(64, 48)]
    [InlineData(128, 96)]
    [InlineData(256, 192)]
    [InlineData(512, 384)]
    public async Task Steam_mode_writes_one_img_with_width_and_height_at_four_to_three(int size, int height)
    {
        var html = await RenderAsync(ItemImageMode.SteamHotLink, "abc", "Name", size);

        Assert.StartsWith($"<img class=\"item-image item-image--{size}\"", html, StringComparison.Ordinal);
        Assert.Contains($"width=\"{size}\" height=\"{height}\"", html, StringComparison.Ordinal);
        Assert.Contains($"src=\"{SteamBaseUrl}abc/{size}fx{height}f\"", html, StringComparison.Ordinal);
        Assert.Contains($"srcset=\"{SteamBaseUrl}abc/{size * 2}fx{height * 2}f 2x\"", html, StringComparison.Ordinal);
        Assert.Contains("alt=\"Name\"", html, StringComparison.Ordinal);
        Assert.Contains("loading=\"lazy\"", html, StringComparison.Ordinal);
        Assert.Contains("decoding=\"async\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<picture", html, StringComparison.Ordinal);
        Assert.DoesNotContain("image-key", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Priority_loads_eagerly_with_high_fetch_priority()
    {
        var html = await RenderAsync(ItemImageMode.SteamHotLink, "abc", "Name", 256, priority: true);

        Assert.Contains("loading=\"eager\"", html, StringComparison.Ordinal);
        Assert.Contains("fetchpriority=\"high\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("loading=\"lazy\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Self_hosted_mode_writes_a_picture_with_an_avif_source_and_a_webp_img()
    {
        var html = await RenderAsync(ItemImageMode.SelfHosted, "abc", "Name", 256);

        Assert.StartsWith("<picture class=\"item-image item-image--256\">", html, StringComparison.Ordinal);
        Assert.Contains("<source type=\"image/avif\" srcset=\"/images/items/abc-256.avif 1x, /images/items/abc-512.avif 2x\">", html, StringComparison.Ordinal);
        Assert.Contains("<img src=\"/images/items/abc-256.webp\" srcset=\"/images/items/abc-512.webp 2x\" width=\"256\" height=\"192\" alt=\"Name\" loading=\"lazy\" decoding=\"async\">", html, StringComparison.Ordinal);
        Assert.EndsWith("</picture>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Placeholder_mode_writes_the_missing_box_with_the_icon_and_no_address()
    {
        var html = await RenderAsync(ItemImageMode.Placeholder, "abc", "Name", 128);

        Assert.StartsWith("<span class=\"item-image item-image--128 item-image--missing\" role=\"img\" aria-label=\"Name\">", html, StringComparison.Ordinal);
        Assert.Contains("icons.svg#image-off", html, StringComparison.Ordinal);
        Assert.Contains("width=\"24\" height=\"24\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        Assert.DoesNotContain("steamstatic", html, StringComparison.Ordinal);
        Assert.DoesNotContain(SteamBaseUrl, html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task An_empty_key_writes_the_missing_box_in_every_mode(string? key)
    {
        foreach (var mode in new[] { ItemImageMode.SteamHotLink, ItemImageMode.SelfHosted })
        {
            var html = await RenderAsync(mode, key, "Name", 64);

            Assert.Contains("item-image--missing", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task The_missing_box_has_no_role_and_no_label_when_the_alternative_text_is_empty()
    {
        var html = await RenderAsync(ItemImageMode.Placeholder, "abc", string.Empty, 64);

        Assert.DoesNotContain("role=", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-label", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_empty_alternative_text_is_kept_on_the_img()
    {
        var html = await RenderAsync(ItemImageMode.SteamHotLink, "abc", string.Empty, 64);

        Assert.Contains("alt=\"\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    [InlineData(100)]
    [InlineData(1024)]
    public async Task A_size_that_is_not_allowed_throws(int size)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(ItemImageMode.SteamHotLink, "abc", "Name", size));
    }

    [Fact]
    public async Task Other_attributes_and_classes_are_kept()
    {
        var html = await RenderAsync(
            ItemImageMode.SteamHotLink,
            "abc",
            "Name",
            64,
            attributes: new TagHelperAttributeList { { "class", "extra" }, { "data-example", "yes" } });

        Assert.Contains("class=\"item-image item-image--64 extra\"", html, StringComparison.Ordinal);
        Assert.Contains("data-example=\"yes\"", html, StringComparison.Ordinal);
    }
}
