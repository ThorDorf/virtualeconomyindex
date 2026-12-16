# SEO: search engine optimisation plumbing

## Purpose

This workstream builds everything that makes a page correct for search engines without the page task having to think about it: the page metadata contract, the document head, the index-state filter (decision SEO-2), URL normalisation and redirects (URL-4, URL-5), `robots.txt`, sitemaps (SEO-5), IndexNow, structured data builders (SEO-4), title and description patterns, the data-driven sentence engine, cache headers, the crawl test that enforces the playbook's definition of done, the cohort administration command, and the two closing tasks: the launch checklist and `milestone:phase-1-live`.

The specification is `docs/03-search-engine-optimisation-playbook.md` sections 2 to 6 and 11, and `docs/06-architecture.md` sections 2.3 and 3.

## Owned paths

| Kind | Path |
|---|---|
| Code | `site/src/VirtualEconomyIndex.Web/Seo/<Folder>/` (one folder per task, named in the task) |
| Interface text | `site/src/VirtualEconomyIndex.Web/Resources/Seo/<Folder>/` |
| Configuration fragment | `site/src/VirtualEconomyIndex.Web/Configuration/Web.<FeatureName>.json` (one file per task, named in the task) |
| Unit and integration tests | `site/tests/VirtualEconomyIndex.Web.Tests/Seo/<Folder>/` |
| End-to-end tests | `site/tests/VirtualEconomyIndex.EndToEnd/Seo/` |

## Rules common to every task in this file

A task's steps assume these rules; they are not repeated in each task.

- **S1 Namespace and files.** Namespace is `VirtualEconomyIndex.Web.Seo.<Folder>`. One public type per file; the file name equals the type name (architecture section 2.2).
- **S2 Registration.** Every folder that registers services contains `<FeatureName>ServiceCollectionExtensions.cs` with `public static IServiceCollection Add<FeatureName>(this IServiceCollection services, IConfiguration configuration)` and `<FeatureName>Module.cs`, an `IFeatureModule` that calls it (architecture section 2.3). No task edits `Program.cs`, `appsettings.json`, the layout or another task's files.
- **S3 Middleware.** Middleware is never added in `Program.cs`. A task that adds middleware registers one `ISeoMiddlewareRegistration` (created by SEO-001) with the `Order` stated in the task. Fixed orders: 100 forced `X-Robots-Tag`, 200 `RedirectMiddleware`, 300 `CanonicalPathMiddleware`, 400 `EntityTagMiddleware`.
- **S4 Endpoints.** Non-page endpoints (`/robots.txt`, `/sitemap.xml`, the IndexNow key file) are mapped by an `IEndpointModule` in the task's folder (architecture section 2.3).
- **S5 Options.** Options classes are bound from the task's configuration fragment with `ValidateDataAnnotations().ValidateOnStart()`. No threshold, limit or crawler name is a constant in code (TECH-13).
- **S6 Absolute URLs.** The only source of the public origin is `SeoOptions.PublicOrigin` (`Seo:PublicOrigin`, default `https://virtualeconomyindex.com`). Use `IAbsoluteUrlBuilder.Build(path)` from SEO-001.
- **S7 Data access.** Read data only through the read-model query interfaces of `docs/07-data-model.md` section 7 (`I<Name>Query.GetAsync`). The single exception is SEO-032, which writes and says so.
- **S8 Tests.** Unit tests use xUnit with fake queries and `FakeTimeProvider`. Integration tests carry `[Trait("Category", "Integration")]` and use `WebApplicationFactory` with the `DatabaseFixture` sample data set (architecture section 12, data model section 5).
- **S9 Text.** Visible or emitted English text (title patterns, sentences) lives in `.resx` files under `Resources/Seo/<Folder>/` and is read through `IStringLocalizer<T>` (TECH-12). No abbreviated identifiers (TECH-14).
- **S10 Stop rule.** If a file that a step says "exists" is missing, or a dependency's type has a different shape from the one this file states, stop, change nothing outside the owned paths, and report it in the completion note under "Follow-up needed".

## Choices made where the specification documents disagree

The decisions file is silent on each of these; the choice is listed so that implementers do not re-decide it.

| Topic | Documents | Choice used in this file |
|---|---|---|
| Who builds sitemap files | Playbook 4.6 says the worker generates and stores files; architecture 2.3 says the web host streams them from `ISitemapSectionProvider` | Architecture: the web host streams; the worker only assigns file names (`SitemapAssignmentJob`) |
| `Cache-Control` values | Playbook 4.9 and architecture 3.3 give different numbers | Architecture 3.3 policy names and defaults, all in configuration; playbook 4.9 adds only the 60-second release window |
| `robots.txt` content | Playbook 4.5 omits `/go/`; decisions section 5 says `/go/` is disallowed | Playbook text plus `Disallow: /go/` |
| `BreadcrumbList` emitter | Design system 4.5 says the Breadcrumb component emits it; playbook 5.1 requires one `@graph` per page | The head emits it once from `PageMetadata.Breadcrumb`; the crawl test fails on a second copy |
| Nightly internal link graph job | Playbook 6.6 requires it; architecture 4.2 has no such job | The crawl test (SEO-031) produces the orphan report |
| Page indexing report | Playbook 2.5 reads Search Console's report; architecture 4.2 has only `SearchConsoleInspectionJob` (URL Inspection API) | SEO-033 imports the report figures by command; the job supplies per-URL states |
| Administration commands | No document defines how a host runs a command | SEO-032 defines `--seo-command=<name>` through a hosted service, with no `Program.cs` edit |
| Sitemap contract file | Architecture 2.3 places `ISitemapSectionProvider` in `Web/Seo/Sitemaps/` but calls it a composition contract of the skeleton | SEO-011 creates it only if the skeleton did not |

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| SEO-001 | Page metadata contract and public page model | 0 | `contract:PublicPageModel`, `contract:PageMetadata`, `seo:middleware-pipeline` |
| SEO-002 | Document head tag helper: title, description, canonical, robots meta | 0 | `seo:head-meta`, `seo:canonical`, `seo:robots-meta` |
| SEO-003 | Index-state page filter | 0 | `seo:index-state-filter` |
| SEO-004 | Game slug route constraint | 0 | `seo:game-route-constraint` |
| SEO-005 | URL normalisation middleware | 0 | `seo:url-normalisation` |
| SEO-006 | Redirect middleware on the redirect table | 0 | `seo:redirects` |
| SEO-007 | Query parameter and pagination rules | 0 | `seo:query-parameters` |
| SEO-008 | Output cache policies | 0 | `seo:output-cache-policies` |
| SEO-009 | HTTP cache header policy helper, entity tags and conditional requests | 0 | `seo:cache-headers` |
| SEO-010 | robots.txt and the staging no-index header | 0 | `seo:robots-txt` |
| SEO-011 | Sitemap index and sitemap file endpoints | 0 | `seo:sitemap-index` |
| SEO-012 | Static pages sitemap section | 0 | `seo:sitemap-static` |
| SEO-013 | Programmatic pages sitemap section | 1 | `seo:sitemap-programmatic`, `seo:sitemaps` |
| SEO-014 | IndexNow key file and client | 0 | `seo:indexnow` |
| SEO-015 | Structured data core: graph, `WebPage` and `BreadcrumbList` | 0 | `seo:structured-data-core`, `seo:structured-data-webpage`, `seo:structured-data-breadcrumb` |
| SEO-016 | Structured data: `Organization` and `WebSite` for the home page | 0 | `seo:structured-data-organization` |
| SEO-017 | Structured data: `Product` with `AggregateOffer` for item and variant pages | 1 | `seo:structured-data-item` |
| SEO-018 | Structured data: case pages and the `Product` test batch | 1 | `seo:structured-data-case` |
| SEO-019 | Structured data: `CollectionPage` with `ItemList` for collection, list and movers pages | 1 | `seo:structured-data-item-list` |
| SEO-020 | Structured data: `Dataset` for index and statistics pages | 1 | `seo:structured-data-dataset` |
| SEO-021 | Structured data: `Article` for article, release and methodology pages | 1 | `seo:structured-data-article` |
| SEO-022 | Structured data: `DefinedTerm` for glossary terms | 1 | `seo:structured-data-defined-term` |
| SEO-023 | Structured data: `ProfilePage` and `Person` for author pages | 0 | `seo:structured-data-profile-page` |
| SEO-024 | Open Graph and social card tags | 0 | `seo:open-graph` |
| SEO-025 | Title, description, heading and alternative text pattern helpers | 0 | `seo:title-patterns`, `seo:image-alternative-text` |
| SEO-026 | Descriptive-text sentence template engine | 1 | `seo:descriptive-text` |
| SEO-027 | Sentence families for item and variant pages | 1 | `seo:descriptive-text-item` |
| SEO-028 | Sentence families for case, collection and list pages | 1 | `seo:descriptive-text-case`, `seo:descriptive-text-group` |
| SEO-029 | Internal link module rules and anchor text | 1 | `seo:link-modules` |
| SEO-030 | Language path and hreflang scaffolding | 4 | `seo:hreflang` |
| SEO-031 | Automated crawl test against the definition of done | 1 | `seo:crawl-test` |
| SEO-032 | Cohort administration command: list, open, close, prune | 1 | `seo:cohort-administration` |
| SEO-033 | Indexation report import and weekly check | 1 | `seo:indexation-report` |
| SEO-034 | Launch checklist verification | 1 | `seo:launch-checklist` |
| SEO-035 | Release cohort 1 and close phase 1 | 1 | `milestone:phase-1-live` |

