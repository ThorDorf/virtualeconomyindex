using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>
/// Sample data for the ItemImage examples. A fake address provider returns the local test image, so the style guide
/// never requests an image host. The example swaps it in for the request services while it renders (see <see cref="Scope"/>).
/// </summary>
public static class ItemImageFixtures
{
    /// <summary>A key that has an image.</summary>
    public const string ImageKey = "style-guide/test-item";

    /// <summary>The key of an item without an image.</summary>
    public const string EmptyKey = "";

    /// <summary>The alternative text of an image shown alone.</summary>
    public const string Alt = "AK-47 | Redline (Field-Tested)";

    /// <summary>The item name printed beside the image in the decorative case.</summary>
    public const string VisibleName = "AK-47 | Redline (Field-Tested)";

    /// <summary>The address of the local test image.</summary>
    public const string TestImageAddress = "/images/style-guide/test-item.svg";

    /// <summary>The widths of the size cases.</summary>
    public static readonly IReadOnlyList<int> Sizes = [64, 128, 256, 512];

    /// <summary>Makes the item image tag helpers inside the scope use the fake provider in the given mode.</summary>
    public static IDisposable Scope(HttpContext httpContext, ItemImageMode mode)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var original = httpContext.RequestServices;
        httpContext.RequestServices = new FakeServiceProvider(original, new FakeItemImageUrlProvider(mode));
        return new Restore(httpContext, original);
    }

    private sealed class Restore(HttpContext httpContext, IServiceProvider original) : IDisposable
    {
        public void Dispose() => httpContext.RequestServices = original;
    }

    private sealed class FakeServiceProvider(IServiceProvider inner, IItemImageUrlProvider provider) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(IItemImageUrlProvider) ? provider : inner.GetService(serviceType);
    }

    private sealed class FakeItemImageUrlProvider(ItemImageMode mode) : IItemImageUrlProvider
    {
        public ItemImageMode Mode => mode;

        public string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default) =>
            string.IsNullOrWhiteSpace(imageKey) || mode == ItemImageMode.Placeholder ? null : TestImageAddress;
    }
}
