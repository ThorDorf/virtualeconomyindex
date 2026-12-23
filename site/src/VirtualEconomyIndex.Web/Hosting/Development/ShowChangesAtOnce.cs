using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Hosting.Development;

/// <summary>
/// Development only, switched on with <c>Development:ShowChangesAtOnce</c> by the script that keeps the site running while
/// pages are changed: no page comes from the output cache, texts are read from their source files, and answers from the
/// database are read again after changed code.
/// </summary>
internal static class ShowChangesAtOnce
{
    public const string ConfigurationKey = "Development:ShowChangesAtOnce";

    public static void AddShowChangesAtOnce(this WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment() || !builder.Configuration.GetValue<bool>(ConfigurationKey))
        {
            return;
        }

        builder.Services.AddSingleton<IStringLocalizerFactory, SourceTextLocalizerFactory>();
        builder.Services.AddHostedService<ChangedCodeCacheEviction>();
        builder.Services.PostConfigure<OutputCacheOptions>(options => options.SizeLimit = 0);
    }
}