## Tasks

### SEO-001 Page metadata contract and public page model

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:PublicPageModel, contract:PageMetadata, seo:middleware-pipeline
- Depends on: milestone:skeleton, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/PublicPageModel.cs`, `site/src/VirtualEconomyIndex.Web/Seo/PageMetadata.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Metadata/`, `site/src/VirtualEconomyIndex.Web/Seo/Pipeline/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Seo.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Metadata/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Pipeline/`
- Read first: `docs/06-architecture.md` sections 2.3 and 3.1; `docs/03-search-engine-optimisation-playbook.md` sections 2.1, 3.6 and 4.7

**Goal.** Every public page model inherits one base class and fills one metadata object; every other task in this file reads that object. This is the contract the layout, the page tasks and the rest of this workstream wait for.

**Steps.**
1. Find the existing enumeration `IndexState` (values `Hidden`, `NoIndex`, `Indexable`) in `site/src/VirtualEconomyIndex.Domain/`. Do not declare a second one (rule S10 if it is missing).
2. Create `Seo/Metadata/BreadcrumbEntry.cs`: `public sealed record BreadcrumbEntry(string Text, string? Path);` (`Path` is `null` for the last crumb).
3. Create `Seo/Metadata/OpenGraphMetadata.cs`: a sealed class with settable properties `string Type` (default `"website"`), `string? ImagePath`, `string? ImageAlternativeText`, `DateTime? PublishedAtUtc`, `DateTime? ModifiedAtUtc`, `string? AuthorPath`.
4. Create `Seo/PageMetadata.cs`, a sealed class with: `string Title` (the complete `<title>` text), `string Description`, `string CanonicalPath` (leading and trailing slash; may end in `?page=<n>` for `n` of 2 or more), `IndexState IndexState` (default `IndexState.NoIndex`, so a page that forgets to set it is never indexable), `string? RobotsDirectiveOverride`, `IReadOnlyList<BreadcrumbEntry> Breadcrumb` (default empty), `IList<System.Text.Json.Nodes.JsonObject> StructuredData` (get only, initialised empty), `ISet<string> CacheTags` (get only, ordinal comparer), `DateTime? ContentModifiedAtUtc`, `OpenGraphMetadata OpenGraph` (get only), `int PageNumber` (default 1).
5. Create `Seo/PublicPageModel.cs`: `public abstract class PublicPageModel : PageModel` with `public PageMetadata Metadata { get; } = new();` and nothing else.
6. Create `Seo/Metadata/SeoOptions.cs` bound from section `Seo`: `PublicOrigin` (required, absolute URL without trailing slash), `SiteName` (default `Virtual Economy Index`), `ForceNoIndex` (bool, default `false`), `DefaultSocialImagePath` (default `/images/social-default.png`). Create `Configuration/Web.Seo.json` with those defaults and `PublicOrigin` `https://virtualeconomyindex.com`.
7. Create `Seo/Metadata/IAbsoluteUrlBuilder.cs` and `AbsoluteUrlBuilder.cs`: `string Build(string pathAndQuery)` returns `PublicOrigin` plus the path; it throws `ArgumentException` when the path does not start with `/`.
8. Create `Seo/Metadata/ISeoHeadContributor.cs`: `int Order { get; }` and `void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output);`. SEO-002, SEO-015 and SEO-024 implement it.
9. Create `Seo/Pipeline/ISeoMiddlewareRegistration.cs` (`int Order { get; }`, `void Configure(IApplicationBuilder application);`) and `Seo/Pipeline/SeoPipelineStartupFilter.cs`, an `IStartupFilter` that resolves every `ISeoMiddlewareRegistration`, sorts by `Order` ascending, calls `Configure` on each, then calls `next`. Because it is a startup filter, these middleware run before everything in `Program.cs`.
10. Create `Seo/Metadata/SeoMetadataServiceCollectionExtensions.cs` (`AddSeoMetadata`) and `SeoMetadataModule.cs`; register the options, `IAbsoluteUrlBuilder` (singleton) and the startup filter.
11. Tests: `AbsoluteUrlBuilderTests` (origin joined once, bad path throws); `PageMetadataTests` (defaults: `NoIndex`, page 1, empty lists); `SeoPipelineStartupFilterTests` (three fake registrations with orders 300, 100, 200 run in the order 100, 200, 300).

**Acceptance.**
- [ ] `PublicPageModel` and `PageMetadata` exist with exactly the members listed in steps 4 and 5.
- [ ] `grep -r "enum IndexState" site/src/VirtualEconomyIndex.Web` returns nothing.
- [ ] The three test classes pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Rendering anything into the head (SEO-002), the 404 behaviour (SEO-003), any middleware (SEO-005, SEO-006, SEO-009, SEO-010).

### SEO-002 Document head tag helper: title, description, canonical, robots meta

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:head-meta, seo:canonical, seo:robots-meta
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Head/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Head/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1, 3.1 and 3.6; `docs/06-architecture.md` section 3.1

**Goal.** One tag, `<seo-head />`, placed by the layout inside `<head>`, writes the title, meta description, canonical link and robots meta from `PageMetadata`, and calls every other head contributor.

**Steps.**
1. Create `Seo/Head/SeoHeadTagHelper.cs` with `[HtmlTargetElement("seo-head", TagStructure = TagStructure.WithoutEndTag)]`. It reads the page model from `ViewContext.ViewData.Model`; when the model is a `PublicPageModel` it uses its `Metadata`, otherwise it uses a new `PageMetadata` whose `Title` is `SeoOptions.SiteName` and whose `RobotsDirectiveOverride` is `noindex, nofollow` (error pages and account pages). It sets `output.TagName = null` and appends the output of every `ISeoHeadContributor` in ascending `Order`.
2. Create `Seo/Head/CoreHeadContributor.cs` (`Order` 100) that writes, in this order: `<title>` (HTML-encoded `Metadata.Title`); `<meta name="description" content="…">` (omitted when empty); `<link rel="canonical" href="…">` built with `IAbsoluteUrlBuilder` from `Metadata.CanonicalPath` (when `CanonicalPath` is empty, use the lower-cased request path without the query string); `<meta name="robots" content="…">`.
3. Create `Seo/Head/RobotsDirectiveResolver.cs` with `string Resolve(PageMetadata metadata, SeoOptions options)`: `options.ForceNoIndex` gives `noindex, nofollow`; otherwise `RobotsDirectiveOverride` when set; otherwise `Indexable` gives `index, follow, max-image-preview:large`; `NoIndex` and `Hidden` give `noindex, follow`. It never returns `nosnippet`, `max-snippet` or `noarchive`.
4. Create `Seo/Head/SeoHeadServiceCollectionExtensions.cs` (`AddSeoHead`) and `SeoHeadModule.cs`, registering `CoreHeadContributor` as `ISeoHeadContributor` (singleton) and the resolver.
5. Tests in `Seo/Head/`: `RobotsDirectiveResolverTests` (the five cases of step 3); `CoreHeadContributorTests` (canonical is absolute, lower case, ends with `/`; canonical for `CanonicalPath` `/cs2/rifles/?page=2` keeps the parameter; a title containing `<` is encoded; the canonical of a `NoIndex` page is still its own path).

**Acceptance.**
- [ ] A Razor view containing `<seo-head />` and a `PublicPageModel` renders exactly one `<title>`, one canonical link and one robots meta.
- [ ] The tag helper is discoverable through `@addTagHelper *, VirtualEconomyIndex.Web` (no other registration needed).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Editing `Pages/Shared/_Layout.cshtml` (design system workstream places the tag). JSON-LD (SEO-015), Open Graph (SEO-024), title text (SEO-025).

