using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.PageCompression;

public static class PageCompressionExtensions
{
    /// <summary>
    /// Compresses the pages of the output cache. It stands behind that cache, so a page is compressed once and then sent
    /// as it is to everybody until it expires. Private pages have no cache policy and are left to the web server.
    /// </summary>
    public static WebApplication UsePageCompression(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (app.Services.GetRequiredService<IOptions<PageCompressionOptions>>().Value.Enabled)
        {
            app.UseWhen(
                context => context.Features.Get<IOutputCacheFeature>()?.Context.EnableOutputCaching == true,
                branch => branch.UseResponseCompression());
        }

        return app;
    }
}
