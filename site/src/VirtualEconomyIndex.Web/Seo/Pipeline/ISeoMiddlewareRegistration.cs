namespace VirtualEconomyIndex.Web.Seo.Pipeline;

/// <summary>
/// One middleware of workstream SEO (rule S3). Fixed orders: 50 crawler request log, 100 forced <c>X-Robots-Tag</c>,
/// 200 redirects, 300 canonical path, 400 entity tags.
/// </summary>
public interface ISeoMiddlewareRegistration
{
    int Order { get; }

    void Configure(IApplicationBuilder application);
}
