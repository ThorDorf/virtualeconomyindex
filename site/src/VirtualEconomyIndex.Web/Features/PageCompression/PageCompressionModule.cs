using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.PageCompression;

public sealed class PageCompressionModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<PageCompressionOptions>()
            .Bind(configuration.GetSection(PageCompressionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddResponseCompression(options =>
        {
            // Only pages that are the same for every visitor pass here (PageCompressionExtensions), so no secret can be guessed from a size.
            options.EnableForHttps = true;
            options.Providers.Add<PageBrotliProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
    }

    /// <summary>The framework's own provider knows only its four levels, and the best trade for a page lies between two of them.</summary>
    private sealed class PageBrotliProvider(IOptions<PageCompressionOptions> options) : ICompressionProvider
    {
        public string EncodingName => PageEncoding.Brotli;

        public bool SupportsFlush => true;

        public Stream CreateStream(Stream outputStream) =>
            new BrotliStream(outputStream, new BrotliCompressionOptions { Quality = options.Value.BrotliQuality }, leaveOpen: true);
    }
}
