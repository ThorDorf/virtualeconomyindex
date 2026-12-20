
namespace VirtualEconomyIndex.Web.Pages.Company.Authors;

public static class AuthorsServiceCollectionExtensions
{
    /// <summary>
    /// Registers what the author pages need. The page reads its file through IContentDocumentService, the
    /// breadcrumb and structured data through services of other folders, so this folder registers nothing of its own.
    /// </summary>
    public static IServiceCollection AddCompanyAuthors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services;
    }
}