### SEO-003 Index-state page filter

- Phase: 0
- Size: S
- Model: standard
- Provides: seo:index-state-filter
- Depends on: SEO-001, read-model:PageIndexState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/IndexStates/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/IndexStates/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1 and 4.2; `docs/06-architecture.md` section 3.1 rule 4; decision SEO-2

**Goal.** The index state of a page becomes the HTTP status and the robots meta in one place: `Hidden` is a 404, `NoIndex` is served with `noindex, follow`, `Indexable` is served as indexable.

**Steps.**
1. Create `Seo/IndexStates/IndexStatePageFilter.cs` implementing `IAsyncPageFilter`. In `OnPageHandlerExecutionAsync`, run the handler, then, when the handler instance is a `PublicPageModel` and the handler produced a `PageResult` (or no result) and `Metadata.IndexState == IndexState.Hidden`, replace the result with `new NotFoundResult()`.
2. Create `Seo/IndexStates/IPageIndexStateResolver.cs` and `PageIndexStateResolver.cs`: `Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken)` calls `IPageIndexStateQuery.GetAsync(urlPath)` and returns the stored state, or `IndexState.Hidden` when there is no row. Page tasks whose read model carries no state call this.
3. Create `Seo/IndexStates/IndexStatesServiceCollectionExtensions.cs` (`AddIndexStates`) and `IndexStatesModule.cs`: register the resolver (scoped) and add the filter globally with `services.Configure<MvcOptions>(options => options.Filters.Add<IndexStatePageFilter>())`.
4. Tests: `IndexStatePageFilterTests` with a fake page model: `Hidden` gives `NotFoundResult`; `NoIndex` and `Indexable` keep the page result; a handler that already returned `RedirectResult` is not changed; a page model that is not a `PublicPageModel` is not touched. `PageIndexStateResolverTests`: missing row gives `Hidden`.

**Acceptance.**
- [ ] An integration test in `Seo/IndexStates/` requests a sample-data item page whose state is `Hidden` and receives status 404, and one whose state is `NoIndex` and receives 200 (skip with a recorded reason if no item page exists yet).
- [ ] The filter is registered once.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Computing states (`IndexStateEvaluationJob`, ingestion workstream). The robots meta text (SEO-002).

### SEO-004 Game slug route constraint

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:game-route-constraint
- Depends on: SEO-001, read-model:GameList
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/GameSlugRouteConstraint.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Routing/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Routing/`
- Read first: `docs/06-architecture.md` section 3.1 rule 1; decision URL-1

**Goal.** The route token `{gameSlug:game}` matches only slugs of released games, so `/cs2/…` routes never capture `/marketplaces/…` or unknown first segments.

**Steps.**
1. Create `Seo/Routing/IGameSlugCache.cs` and `GameSlugCache.cs` (singleton): `bool Contains(string slug)`. It loads the slugs from `IGameListQuery.GetAsync` through `IServiceScopeFactory`, keeps them in an ordinal `HashSet<string>`, and reloads when the copy is older than `Routing:GameSlugCacheSeconds` (default 600), read with `TimeProvider`. Before the first successful load it returns `false`.
2. Create `Seo/GameSlugRouteConstraint.cs` implementing `IRouteConstraint`; `Match` returns `IGameSlugCache.Contains` of the route value (ordinal comparison, so `CS2` does not match; normalisation is SEO-005).
3. Create `Seo/Routing/RoutingServiceCollectionExtensions.cs` (`AddSeoRouting`) and `RoutingModule.cs`: register the cache, and `services.Configure<RouteOptions>(options => { options.ConstraintMap["game"] = typeof(GameSlugRouteConstraint); options.LowercaseUrls = true; options.AppendTrailingSlash = true; })`.
4. Tests: `GameSlugCacheTests` (hit, miss, reload after 600 seconds with `FakeTimeProvider`, query failure keeps the previous set); `GameSlugRouteConstraintTests` (`cs2` matches, `CS2` and `marketplaces` do not).

**Acceptance.**
- [ ] `Routing:GameSlugCacheSeconds` is read from configuration; no literal 600 in the cache class.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reserved category words (slug generation, data platform workstream).

### SEO-005 URL normalisation middleware

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:url-normalisation
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Normalisation/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Normalisation/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 4.2 to 4.4; `docs/06-architecture.md` section 3.1 rule 2; decisions URL-4 and HOST-4

**Goal.** Any request whose path is not in canonical form is answered with exactly one 301 to the final URL.

**Steps.**
1. Create `Seo/Normalisation/ICanonicalPathResolver.cs` and `CanonicalPathResolver.cs` with `CanonicalUrl Resolve(string path, string queryString)` returning `record CanonicalUrl(string Path, string QueryString, bool Changed)`. Rules, all applied in one call: lower-case the path with the invariant culture; collapse repeated `/`; add a trailing `/` unless the last segment contains a `.` (file-like paths such as `/sitemap.xml`, `/robots.txt`, assets) or the path starts with `/health/`; remove a `page` parameter whose value is `1`, keeping every other parameter in its original order. The path `/` is unchanged.
2. Create `Seo/Normalisation/CanonicalPathMiddleware.cs`: for `GET` and `HEAD` only, call the resolver; when `Changed`, answer status 301 with `Location` set to path plus query (relative, so host and scheme redirects stay with Caddy and Cloudflare, HOST-4) and `Cache-Control: public, max-age=3600`. Other methods pass through.
3. Create `Seo/Normalisation/CanonicalPathMiddlewareRegistration.cs` implementing `ISeoMiddlewareRegistration` with `Order` 300, plus `NormalisationServiceCollectionExtensions.cs` (`AddUrlNormalisation`) and `NormalisationModule.cs`.
4. Tests: `CanonicalPathResolverTests` as a theory: `/CS2/Items/AK-47-Redline` → `/cs2/items/ak-47-redline/`; `/cs2/rifles` → `/cs2/rifles/`; `/cs2/rifles/?page=1` → `/cs2/rifles/`; `/cs2/rifles/?page=1&sort=price` → `/cs2/rifles/?sort=price`; `/cs2/rifles/?page=2` unchanged; `/sitemap.xml`, `/robots.txt`, `/styles/site.3f2a.css`, `/health/ready` and `/` unchanged; `//cs2//` → `/cs2/`. `CanonicalPathMiddlewareTests`: a POST is not redirected; a changed GET gives 301 with one `Location`.

**Acceptance.**
- [ ] An integration test requests `/CS2/Items/AK-47-Redline?page=1` and receives one 301 whose `Location` is `/cs2/items/ak-47-redline/`; following it does not redirect again.
- [ ] No 302 is produced anywhere in this folder.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `www` to root host and HTTP to HTTPS (Caddy, operations workstream). Renamed slugs (SEO-006). Canonical tags for parameter URLs (SEO-007).

### SEO-006 Redirect middleware on the redirect table

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:redirects
- Depends on: SEO-005, read-model:Redirects
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Redirects/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoRedirects.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Redirects/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 4.2, 4.3 and 4.11; `docs/07-data-model.md` section 2.4 (`url_redirects`); decision URL-5

**Goal.** A renamed or merged slug answers 301 to its final URL, and a page created in error answers 410, in the same single hop as normalisation.

**Steps.**
1. Create `Seo/Redirects/IRedirectTable.cs` and `RedirectTable.cs` (singleton): `bool TryGet(string normalisedPath, out RedirectEntry entry)` with `record RedirectEntry(string? ToPath, int StatusCode)`. It loads all rows from `IRedirectsQuery.GetAsync` through `IServiceScopeFactory` into an ordinal dictionary keyed by `from_path`, refreshed every `Redirects:CacheSeconds` (default 300, in `Configuration/Web.SeoRedirects.json`). While loading, it follows chains inside the table (a target that is itself a `from_path`) up to 5 steps so that every entry points at a final path, and logs a warning with both paths for each chain found.
2. Create `Seo/Redirects/RedirectMiddleware.cs`: for `GET` and `HEAD`, compute the normalised path with `ICanonicalPathResolver` (SEO-005) first, then look it up. Status 301 with a target: answer 301, `Location` = target plus the original query string without `page=1`, `Cache-Control: public, max-age=3600`. Status 410: answer 410 with an empty body and `Cache-Control: public, max-age=3600`. No entry: call the next middleware.
3. Create `Seo/Redirects/RedirectMiddlewareRegistration.cs` (`Order` 200, so it runs before `CanonicalPathMiddleware`), `RedirectsServiceCollectionExtensions.cs` (`AddRedirects`) and `RedirectsModule.cs`.
4. Tests: `RedirectTableTests` (lookup, refresh after 300 seconds, chain `a → b → c` resolved to `a → c` and `b → c`, a loop `a → b → a` is dropped and logged); `RedirectMiddlewareTests` (301, 410, pass-through, query string kept).

**Acceptance.**
- [ ] An integration test using the sample-data redirect row requests the old path in upper case without a trailing slash and receives exactly one 301 to the new path.
- [ ] A 410 row returns status 410, not 404.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Writing redirect rows (data platform workstream, data model section 4). The marketplace comparison reverse-order redirect (WEB-038).

### SEO-007 Query parameter and pagination rules

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:query-parameters
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/QueryParameters/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/QueryParameters/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 3.6 and 4.4; decision URL-4

**Goal.** Page tasks get the canonical path, the page number and pagination links from one helper, so every list behaves the same: bare canonical for sort and filter URLs, self-canonical for page 2 and later, 404 beyond the last page.

**Steps.**
1. Create `Seo/QueryParameters/PageNumberParser.cs`: `static bool TryParse(IQueryCollection query, out int pageNumber)`. Missing `page` gives 1 and `true`; an integer of 2 or more gives that value and `true`; `1`, `0`, negatives, non-integers, leading zeros and repeated `page` keys give `false` (the page model then returns `NotFound()`; `?page=1` never reaches a page because SEO-005 redirects it).
2. Create `Seo/QueryParameters/ICanonicalPathBuilder.cs` and `CanonicalPathBuilder.cs`: `string Build(string barePath, IQueryCollection query)`. Result: `barePath + "?page=" + n` when `page` is the only query parameter and `n` is 2 or more; otherwise `barePath` (so `sort`, `direction`, `window`, `range`, `columns`, filter parameters, `utm_*` and unknown parameters all canonicalise to the bare URL).
3. Create `Seo/QueryParameters/PaginationWindow.cs`: `static PaginationWindow? Create(int currentPage, int totalItems, int pageSize)` returning `null` when `currentPage` is above the last page (caller returns 404), otherwise `TotalPages`, `HasPrevious`, `HasNext` and `IReadOnlyList<int?> PageNumbers` (every page when there are 10 or fewer pages; otherwise first, last and two either side of the current page, with `null` marking a gap). A list with zero items has one page.
4. Create `Seo/QueryParameters/QueryStringWriter.cs`: `static string Write(IEnumerable<KeyValuePair<string, string?>> parameters)` emits parameters in ordinal alphabetical order of name, URL-encoded, skipping null and empty values and skipping `page` when it is `1`.
5. Create `QueryParametersServiceCollectionExtensions.cs` (`AddSeoQueryParameters`) and `QueryParametersModule.cs`.
6. Tests, one class per type, covering each rule above; `CanonicalPathBuilderTests` must include `?page=2&sort=price` → bare path and `?utm_source=x` → bare path.

**Acceptance.**
- [ ] `PaginationWindow.Create(3, 250, 100)` has pages 1, 2, 3; `Create(4, 250, 100)` is `null`; `Create(7, 2000, 100)` has numbers `1, null, 5, 6, 7, 8, 9, null, 20`.
- [ ] No type in this folder emits `rel="prev"` or `rel="next"`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Pagination component markup (design system workstream). The ` - Page {n}` title suffix (SEO-025).

### SEO-008 Output cache policies

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:output-cache-policies
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/OutputCachePolicyNames.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Caching/Policies/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCaching.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Caching/Policies/`
- Read first: `docs/06-architecture.md` sections 3.3, 3.4 and 8 (keys `Caching:*`); `docs/03-search-engine-optimisation-playbook.md` section 4.9

**Goal.** The named output cache policies of the architecture exist, are configured from `Caching:Policies:<Name>`, and tag each cached response with the page's cache tags so invalidation by tag works.

**Steps.**
1. Create `Seo/OutputCachePolicyNames.cs`, a static class with string constants `Home`, `GameHub`, `ItemList`, `ItemPage`, `Marketplace`, `Index`, `Tool`, `Editorial`, `Update`, `Sitemap` (the constant value equals its name). `Update` is this file's addition for release pages (playbook 4.9, 60-second window).
2. Create `Seo/Caching/Policies/CachePolicyOptions.cs` (`DurationSeconds`, `SharedMaximumAgeSeconds`, `BrowserMaximumAgeSeconds`, `StaleWhileRevalidateSeconds`, all `int`, range 0 to 86400) and `CachingOptions.cs` (`Dictionary<string, CachePolicyOptions> Policies`). Create `Configuration/Web.SeoCaching.json` with the defaults of architecture 3.3: `Home` 60/60/60/0, `GameHub` 120/120/60/0, `ItemList` 300/300/60/0, `ItemPage` 600/300/60/86400, `Marketplace` 600/600/60/0, `Index` 300/300/60/0, `Tool` 300/300/60/0, `Editorial` 3600/3600/60/0, `Update` 60/3600/0/3600, `Sitemap` 3600/3600/3600/0 (order: duration, shared, browser, stale-while-revalidate). Validation fails at start when a name in `OutputCachePolicyNames` has no entry.
3. Create `Seo/Caching/Policies/TaggedOutputCachePolicy.cs` implementing `IOutputCachePolicy`: in `CacheRequestAsync` enable caching for `GET` and `HEAD` only, set `ResponseExpirationTimeSpan` from `DurationSeconds`, and vary by the full query string (`CacheVaryByRules.QueryKeys = "*"`); in `ServeResponseAsync` do nothing; in `ServeFromCacheAsync` do nothing. Do not cache when the response status is 500 or above or the response sets a cookie.
4. Create `Seo/Caching/Policies/CacheTagPageFilter.cs` (`IAsyncResultFilter`): before the result executes, when the handler is a `PublicPageModel`, add every `Metadata.CacheTags` entry to `HttpContext.Features.Get<IOutputCacheFeature>()?.Context.Tags`.
5. Create `OutputCachePoliciesServiceCollectionExtensions.cs` (`AddOutputCachePolicies`) and `OutputCachePoliciesModule.cs`: `services.AddOutputCache(options => { options.SizeLimit = 256 MB; options.MaximumBodySize = 1 MB; one AddPolicy per name })` and register the filter globally through `MvcOptions.Filters`. The skeleton's `Program.cs` calls `UseOutputCache()`; if it does not, apply rule S10.
6. Tests: `CachingOptionsValidationTests` (missing policy fails start); `CacheTagPageFilterTests` (tags copied); an integration test that requests one cached page twice and asserts the second response is served without invoking the page handler (count calls through a fake query), then evicts by tag with `IOutputCacheStore.EvictByTagAsync` and asserts the handler runs again.

**Acceptance.**
- [ ] `[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]` compiles and caches for the configured duration.
- [ ] Changing `Caching:Policies:Home:DurationSeconds` in configuration changes the duration without a code change.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `Cache-Control`, `ETag` and `Last-Modified` headers (SEO-009). `CacheInvalidationListener` (foundation or data platform workstream, architecture 3.4).

### SEO-009 HTTP cache header policy helper, entity tags and conditional requests

- Phase: 0
- Size: M
- Model: senior
- Provides: seo:cache-headers
- Depends on: SEO-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Caching/Headers/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Caching/Headers/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 4.2, 4.7 and 4.9; `docs/06-architecture.md` sections 3.3 and 3.5

**Goal.** Every public HTML response carries the `Cache-Control` of its policy, a strong `ETag`, a `Last-Modified` equal to the page's content modified time, never a `Set-Cookie`, and answers conditional requests with 304.

**Steps.**
1. Create `Seo/Caching/Headers/ICacheControlHeaderBuilder.cs` and `CacheControlHeaderBuilder.cs`: `string Build(string policyName)` returns `public, max-age={Browser}, s-maxage={Shared}` plus `, stale-while-revalidate={n}` when `n` is above 0, from `CachingOptions` (SEO-008). `string BuildForUpdate(DateOnly publishedOn)` returns the `Update` policy with `s-maxage=60` while `TimeProvider` today is within `Caching:ReleaseWindowDays` (default 7, add it to the options class in this folder as `CacheHeaderOptions`, bound from `Caching`) of `publishedOn`, otherwise the configured `Update` value. Constants `PrivateNoStore = "private, no-store"` and `NotFound = "public, s-maxage=60"`.
2. Create `Seo/Caching/Headers/CacheHeaderPageFilter.cs` (`IAsyncResultFilter`, registered globally): for a `PublicPageModel` handler, read the endpoint's `OutputCacheAttribute.PolicyName`; when present and the result is a `PageResult`, set `Cache-Control` with the builder (unless the page already set one, which is how WEB-034 applies `BuildForUpdate`) and set `Last-Modified` from `Metadata.ContentModifiedAtUtc` (RFC 1123, omitted when null). When the handler has no `OutputCacheAttribute`, set `Cache-Control: private, no-store`. For `NotFoundResult` set `public, s-maxage=60`.
3. Create `Seo/Caching/Headers/EntityTagMiddleware.cs`: for `GET` and `HEAD` whose response is status 200 with content type `text/html` and a body of at most 1 MB, buffer the body, compute the SHA-256 of the bytes, set `ETag` to the first 32 hexadecimal characters in double quotes (strong tag), and answer 304 with no body when `If-None-Match` contains that tag, or when `If-None-Match` is absent and `If-Modified-Since` is not earlier than `Last-Modified`. Larger or non-HTML responses stream through untouched. Responses with status 500 or above get `Cache-Control: no-store`.
4. Create `EntityTagMiddlewareRegistration.cs` (`Order` 400), `CacheHeadersServiceCollectionExtensions.cs` (`AddCacheHeaders`) and `CacheHeadersModule.cs`.
5. Tests: `CacheControlHeaderBuilderTests` (each policy string; the update window boundary at day 7 and day 8 with `FakeTimeProvider`); `EntityTagMiddlewareTests` (same body gives same tag; `If-None-Match` hit gives 304 with empty body and the same `ETag`; a 404 is not tagged; a 2 MB body streams untouched); `CacheHeaderPageFilterTests`.
6. Integration test `PublicResponsesNeverSetCookiesTests`: enumerate every endpoint from `EndpointDataSource` whose route pattern has no parameters and does not start with `/account`, `/search`, `/health`, `/go`, `/webhooks` or `/preferences`, request each, and assert there is no `Set-Cookie` header and that `Cache-Control` starts with `public`.

**Acceptance.**
- [ ] A second request with the `ETag` of the first returns 304.
- [ ] The visible content modified time, `Last-Modified` and `PageMetadata.ContentModifiedAtUtc` are the same instant in the integration test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The Cloudflare cache rule (operations workstream). Fingerprinted asset headers (design system workstream). Maintenance mode 503 (operations workstream).

### SEO-010 robots.txt and the staging no-index header

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:robots-txt
- Depends on: SEO-001, SEO-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Robots/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoRobots.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Robots/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 3.6 and 4.5; decisions SEO-6, HOST-4 and section 5 (`/go/`)

**Goal.** `GET /robots.txt` returns the file of playbook section 4.5 on the public host and a disallow-all file on staging, and staging adds `X-Robots-Tag: noindex, nofollow` to every response.

**Steps.**
1. Create `Seo/Robots/RobotsOptions.cs` bound from `Robots`: `DisallowedPaths` (default `/account/`, `/search/`, `/go/`), `RetrievalCrawlers` (default `OAI-SearchBot`, `ChatGPT-User`, `PerplexityBot`, `Perplexity-User`, `Claude-SearchBot`, `Claude-User`), `TrainingCrawlers` (default `GPTBot`, `ClaudeBot`, `Google-Extended`, `CCBot`, `Applebot-Extended`). Put the defaults in `Configuration/Web.SeoRobots.json`.
2. Create `Seo/Robots/RobotsFileWriter.cs` with `string Write()`. When `SeoOptions.ForceNoIndex` is true it returns `User-agent: *\nDisallow: /\n`. Otherwise it writes three groups in the order of playbook 4.5 (`User-agent: *`; the retrieval crawlers; the training crawlers), each with one `Disallow:` line per `DisallowedPaths` entry followed by the four parameter lines `Disallow: /*?`, `Allow: /*?page=`, `Disallow: /*?page=*&`, `Allow: /*?utm_`, with the two comment lines of the playbook above the second and third groups, then a blank line and `Sitemap: {PublicOrigin}/sitemap.xml`.
3. Create `Seo/Robots/RobotsEndpointModule.cs` (`IEndpointModule`): `GET /robots.txt` returns the text as `text/plain; charset=utf-8` with `Cache-Control: public, max-age=3600` and `.CacheOutput(OutputCachePolicyNames.Sitemap)`.
4. Create `Seo/Robots/ForcedNoIndexMiddleware.cs` and `ForcedNoIndexMiddlewareRegistration.cs` (`Order` 100): when `SeoOptions.ForceNoIndex` is true, add `X-Robots-Tag: noindex, nofollow` to every response in `Response.OnStarting`.
5. Create `RobotsServiceCollectionExtensions.cs` (`AddRobots`) and `RobotsModule.cs`.
6. Tests: `RobotsFileWriterTests` compares the production output with an expected text stored in the test (the playbook file with `Disallow: /go/` added after `/search/` in each group) and checks the staging output; `ForcedNoIndexMiddlewareTests`.

**Acceptance.**
- [ ] `GET /robots.txt` returns status 200, content type `text/plain`, and a last line `Sitemap: https://virtualeconomyindex.com/sitemap.xml` with default configuration.
- [ ] With `Seo:ForceNoIndex=true` every response, including 404, carries `X-Robots-Tag: noindex, nofollow`.
- [ ] No path under `/styles/`, `/scripts/` or `/images/` is disallowed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The file on `api.virtualeconomyindex.com` (API workstream). HTTP basic authentication on staging and crawler rate limiting (operations workstream). Verifying crawler tokens on vendor documentation (SEO-034).

### SEO-011 Sitemap index and sitemap file endpoints

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:sitemap-index
- Depends on: SEO-001, SEO-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoSitemaps.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Sitemaps/`
- Read first: `docs/06-architecture.md` section 2.3 (sitemap section contract); `docs/03-search-engine-optimisation-playbook.md` sections 4.6, 4.7 and 4.12; decision SEO-5

**Goal.** `/sitemap.xml` lists every file of every registered `ISitemapSectionProvider`, and `/sitemaps/{fileName}.xml` streams one file with `<loc>` and `<lastmod>` only.

**Steps.**
1. If `Seo/Sitemaps/ISitemapSectionProvider.cs`, `SitemapFile.cs` and `SitemapUrl.cs` do not exist, create them exactly as written in architecture section 2.3 (one type per file). If they exist, leave them unchanged.
2. Create `Seo/Sitemaps/SitemapOptions.cs` bound from `Sitemaps`: `MaximumUrlsPerFile` (default 10000, range 1 to 50000). Create `Configuration/Web.SeoSitemaps.json`.
3. Create `Seo/Sitemaps/ISitemapAlternateProvider.cs`: `IReadOnlyList<SitemapAlternate> GetAlternates(string path)` with `record SitemapAlternate(string LanguageTag, string Path)`. No implementation in this task (SEO-030 adds one); the writer treats "no provider registered" as "no alternates".
4. Create `Seo/Sitemaps/SitemapXmlWriter.cs` using `XmlWriter` with `Async = true` and UTF-8 without a byte order mark: `WriteIndexAsync(Stream, IEnumerable<SitemapFile>)` writes `<sitemapindex>` with `<sitemap><loc>{origin}/sitemaps/{FileName}</loc><lastmod>…</lastmod></sitemap>`; `WriteUrlSetAsync(Stream, IAsyncEnumerable<SitemapUrl>)` writes `<urlset>` with `<url><loc>` (absolute, through `IAbsoluteUrlBuilder`) and `<lastmod>` (`yyyy-MM-ddTHH:mm:ssZ`). It never writes `priority` or `changefreq`. It stops with an `InvalidOperationException` when a file exceeds `MaximumUrlsPerFile`. When alternates exist it adds the `xhtml` namespace and one `xhtml:link rel="alternate"` per alternate.
5. Create `Seo/Sitemaps/SitemapEndpointModule.cs` (`IEndpointModule`): `GET /sitemap.xml` collects `GetFilesAsync` from every provider, orders by `FileName` (ordinal) and writes the index; `GET /sitemaps/{fileName}` (file name ends in `.xml`, matches `^[a-z0-9-]+\.xml$`) finds the provider whose `GetFilesAsync` contains the name and streams `GetUrlsAsync`; unknown names return 404. Both respond `application/xml; charset=utf-8`, `Cache-Control: public, max-age=3600`, with `.CacheOutput(OutputCachePolicyNames.Sitemap)`. Two providers returning the same file name is a start-up error logged at `Critical` and the duplicate is omitted.
6. Create `SitemapsServiceCollectionExtensions.cs` (`AddSitemaps`) and `SitemapsModule.cs`.
7. Tests: `SitemapXmlWriterTests` (valid XML against the sitemap namespace `http://www.sitemaps.org/schemas/sitemap/0.9`, no `priority`, limit enforced); `SitemapEndpointTests` (integration, two fake providers: index lists both files; file endpoint streams; unknown file 404; file with no URLs is omitted from the index).

**Acceptance.**
- [ ] `/sitemap.xml` with no providers returns a valid empty `<sitemapindex>` with status 200.
- [ ] Every `<loc>` starts with `https://virtualeconomyindex.com/` under default configuration.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any provider (SEO-012, SEO-013, and area providers in the page tasks). File assignment (`SitemapAssignmentJob`, ingestion workstream).

### SEO-012 Static pages sitemap section

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:sitemap-static
- Depends on: SEO-011, read-model:PageIndexState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/StaticPages/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Sitemaps/StaticPages/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1 (cohort 0) and 4.6; `docs/06-architecture.md` section 2.3

**Goal.** Hand-made pages that have no row in `page_index_states` (home, hubs, company and legal pages) reach the sitemap through one section named `static`, without each page area writing a full provider.

**Steps.**
1. Create `Seo/Sitemaps/StaticPages/IStaticSitemapPathSource.cs`: `IAsyncEnumerable<SitemapUrl> GetUrlsAsync(CancellationToken cancellationToken);`. Page tasks implement it in their own folder and register it as a scoped service in their module.
2. Create `Seo/Sitemaps/StaticPages/StaticPagesSitemapProvider.cs` implementing `ISitemapSectionProvider` with `SectionName` `static`. `GetFilesAsync` gathers the URLs of every `IStaticSitemapPathSource`, removes duplicates by path (ordinal), removes every path for which `IPageIndexStateQuery.GetAsync(path)` returns a row (those pages belong to SEO-013), sorts by path, and returns files `static-1.xml`, `static-2.xml`, … of at most `SitemapOptions.MaximumUrlsPerFile` URLs, each with `LastModifiedUtc` equal to the newest URL in it. `GetUrlsAsync(fileName)` returns that file's slice.
3. Create `StaticPagesSitemapServiceCollectionExtensions.cs` (`AddStaticPagesSitemap`) and `StaticPagesSitemapModule.cs`.
4. Tests: `StaticPagesSitemapProviderTests` with two fake sources: union, duplicate removed, a path with an index-state row removed, split at the limit (set the limit to 2), no sources gives no files.

**Acceptance.**
- [ ] With one fake source returning `/` and `/about/`, `/sitemaps/static-1.xml` lists both.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Implementing sources for real pages (each page task does its own).

### SEO-013 Programmatic pages sitemap section

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:sitemap-programmatic, seo:sitemaps
- Depends on: SEO-011, SEO-012, read-model:SitemapFiles, read-model:SitemapUrls, job:SitemapAssignmentJob
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/ProgrammaticPages/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Sitemaps/ProgrammaticPages/`
- Read first: `docs/06-architecture.md` sections 2.3 and 4.2 (`SitemapAssignmentJob`); `docs/03-search-engine-optimisation-playbook.md` sections 4.6 and 4.7; `docs/07-data-model.md` section 2.4 (`page_index_states`)

**Goal.** Every page that the worker assigned to a sitemap file (gated cohort files such as `cs2-items-cohort-01-1.xml` and ungated editorial files such as `learn-1.xml`) is served by one generic provider that reads the stored assignment.

**Steps.**
1. Create `Seo/Sitemaps/ProgrammaticPages/ProgrammaticPagesSitemapProvider.cs` implementing `ISitemapSectionProvider`, `SectionName` `programmatic`. `GetFilesAsync` returns the rows of `ISitemapFilesQuery.GetAsync` mapped to `SitemapFile` (file name ending in `.xml`; append `.xml` when the stored name has no extension). `GetUrlsAsync(fileName)` yields the rows of `ISitemapUrlsQuery.GetAsync(fileName)` mapped to `SitemapUrl`.
2. The provider trusts the query to return only `Indexable` rows; add a defensive check that skips and logs (warning, once per file) any path containing `?` or not ending in `/`.
3. Create `ProgrammaticPagesSitemapServiceCollectionExtensions.cs` (`AddProgrammaticPagesSitemap`) and `ProgrammaticPagesSitemapModule.cs` (scoped registration as `ISitemapSectionProvider`).
4. Tests: unit test with fake queries (mapping, extension rule, bad path skipped); integration test against the sample data set asserting that `/sitemap.xml` lists at least one cohort file, that every URL in it returns 200 when requested, and that no `NoIndex` or `Hidden` sample page appears in any file.

**Acceptance.**
- [ ] The sample data's 20 `Indexable` pages appear in sitemap files and its `NoIndex` variant pages do not.
- [ ] No URL appears in two files across this provider and the `static` section (asserted in the integration test).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing file names or cohorts (`SitemapAssignmentJob`). Submitting files to Search Console (SEO-034, SEO-035).

### SEO-014 IndexNow key file and client

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:indexnow
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/IndexNow/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoIndexNow.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/IndexNow/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 4.8; `docs/06-architecture.md` sections 4.2 (`IndexNowSubmissionJob`) and 8 (`IndexNow:*`); decision SEO-5

**Goal.** The site proves ownership to IndexNow by serving its key file, and the web host has a small client for manual and test submissions. The scheduled queue stays in the worker's `IndexNowSubmissionJob`.

**Steps.**
1. Create `Seo/IndexNow/IndexNowOptions.cs` bound from `IndexNow`: `Enabled` (bool, default `false`), `Key` (string; when `Enabled` it must match `^[0-9a-f]{32}$`), `EndpointAddress` (default `https://api.indexnow.org/indexnow`), `MaximumUrlsPerRequest` (default 10000). Create `Configuration/Web.SeoIndexNow.json` without a key (the key comes from the environment variable `IndexNow__Key`).
2. Create `Seo/IndexNow/IndexNowKeyEndpointModule.cs`: `GET /{keyFile:regex(^[0-9a-f]{{32}}\.txt$)}` returns the key as `text/plain` when the file name equals `Key + ".txt"` and `Enabled` is true, otherwise 404.
3. Create `Seo/IndexNow/IIndexNowClient.cs` and `IndexNowClient.cs` (typed `HttpClient`, registered with `AddHttpClient` and the standard resilience handler): `Task<IndexNowResult> SubmitAsync(IReadOnlyCollection<string> paths, CancellationToken cancellationToken)`. It posts JSON `{ "host", "key", "keyLocation", "urlList" }` (host and absolute URLs from `SeoOptions.PublicOrigin`) in batches of `MaximumUrlsPerRequest`. `IndexNowResult` is a record `(int SubmittedCount, int StatusCode, IndexNowOutcome Outcome)` with outcomes `Accepted` (200 or 202), `RetryLater` (429), `KeyRejected` (403 or 422, logged at `Critical`), `Failed` (anything else), `Disabled` (not enabled; nothing sent).
4. Create `IndexNowServiceCollectionExtensions.cs` (`AddIndexNow`) and `IndexNowModule.cs`.
5. Tests with a stub `HttpMessageHandler`: request body shape; batching at the limit; each outcome mapping; `Disabled` sends nothing. Integration test: key endpoint returns the key for the right name and 404 for another 32-character name and when disabled. No test calls the real endpoint.

**Acceptance.**
- [ ] With `IndexNow:Enabled=true` and a key, `GET /<key>.txt` returns the key with status 200.
- [ ] The client never sends a request to Google; the only host is the configured endpoint.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The submission queue and its once-per-day rule (`IndexNowSubmissionJob`, ingestion workstream; the worker cannot reference the Web project and keeps its own HTTP call). The command that calls this client (SEO-032).

### SEO-015 Structured data core: graph, WebPage and BreadcrumbList

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:structured-data-core, seo:structured-data-webpage, seo:structured-data-breadcrumb
- Depends on: SEO-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Core/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Core/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1, 5.2 (the `WebPage` node), 5.6, 5.8 and 6.3; decision SEO-4

**Goal.** Each page emits exactly one JSON-LD `@graph` holding its breadcrumb and whatever nodes the page task added, and page tasks have a builder for the `WebPage` node.

**Steps.**
1. Create `Seo/StructuredData/Core/StructuredDataIdentifiers.cs` (uses `IAbsoluteUrlBuilder`): `string Website` (`{origin}/#website`), `string Organization` (`{origin}/#organization`), `string ForPage(string path)` (absolute URL), `string ForFragment(string path, string fragment)` (`{absolute}#{fragment}`).
2. Create `Seo/StructuredData/Core/JsonLdFormats.cs`: `static string Money(decimal amount)` (invariant culture, two decimals, no thousands separator), `static string Instant(DateTime utc)` (`yyyy-MM-ddTHH:mm:ssZ`), `static string Date(DateOnly date)`.
3. Create `Seo/StructuredData/Core/IWebPageNodeBuilder.cs` and `WebPageNodeBuilder.cs`: `JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage")` producing `@type`, `@id` and `url` (absolute canonical), `name` (`metadata.Title`), `description` (when given), `dateModified` (when `ContentModifiedAtUtc` has a value), `isPartOf` `{ "@id": Website }`, `mainEntity` `{ "@id": … }` (when given).
4. Create `Seo/StructuredData/Core/BreadcrumbListNodeBuilder.cs`: `JsonObject? Build(IReadOnlyList<BreadcrumbEntry> breadcrumb)` returns `null` for an empty list, otherwise the shape of playbook 5.6: positions from 1; `item` is the absolute URL; the last entry has no `item`.
5. Create `Seo/StructuredData/Core/JsonLdGraphContributor.cs` (`ISeoHeadContributor`, `Order` 300): builds `{ "@context": "https://schema.org", "@graph": [ breadcrumb node (if any), …metadata.StructuredData ] }`, serialises with `System.Text.Json` (default encoder, so `<` is escaped) and writes one `<script type="application/ld+json">`. It writes nothing when the graph is empty. It removes any node whose `@type` is `FAQPage`, `HowTo` or `SoftwareApplication`, any `potentialAction`, `review` and `aggregateRating` property, and logs an error naming the page path when it does (playbook 5.1 and 5.8).
6. Create `StructuredDataCoreServiceCollectionExtensions.cs` (`AddStructuredDataCore`) and `StructuredDataCoreModule.cs`.
7. Tests: breadcrumb builder output equals the playbook 5.6 example for the five crumbs given there; `WebPage` builder output equals the first node of playbook 5.2 for matching input; contributor writes one script, drops forbidden types and properties, writes nothing for an empty graph.

**Acceptance.**
- [ ] A page with a breadcrumb and no other node emits one `<script type="application/ld+json">` containing only the `BreadcrumbList`.
- [ ] `JsonLdFormats.Money(1234.5m)` returns `1234.50`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Every other schema type (SEO-016 to SEO-023). The visible breadcrumb (design system component `Breadcrumb`; it must not emit its own `BreadcrumbList`, see the choices table).

### SEO-016 Structured data: Organization and WebSite for the home page

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:structured-data-organization
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Organization/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoOrganization.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Organization/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.7 and 5.8; decision POS-1

**Goal.** The home page can add the site-wide `Organization` and `WebSite` nodes that every other node refers to by `@id`.

**Steps.**
1. Create `OrganizationOptions.cs` bound from `Seo:Organization`: `Name` (default `Virtual Economy Index`), `AlternateName` (default `VEI`), `Description` (default: the description text of playbook 5.7), `LogoPath` (default `/images/logo-512.png`), `SocialProfileUrls` (list, default empty), `PressPath` (default `/press/`). Create `Configuration/Web.SeoOrganization.json`.
2. Create `IOrganizationNodeBuilder.cs` and `OrganizationNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build()` returns the two nodes of playbook 5.7. `sameAs` is omitted when the list is empty. `WebSite` has no `potentialAction`.
3. Create `StructuredDataOrganizationServiceCollectionExtensions.cs` (`AddStructuredDataOrganization`) and `StructuredDataOrganizationModule.cs`.
4. Tests: output equals the playbook 5.7 example when `SocialProfileUrls` holds one URL; `sameAs` absent when empty; no `potentialAction` key anywhere.

**Acceptance.**
- [ ] Both nodes carry the `@id` values `https://virtualeconomyindex.com/#organization` and `https://virtualeconomyindex.com/#website`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calling the builder (WEB-008 does, on the home page only). The logo file (design system workstream).

### SEO-017 Structured data: Product with AggregateOffer for item and variant pages

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:structured-data-item
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Product/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Product/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1 and 5.2; `docs/02-product-specification.md` section 2.3 (no current price); decisions SEO-4 and URL-3

**Goal.** Item pages and released variant pages emit `WebPage` plus `Product` with `AggregateOffer` in United States dollars, and omit `Product` when there is no current price.

**Steps.**
1. Create `ProductFacts.cs`: `sealed record ProductFacts(string Name, string Description, string ImagePath, string Path, IReadOnlyList<string> CategoryTrail, IReadOnlyList<KeyValuePair<string, string>> Properties, decimal? LowestPrice, decimal? HighestPrice, int OfferCount)`. `CategoryTrail` is for example `Counter-Strike 2`, `Rifles`, `AK-47`; `Properties` is for example `Rarity` → `Classified`, `Collection` → `The Phoenix Collection`.
2. Create `IProductNodeBuilder.cs` and `ProductNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, ProductFacts facts)`. When `LowestPrice` is `null` or `OfferCount` is below 1 it returns only the `WebPage` node (no `mainEntity`). Otherwise it returns the `WebPage` node with `mainEntity` `{path}#product` and the `Product` node of playbook 5.2: `@id`, `name`, `description`, `image` (absolute), `url`, `category` (trail joined with ` > `), `additionalProperty` (one `PropertyValue` per entry; omitted when empty), `offers` `{ "@type": "AggregateOffer", "priceCurrency": "USD", "lowPrice", "highPrice", "offerCount" }` with prices from `JsonLdFormats.Money`. `HighestPrice` falls back to `LowestPrice` when null. Never add `review`, `aggregateRating`, `brand` or a single `Offer`.
3. Create `StructuredDataProductServiceCollectionExtensions.cs` (`AddStructuredDataProduct`) and `StructuredDataProductModule.cs`.
4. Tests: output equals the playbook 5.2 example for matching facts; no price gives one node; one marketplace still gives `AggregateOffer` with `offerCount` 1; currency is always `USD`.

**Acceptance.**
- [ ] The serialised `lowPrice` of `11.42m` is the string `"11.42"` and `offerCount` is a number.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Mapping the read model to `ProductFacts` (WEB-020 and WEB-024). Case pages (SEO-018).

### SEO-018 Structured data: case pages and the Product test batch

- Phase: 1
- Size: S
- Model: standard
- Provides: seo:structured-data-case
- Depends on: SEO-017
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Case/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCaseStructuredData.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Case/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1 and 5.3; decisions SEO-4 and POS-5

**Goal.** Case pages emit `Product` only for the configured test batch (or for all cases after a recorded roll-out), and the markup never contains odds, return figures or gambling words.

**Steps.**
1. Create `CaseStructuredDataOptions.cs` bound from `StructuredData:CaseProduct`: `Mode` (enumeration `CaseProductMode` with `None`, `TestBatch`, `All`; default `None`), `TestBatchSlugs` (list of case slugs, default empty), `ForbiddenWords` (default `open`, `unbox`, `win`, `odds`, `expected value`, `return`). Create `Configuration/Web.SeoCaseStructuredData.json`.
2. Create `ICaseNodeBuilder.cs` and `CaseNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string caseSlug, ProductFacts facts)`. It delegates to `IProductNodeBuilder` when `Mode` is `All`, or `TestBatch` and the slug is in `TestBatchSlugs` (ordinal); otherwise it returns only the `WebPage` node. Before delegating it checks `facts.Description`, `facts.Name` aside, and every `Properties` value for a forbidden word (whole word, case-insensitive); when one is found it logs an error and returns only the `WebPage` node.
3. Create `StructuredDataCaseServiceCollectionExtensions.cs` (`AddStructuredDataCase`) and `StructuredDataCaseModule.cs`.
4. Tests: the three modes; a slug outside the batch; a description containing `unbox` is refused; output for an allowed case equals the playbook 5.3 example for matching facts (`category` `Counter-Strike 2 > Containers`, no `additionalProperty`).

**Acceptance.**
- [ ] With default configuration no case page emits `Product`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Selecting the 10 test cases (SEO-035). Reading the test after 28 days (owner, playbook 5.3 steps 3 and 4). The case return calculator page, which never carries `Product` (tools workstream).

### SEO-019 Structured data: CollectionPage with ItemList for collection, list and movers pages

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:structured-data-item-list
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/ItemList/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/ItemList/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 5.1 (row "Collection, list, movers") and section 11.2 ("List, movers and HTML sitemap pages")

**Goal.** List-type pages describe the rows they show as an `ItemList` inside a `CollectionPage`.

**Steps.**
1. Create `ItemListEntry.cs`: `sealed record ItemListEntry(string Name, string Path)`.
2. Create `IItemListNodeBuilder.cs` and `ItemListNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1)`. It returns a `WebPage` node built with `type: "CollectionPage"` and `mainEntity` `{path}#items`, and an `ItemList` node with `@id` `{path}#items`, `name`, `numberOfItems` (`totalItemCount`) and `itemListElement`: at most the first 100 of `shownEntries` as `ListItem` with `position` (`firstPosition` + index, so page 2 of a 100-row list starts at 101), `url` (absolute) and `name`.
3. Create `StructuredDataItemListServiceCollectionExtensions.cs` (`AddStructuredDataItemList`) and `StructuredDataItemListModule.cs`.
4. Tests: 3 entries; 150 entries cut to 100; positions on page 2; empty list gives `numberOfItems` 0 and an empty array.

**Acceptance.**
- [ ] The `CollectionPage` node's `@id` is the absolute canonical including `?page=2` on page 2.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Mapping rows to entries (page tasks).

### SEO-020 Structured data: Dataset for index and statistics pages

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:structured-data-dataset
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Dataset/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Dataset/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1 and 5.4

**Goal.** Index and statistics pages emit `WebPage` plus `Dataset`, with a `distribution` only when a download exists.

**Steps.**
1. Create `DatasetFacts.cs`: `sealed record DatasetFacts(string Name, string Description, string Path, DateOnly FirstDate, string VariableMeasured, string? MethodologyPath, string? DownloadUrl)`.
2. Create `IDatasetNodeBuilder.cs` and `DatasetNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, DatasetFacts facts)` returning the two nodes of playbook 5.4: `Dataset` `@id` `{path}#dataset`, `name`, `description`, `url`, `creator` `{ "@id": Organization }`, `license` (absolute `/legal/terms/`), `isAccessibleForFree` `true`, `temporalCoverage` (`{FirstDate}/..`), `dateModified`, `variableMeasured`, `measurementTechnique` (absolute methodology URL, omitted when null), and `distribution` (`DataDownload`, `encodingFormat` `text/csv`, `contentUrl`) only when `DownloadUrl` is not null.
3. Create `StructuredDataDatasetServiceCollectionExtensions.cs` (`AddStructuredDataDataset`) and `StructuredDataDatasetModule.cs`.
4. Tests: output equals the playbook 5.4 example for matching facts; no `distribution` key when `DownloadUrl` is null.

**Acceptance.**
- [ ] `temporalCoverage` for 1 January 2027 is `2027-01-01/..`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The CSV download itself (API workstream, phase 3).

### SEO-021 Structured data: Article for article, release and methodology pages

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:structured-data-article
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Article/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Article/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1, 5.5 and 11.2 ("Articles, glossary, methodology and release pages")

**Goal.** Hand-written long-form pages emit one `Article` node with dates, author and publisher.

**Steps.**
1. Create `ArticleFacts.cs`: `sealed record ArticleFacts(string Headline, string Description, string Path, IReadOnlyList<string> ImagePaths, DateTime PublishedAtUtc, DateTime ModifiedAtUtc, string? AuthorName, string? AuthorPath)`.
2. Create `IArticleNodeBuilder.cs` and `ArticleNodeBuilder.cs`: `JsonObject Build(ArticleFacts facts)` producing the shape of playbook 5.5: `@type` `Article` (never `NewsArticle`), `@id` `{path}#article`, `mainEntityOfPage` (absolute URL), `headline`, `description`, `image` (absolute URLs; when the list is empty use `SeoOptions.DefaultSocialImagePath`), `datePublished`, `dateModified`, `author` (`Person` with `name` and absolute `url`; when `AuthorName` is null use `{ "@id": Organization }`), `publisher` `{ "@id": Organization }`.
3. Create `StructuredDataArticleServiceCollectionExtensions.cs` (`AddStructuredDataArticle`) and `StructuredDataArticleModule.cs`.
4. Tests: output equals the playbook 5.5 example for matching facts; the no-author and no-image fallbacks; `@type` is `Article`.

**Acceptance.**
- [ ] `dateModified` is never earlier than `datePublished` (the builder uses the later of the two for `dateModified`).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reading front matter (WEB-001).

### SEO-022 Structured data: DefinedTerm for glossary terms

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:structured-data-defined-term
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/DefinedTerm/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/DefinedTerm/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 5.1 (row "Glossary term")

**Goal.** A glossary term page emits a `WebPage` whose main entity is a `DefinedTerm`.

**Steps.**
1. Create `IDefinedTermNodeBuilder.cs` and `DefinedTermNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string term, string shortDefinition, string glossaryHubPath = "/glossary/")` returning the `WebPage` node with `mainEntity` `{path}#term` and a node `{ "@type": "DefinedTerm", "@id": "{path}#term", "name": term, "description": shortDefinition, "inDefinedTermSet": absolute glossary hub URL }`.
2. Create `StructuredDataDefinedTermServiceCollectionExtensions.cs` (`AddStructuredDataDefinedTerm`) and `StructuredDataDefinedTermModule.cs`.
3. Tests: both nodes; `inDefinedTermSet` is `https://virtualeconomyindex.com/glossary/`.

**Acceptance.**
- [ ] The two nodes reference each other through `mainEntity` and `@id`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** A `DefinedTermSet` node on the glossary hub (not specified).

### SEO-023 Structured data: ProfilePage and Person for author pages

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:structured-data-profile-page
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/ProfilePage/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/ProfilePage/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 5.1 (row "Author")

**Goal.** An author page emits `ProfilePage` with a `Person` main entity.

**Steps.**
1. Create `IProfilePageNodeBuilder.cs` and `ProfilePageNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string name, string? jobTitle, IReadOnlyList<string> sameAsUrls)` returning the `WebPage` node built with `type: "ProfilePage"` and `mainEntity` `{path}#person`, and `{ "@type": "Person", "@id": "{path}#person", "name", "url" (absolute page URL), "jobTitle" (omitted when null), "sameAs" (omitted when empty) }`.
2. Create `StructuredDataProfilePageServiceCollectionExtensions.cs` (`AddStructuredDataProfilePage`) and `StructuredDataProfilePageModule.cs`.
3. Tests: full input; null job title; empty `sameAs`.

**Acceptance.**
- [ ] `@type` of the page node is `ProfilePage`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Public user profiles at `/profiles/{name}/` (later phase).

### SEO-024 Open Graph and social card tags

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:open-graph
- Depends on: SEO-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/OpenGraph/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/OpenGraph/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 3.7; `docs/09-interface-design-system.md` section 1.4 (default social card)

**Goal.** Every page emits the Open Graph and card tags of playbook 3.7, using the static site card until a page supplies its own image.

**Steps.**
1. Create `Seo/OpenGraph/OpenGraphHeadContributor.cs` (`ISeoHeadContributor`, `Order` 200). It writes `<meta property="…" content="…">` for: `og:site_name` (`SeoOptions.SiteName`), `og:type` (`Metadata.OpenGraph.Type`), `og:title` (`Metadata.Title` with a trailing ` - Virtual Economy Index` removed), `og:description` (`Metadata.Description`, omitted when empty), `og:url` (absolute canonical), `og:image` (absolute `OpenGraph.ImagePath`, or `SeoOptions.DefaultSocialImagePath`), `og:image:width` `1200`, `og:image:height` `630`, `og:image:alt` (`OpenGraph.ImageAlternativeText`, or `SeoOptions.SiteName`), `og:locale` `en_US`; and `<meta name="twitter:card" content="summary_large_image">`. When `OpenGraph.Type` is `article` it adds `article:published_time`, `article:modified_time` (both through `JsonLdFormats.Instant` is not available here, so format `yyyy-MM-ddTHH:mm:ssZ` locally) and `article:author` (absolute `AuthorPath`), each omitted when null.
2. Create `OpenGraphServiceCollectionExtensions.cs` (`AddOpenGraph`) and `OpenGraphModule.cs`.
3. Tests: website page (11 tags, default image); article page (three extra tags); brand suffix removed from `og:title`; values are HTML-attribute-encoded.

**Acceptance.**
- [ ] `og:url` equals the canonical link of SEO-002 for the same metadata.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The server-generated card image (design system component `ShareCard`; page tasks set `OpenGraph.ImagePath` once it exists). The static card file (design system workstream).


