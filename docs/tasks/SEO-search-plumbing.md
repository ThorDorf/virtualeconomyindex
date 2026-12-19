# SEO: search engine optimisation plumbing

## Purpose

This workstream builds everything that makes a page correct for search engines without the page task having to think about it: the page metadata contract, the document head, the index-state filter (decision SEO-2), URL normalisation and redirects (URL-4, URL-5), `robots.txt`, sitemaps (SEO-5), IndexNow, structured data builders (SEO-4), title and description patterns, the data-driven sentence engine, internal link rules, cache headers, the crawl test that enforces the playbook's definition of done, the cohort administration command, the hand-entered half of the weekly indexation check with the owner's dashboard, and the two closing tasks: the launch checklist and `milestone:phase-1-live`.

The release cohorts are a measuring instrument, not a ranking technique (SEO-2): what protects the site is the data-quality rule, and the cohorts exist so that indexation can be measured per file set for validation gate B (EVD-5) and so that a bad template damages few pages. No task in this file may promise a search benefit from gradual release, and no task may depend on a price rich result (SEO-4).

The specification is `docs/03-search-engine-optimisation-playbook.md` sections 2 to 6, 10 and 11, `docs/06-architecture.md` sections 2.3, 3 and 4.2, and `docs/07-data-model.md` sections 2.4 and 7.

## Owned paths

| Kind | Path |
|---|---|
| Code | `site/src/VirtualEconomyIndex.Web/Seo/<Folder>/` (one folder per task, named in the task) |
| Interface text | `site/src/VirtualEconomyIndex.Web/Resources/Seo/<Folder>/` |
| Configuration fragment | `site/src/VirtualEconomyIndex.Web/Configuration/Web.<FeatureName>.json` (one file per task, named in the task) |
| Unit and integration tests | `site/tests/VirtualEconomyIndex.Web.Tests/Seo/<Folder>/` |
| End-to-end tests | `site/tests/VirtualEconomyIndex.EndToEnd/Seo/` |
| Owner dashboard page (SEO-037 only) | `site/src/VirtualEconomyIndex.Web/Pages/Owner/Indexation/` and `site/src/VirtualEconomyIndex.Web/Resources/Pages/Owner/Indexation/` |
| Release records (SEO-035 only) | `docs/tasks/done/indexation-log.md`, `docs/tasks/done/cohort-1-membership.md` |

Not owned: every worker job. `DemandScoreJob`, `IndexStateEvaluationJob`, `SitemapAssignmentJob`, `IndexNowSubmissionJob`, `SearchConsoleInspectionJob`, `LinkGraphJob`, `IndexationWeeklyCheckJob` and `PagePruningJob` belong to workstream ING (`CrawlerLogAnalysisJob` is superseded by SEO-038, decision SEO-8); tasks here depend on them by `job:<Name>` and never re-implement them.

## Rules common to every task in this file

A task's steps assume these rules; they are not repeated in each task.

- **S1 Namespace and files.** Namespace is `VirtualEconomyIndex.Web.Seo.<Folder>`. One public type per file; the file name equals the type name (architecture section 2.2).
- **S2 Registration.** Every folder that registers services contains `<FeatureName>ServiceCollectionExtensions.cs` with `public static IServiceCollection Add<FeatureName>(this IServiceCollection services, IConfiguration configuration)` and `<FeatureName>Module.cs`, an `IFeatureModule` that calls it (architecture section 2.3). No task edits `Program.cs`, `appsettings.json`, the layout or another task's files.
- **S3 Middleware.** Middleware is never added in `Program.cs`. A task that adds middleware registers one `ISeoMiddlewareRegistration` (created by SEO-001) with the `Order` stated in the task. Fixed orders: 50 `CrawlerRequestLogMiddleware`, 55 `CrawlerHitRecorderMiddleware`, 100 forced `X-Robots-Tag`, 200 `RedirectMiddleware`, 300 `CanonicalPathMiddleware`, 400 `EntityTagMiddleware`.
- **S4 Endpoints.** Non-page endpoints (`/robots.txt`, `/sitemap.xml`, the IndexNow key file) are mapped by an `IEndpointModule` in the task's folder (architecture section 2.3).
- **S5 Options.** Options classes are bound from the task's configuration fragment with `ValidateDataAnnotations().ValidateOnStart()`. No threshold, limit or crawler name is a constant in code (TECH-13).
- **S6 Absolute URLs.** The only source of the public origin is `SeoOptions.PublicOrigin` (`Seo:PublicOrigin`, default `https://virtualeconomyindex.com`). Use `IAbsoluteUrlBuilder.Build(path)` from SEO-001.
- **S7 Data access.** Read data only through the read-model query interfaces of `docs/07-data-model.md` section 7 (`I<Name>Query.GetAsync`). The only exceptions are SEO-032 and SEO-033, which write through `VirtualEconomyIndexDbContext` in one store class each and say so.
- **S8 Tests.** Unit tests use xUnit with fake queries and `FakeTimeProvider`. Integration tests carry `[Trait("Category", "Integration")]` and use `WebApplicationFactory` with the `DatabaseFixture` sample data set (architecture section 12, data model section 5). The commands before every pull request are `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`; the last acceptance line of every task means these two.
- **S9 Text.** Visible or emitted English text (title patterns, sentences) lives in `.resx` files under `Resources/Seo/<Folder>/` and is read through `IStringLocalizer<T>` (TECH-12). No abbreviated identifiers (TECH-14).
- **S10 Stop rule.** If a file that a step says "exists" is missing, or a dependency's type has a different shape from the one this file states, stop, change nothing outside the owned paths, and report it in the completion note under "Follow-up needed".
- **S11 Commands.** An administration command is one class implementing `IHostCommand` (`VirtualEconomyIndex.Data.Composition.Commands`, created by FND-009), registered as a scoped `IHostCommand` by the folder's module and run on the Web host as `dotnet run --project site/src/VirtualEconomyIndex.Web -- --<name> <arguments>` on a development machine. Production on simply.com has no command line (HOST-1). A command that only sends HTTP requests to the public origin (`seo-launch-check`) runs from a development machine against production. A command that changes the production database (`seo-cohorts`, `seo-indexation-import`) runs from a development machine with the production connection string only if simply.com accepts remote connections to the production database (Verify in SEO-035 and record it); if it does not, stop and report, because an owner page that replaces the command is a decision for the architecture document. The class has a public method `Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, CancellationToken cancellationToken)`; `ExecuteAsync` calls it with `Console.Out`. Exit codes: 0 success, 1 failed check or refused change, 2 wrong arguments (the usage text is printed). A command that changes data prints what it would change and changes nothing unless the argument `--confirm` is present.
- **S12 Identical HTML.** Nothing in this workstream may make public HTML depend on the visitor, the request headers, the process or the time of the request (HOST-2): no cookie is read or set, no `string.GetHashCode`, no random choice.

## Choices made where the specification documents disagree

The decisions file wins over every other document. Where it is silent the choice is listed here so that implementers do not re-decide it.

| Topic | Documents | Choice used in this file |
|---|---|---|
| `Product` markup on item pages | Playbook 5.1, 5.2 and 11.2 put `Product` with `AggregateOffer` on the item page; decision SEO-4 allows it on variant pages only | Decision SEO-4: the item page emits `WebPage` and `BreadcrumbList` only; a released variant page emits `Product`, first for a configured test batch (SEO-017). Case pages follow playbook 5.3 (SEO-018) |
| `ItemList` length | Playbook 5.1 says at most 50 rows; list pages show 50 rows | 50 |
| Release page cache | Architecture 3.3 puts release pages in `Editorial` with a purge on import; no document defines a shorter window | No separate policy; release pages use `Editorial` |
| `BreadcrumbList` emitter | Design system 4.5 says the Breadcrumb component emits it; playbook 5.1 requires one `@graph` per page | The head emits it once from `PageMetadata.Breadcrumb` (DES-020 agrees); the crawl test fails on a second copy |
| Head renderer | DES-008 creates `IPageHeadRenderer` for this workstream to replace; DES-075 deletes it and places `<seo-head />` | SEO-002 builds only the `<seo-head />` tag helper and never touches `IPageHeadRenderer`. For a page that is not a `PublicPageModel` the tag reads the view data keys `Title` and `RobotsDirective` (the values of `LayoutViewDataKeys`), so style guide and error pages keep their titles |
| Internal link graph and orphan report | Playbook 6.6 | `LinkGraphJob` (ING) builds it nightly. The crawl test (SEO-031) only checks the sample data for broken links in continuous integration |
| Weekly indexation check | Playbook 2.5 reads the Page indexing report, which has no interface | `IndexationWeeklyCheckJob` (ING) writes the derived row; SEO-033 enters the report figures by command as `ManualEntry`; SEO-037 shows both |
| Pruning | Playbook 2.7 | `PagePruningJob` (ING) applies the three rules monthly. The `prune` sub-command of SEO-032 prunes one named page by hand |
| Crawler logging | Playbook 10.1 and architecture 9.7 first made the host's IIS access log and `CrawlerLogAnalysisJob` the record; simply.com shows those logs only in its control panel (verified 2026-12-19), so decision SEO-8 moved the record into the application | SEO-036 adds a live metric and log line at the origin from the unverified user agent; SEO-038 records verified crawler hits into `crawler_hits_daily` and `page_index_states.last_crawled_at_utc`; both classify from the one list `CrawlerLogs:Crawlers` (SEO-039 moves SEO-036 onto it). `CrawlerLogAnalysisJob` (ING-053) is superseded |
| Minimum sentence count | Playbook 3.4 makes "fewer than 3 qualifying sentences" part of the data-quality rule, which the worker evaluates; the sentence engine lives in the Web project, which the worker cannot reference | The page task sets `Metadata.IndexState` to `NoIndex` and logs a warning when the summary is below its minimum; the family conditions use the same inputs as the worker's rule, so this is rare. Reported as a contradiction for the owner |
| Owner dashboard location | Architecture section 7 places owner pages at URLs under `/account/owner/`; the folder `Pages/Account/` belongs to workstream ACC | SEO-037 owns its own folder `Pages/Owner/Indexation/`, outside `Pages/Account/`. The route stays `/account/owner/indexation/` (declared with `@page`), because the session cookie is scoped to `/account` (HOST-2); architecture sections 3.1 and 7 name the folder and the route |
| Game name in patterns | Playbook 3.2 and 3.5 write `CS2` and `Counter-Strike 2` into the patterns; decision URL-1 reuses templates for every game | The words are the tokens `{gameTag}` and `{gameName}` |
| Sitemap contract files | FND-005 creates the three contract files in `Seo/Sitemaps/` | SEO-011 leaves them unchanged |

## Task list

SEO-036 to SEO-039 were added after the numbering of SEO-001 to SEO-035 was fixed; the order of work follows "Depends on", not the number.

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| SEO-001 | Page metadata contract and public page model | 0 | `contract:PublicPageModel`, `contract:PageMetadata`, `seo:middleware-pipeline` |
| SEO-002 | Document head tag helper: title, description, canonical, robots meta | 0 | `seo:head-meta`, `seo:canonical`, `seo:robots-meta` |
| SEO-003 | Index-state page filter | 0 | `seo:index-state-filter` |
| SEO-004 | Game slug route constraint | 1 | `seo:game-route-constraint` |
| SEO-005 | URL normalisation middleware | 1 | `seo:url-normalisation` |
| SEO-006 | Redirect middleware on the redirect table | 1 | `seo:redirects` |
| SEO-007 | Query parameter and pagination rules | 0 | `seo:query-parameters` |
| SEO-008 | Output cache policies | 0 | `seo:output-cache-policies` |
| SEO-009 | HTTP cache header policy helper, entity tags and conditional requests | 0 | `seo:cache-headers` |
| SEO-010 | robots.txt and the no-index switch | 0 | `seo:robots-txt` |
| SEO-011 | Sitemap index and sitemap file endpoints | 0 | `seo:sitemap-index` |
| SEO-012 | Static pages sitemap section | 0 | `seo:sitemap-static` |
| SEO-013 | Programmatic pages sitemap section | 1 | `seo:sitemap-programmatic`, `seo:sitemaps` |
| SEO-014 | IndexNow key file and client | 1 | `seo:indexnow` |
| SEO-015 | Structured data core: graph, WebPage and BreadcrumbList | 0 | `seo:structured-data-core`, `seo:structured-data-webpage`, `seo:structured-data-breadcrumb` |
| SEO-016 | Structured data: Organization and WebSite for the home page | 1 | `seo:structured-data-organization` |
| SEO-017 | Structured data: Product with AggregateOffer for variant pages, WebPage for item pages | 0 | `seo:structured-data-item` |
| SEO-018 | Structured data: case pages and the Product test batch | 1 | `seo:structured-data-case` |
| SEO-019 | Structured data: CollectionPage with ItemList for collection, list and movers pages | 1 | `seo:structured-data-item-list` |
| SEO-020 | Structured data: Dataset for index and statistics pages | 1 | `seo:structured-data-dataset` |
| SEO-021 | Structured data: Article for article, release and methodology pages | 1 | `seo:structured-data-article` |
| SEO-022 | Structured data: DefinedTerm for glossary terms | 1 | `seo:structured-data-defined-term` |
| SEO-023 | Structured data: ProfilePage and Person for author pages | 1 | `seo:structured-data-profile-page` |
| SEO-024 | Open Graph and social card tags | 1 | `seo:open-graph` |
| SEO-025 | Title, description, heading and alternative text pattern helpers | 0 | `seo:title-patterns`, `seo:image-alternative-text` |
| SEO-026 | Descriptive-text sentence template engine | 1 | `seo:descriptive-text` |
| SEO-027 | Sentence families for item and variant pages | 1 | `seo:descriptive-text-item` |
| SEO-028 | Sentence families for case, collection and list pages | 1 | `seo:descriptive-text-case`, `seo:descriptive-text-group` |
| SEO-029 | Internal link module rules and anchor text | 1 | `seo:link-modules` |
| SEO-030 | Language registry and hreflang sitemap annotations | 4 | `seo:hreflang` |
| SEO-031 | Automated crawl test against the definition of done | 1 | `seo:crawl-test` |
| SEO-032 | Cohort administration command: list, open, close, prune | 1 | `seo:cohort-administration` |
| SEO-033 | Search Console indexation report import | 1 | `seo:indexation-report` |
| SEO-034 | Launch checklist command | 1 | `seo:launch-checklist` |
| SEO-035 | Release cohort 1 and close phase 1 | 1 | `milestone:phase-1-live` |
| SEO-036 | Crawler request logging at the origin | 1 | `seo:crawler-request-log` |
| SEO-037 | Indexation dashboard page for the owner | 2 | `seo:indexation-dashboard` |
| SEO-038 | Crawler hit recorder and the shared crawler list | 1 | `seo:crawler-hit-recorder`, `seo:crawler-list` |
| SEO-039 | Crawler request log reads the shared crawler list | 1 | none |

## Tasks

### SEO-001 Page metadata contract and public page model

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:PublicPageModel, contract:PageMetadata, seo:middleware-pipeline
- Depends on: milestone:skeleton, contract:IndexState
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/PublicPageModel.cs`, `site/src/VirtualEconomyIndex.Web/Seo/PageMetadata.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Metadata/`, `site/src/VirtualEconomyIndex.Web/Seo/Pipeline/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.Seo.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Metadata/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Pipeline/`
- Read first: `docs/06-architecture.md` sections 2.3 and 3.1; `docs/03-search-engine-optimisation-playbook.md` sections 2.1, 3.6 and 4.7

**Goal.** Every public page model inherits one base class and fills one metadata object; every other task in this file reads that object. This is the contract the layout, the page tasks and the rest of this workstream wait for.

**Steps.**
1. Find the existing enumeration `IndexState` (values `Hidden`, `NoIndex`, `Indexable`; created by DAT-007 in namespace `VirtualEconomyIndex.Domain.Site`) in `site/src/VirtualEconomyIndex.Domain/`. Do not declare a second one (rule S10 if it is missing).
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

**Out of scope.** Rendering anything into the head (SEO-002), the 404 behaviour (SEO-003), any middleware (SEO-005, SEO-006, SEO-009, SEO-010, SEO-036).

### SEO-002 Document head tag helper: title, description, canonical, robots meta

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:head-meta, seo:canonical, seo:robots-meta
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Head/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Head/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.1, 3.1 and 3.6; `docs/06-architecture.md` section 3.1; `docs/tasks/DES-design-system.md` tasks DES-008 (step 3) and DES-075

**Goal.** One tag, `<seo-head />`, placed by the layout inside `<head>`, writes the title, meta description, canonical link and robots meta from `PageMetadata`, and calls every other head contributor.

**Steps.**
1. Create `Seo/Head/SeoHeadTagHelper.cs` with `[HtmlTargetElement("seo-head", TagStructure = TagStructure.WithoutEndTag)]`. It reads the page model from `ViewContext.ViewData.Model`; when the model is a `PublicPageModel` it uses its `Metadata`, otherwise (error, account and style guide pages) it uses a new `PageMetadata` whose `Title` is the string in `ViewData["Title"]` when that is not empty, else `SeoOptions.SiteName`, and whose `RobotsDirectiveOverride` is the string in `ViewData["RobotsDirective"]` when that is not empty, else `noindex, nofollow`. The two keys are written as these literals; they equal the constants of `LayoutViewDataKeys` (DES-008), which this task does not reference. It sets `output.TagName = null` and appends the output of every `ISeoHeadContributor` in ascending `Order`.
2. Create `Seo/Head/CoreHeadContributor.cs` (`Order` 100) that writes, in this order: `<title>` (HTML-encoded `Metadata.Title`); `<meta name="description" content="…">` (omitted when empty); `<link rel="canonical" href="…">` built with `IAbsoluteUrlBuilder` from `Metadata.CanonicalPath` (when `CanonicalPath` is empty, use the lower-cased request path without the query string); `<meta name="robots" content="…">`.
3. Create `Seo/Head/RobotsDirectiveResolver.cs` with `string Resolve(PageMetadata metadata, SeoOptions options)`: `options.ForceNoIndex` gives `noindex, nofollow`; otherwise `RobotsDirectiveOverride` when set; otherwise `Indexable` gives `index, follow, max-image-preview:large`; `NoIndex` and `Hidden` give `noindex, follow`. It never returns `nosnippet`, `max-snippet` or `noarchive`.
4. Create `Seo/Head/SeoHeadServiceCollectionExtensions.cs` (`AddSeoHead`) and `SeoHeadModule.cs`, registering `CoreHeadContributor` as `ISeoHeadContributor` (singleton) and the resolver.
5. Tests in `Seo/Head/`: `RobotsDirectiveResolverTests` (the five cases of step 3); `CoreHeadContributorTests` (canonical is absolute, lower case, ends with `/`; canonical for `CanonicalPath` `/cs2/rifles/?page=2` keeps the parameter; a title containing `<` is encoded; the canonical of a `NoIndex` page is still its own path).

**Acceptance.**
- [ ] A Razor view containing `<seo-head />` and a `PublicPageModel` renders exactly one `<title>`, one canonical link and one robots meta.
- [ ] The tag helper is discoverable through `@addTagHelper *, VirtualEconomyIndex.Web` (no other registration needed).
- [ ] A page whose model is not a `PublicPageModel` and sets no view data renders `noindex, nofollow` (the case DES-075 tests).
- [ ] Nothing in this folder implements, replaces or references `IPageHeadRenderer`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Editing `Pages/Shared/_Layout.cshtml` and removing `IPageHeadRenderer` (DES-075 places the tag and deletes the renderer of DES-008; until then the layout keeps printing the default renderer and this tag helper is unused). JSON-LD (SEO-015), Open Graph (SEO-024), title text (SEO-025).

### SEO-003 Index-state page filter

- Phase: 0
- Size: S
- Model: standard
- Provides: seo:index-state-filter
- Depends on: SEO-001, read-model:PageIndexStateQuery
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

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:game-route-constraint
- Depends on: SEO-001, read-model:GameListQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/GameSlugRouteConstraint.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Routing/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Routing/`
- Read first: `docs/06-architecture.md` section 3.1 rule 1; decision URL-1

**Goal.** The route token `{gameSlug:game}` matches only slugs of released games, so `/cs2/…` routes never capture `/marketplaces/…` or unknown first segments.

**Steps.**
1. Create `Seo/Routing/IGameSlugCache.cs` and `GameSlugCache.cs` (singleton): `bool Contains(string slug)`. It loads the slugs from `IGameListQuery.GetAsync` through `IServiceScopeFactory`, keeps them in an ordinal `HashSet<string>`, and reloads when the copy is older than `Routing:GameSlugCacheSeconds` (default 600), read with `TimeProvider`. Before the first successful load it returns `false`.
2. Create `Seo/GameSlugRouteConstraint.cs` implementing `IRouteConstraint`; `Match` returns `IGameSlugCache.Contains` of the route value (ordinal comparison, so `CS2` does not match; normalisation is SEO-005).
3. Create `Seo/Routing/RoutingServiceCollectionExtensions.cs` (`AddSeoRouting`) and `RoutingModule.cs`: register the cache, and `services.Configure<RouteOptions>(options => options.ConstraintMap["game"] = typeof(GameSlugRouteConstraint))`. `LowercaseUrls` and `AppendTrailingSlash` are already set by the Web host (FND-012); do not set them again.
4. Tests: `GameSlugCacheTests` (hit, miss, reload after 600 seconds with `FakeTimeProvider`, query failure keeps the previous set); `GameSlugRouteConstraintTests` (`cs2` matches, `CS2` and `marketplaces` do not).

**Acceptance.**
- [ ] `Routing:GameSlugCacheSeconds` is read from configuration; no literal 600 in the cache class.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Reserved category words (slug generation, data platform workstream).

### SEO-005 URL normalisation middleware

- Phase: 1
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
2. Create `Seo/Normalisation/CanonicalPathMiddleware.cs`: for `GET` and `HEAD` only, call the resolver; when `Changed`, answer status 301 with `Location` set to path plus query (relative, so host and scheme redirects stay with the `web.config` rewrite rules of the operations workstream, HOST-4) and `Cache-Control: public, max-age=3600`. Other methods pass through.
3. Create `Seo/Normalisation/CanonicalPathMiddlewareRegistration.cs` implementing `ISeoMiddlewareRegistration` with `Order` 300, plus `NormalisationServiceCollectionExtensions.cs` (`AddUrlNormalisation`) and `NormalisationModule.cs`.
4. Tests: `CanonicalPathResolverTests` as a theory: `/CS2/Items/AK-47-Redline` → `/cs2/items/ak-47-redline/`; `/cs2/rifles` → `/cs2/rifles/`; `/cs2/rifles/?page=1` → `/cs2/rifles/`; `/cs2/rifles/?page=1&sort=price` → `/cs2/rifles/?sort=price`; `/cs2/rifles/?page=2` unchanged; `/sitemap.xml`, `/robots.txt`, `/styles/site.3f2a.css`, `/health/ready` and `/` unchanged; `//cs2//` → `/cs2/`. `CanonicalPathMiddlewareTests`: a POST is not redirected; a changed GET gives 301 with one `Location`.

**Acceptance.**
- [ ] An integration test requests `/CS2/Items/AK-47-Redline?page=1` and receives one 301 whose `Location` is `/cs2/items/ak-47-redline/`; following it does not redirect again.
- [ ] No 302 is produced anywhere in this folder.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** `www` to root host and HTTP to HTTPS (IIS rewrite rules in `web.config`, operations workstream). Renamed slugs (SEO-006). Canonical tags for parameter URLs (SEO-007).

### SEO-006 Redirect middleware on the redirect table

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:redirects
- Depends on: SEO-005, read-model:RedirectsQuery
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

**Out of scope.** Writing redirect rows (data platform workstream, data model section 4). The marketplace comparison reverse-order redirect (the comparison page task of workstream WEB).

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
1. Create `Seo/OutputCachePolicyNames.cs`, a static class with string constants `Home`, `GameHub`, `ItemList`, `ItemPage`, `Marketplace`, `Index`, `Tool`, `Editorial`, `Sitemap`, `ShareCard` (the constant value equals its name; these are the ten policies of architecture 3.3). Release pages use `Editorial`.
2. Create `Seo/Caching/Policies/CachePolicyOptions.cs` (`DurationSeconds`, `SharedMaximumAgeSeconds`, `BrowserMaximumAgeSeconds`, `StaleWhileRevalidateSeconds`, all `int`, range 0 to 86400) and `CachingOptions.cs` (`Dictionary<string, CachePolicyOptions> Policies`). Create `Configuration/Web.SeoCaching.json` with the defaults of architecture 3.3: `Home` 60/60/60/0, `GameHub` 120/120/60/0, `ItemList` 300/300/60/0, `ItemPage` 600/300/60/86400, `Marketplace` 600/600/60/0, `Index` 300/300/60/0, `Tool` 300/300/60/0, `Editorial` 3600/3600/60/0, `Sitemap` 3600/3600/3600/0, `ShareCard` 86400/86400/86400/0 (order: duration, shared, browser, stale-while-revalidate). Validation fails at start when a name in `OutputCachePolicyNames` has no entry.
3. Create `Seo/Caching/Policies/TaggedOutputCachePolicy.cs` implementing `IOutputCachePolicy`: in `CacheRequestAsync` enable caching for `GET` and `HEAD` only, set `ResponseExpirationTimeSpan` from `DurationSeconds`, and vary by the full query string (`CacheVaryByRules.QueryKeys = "*"`); in `ServeResponseAsync` do nothing; in `ServeFromCacheAsync` do nothing. Do not cache when the response status is 500 or above or the response sets a cookie.
4. Create `Seo/Caching/Policies/CacheTagPageFilter.cs` (`IAsyncResultFilter`): before the result executes, when the handler is a `PublicPageModel`, add every `Metadata.CacheTags` entry to `HttpContext.Features.Get<IOutputCacheFeature>()?.Context.Tags`.
5. Create `OutputCachePoliciesServiceCollectionExtensions.cs` (`AddOutputCachePolicies`) and `OutputCachePoliciesModule.cs`: `services.AddOutputCache(options => { options.SizeLimit = 256 MB; options.MaximumBodySize = 1 MB; one AddPolicy per name })` and register the filter globally through `MvcOptions.Filters`. The Web host already calls `AddOutputCache()` and `UseOutputCache()` (FND-012); this second `AddOutputCache` call only adds options. If `UseOutputCache()` is missing, apply rule S10.
6. Tests: `CachingOptionsValidationTests` (missing policy fails start); `CacheTagPageFilterTests` (tags copied); an integration test that requests one cached page twice and asserts the second response is served without invoking the page handler (count calls through a fake query), then evicts by tag with `IOutputCacheStore.EvictByTagAsync` and asserts the handler runs again.

**Acceptance.**
- [ ] `[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]` compiles and caches for the configured duration.
- [ ] Changing `Caching:Policies:Home:DurationSeconds` in configuration changes the duration without a code change.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The `Cache-Control`, `ETag` and `Last-Modified` headers (SEO-009). `CacheInvalidationListener` (FND-026). The share-card routes that use `ShareCard` (design system component `ShareCard` and its page task).

### SEO-009 HTTP cache header policy helper, entity tags and conditional requests

- Phase: 0
- Size: M
- Model: senior
- Provides: seo:cache-headers
- Depends on: SEO-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Caching/Headers/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Caching/Headers/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 4.2, 4.7 and 4.9; `docs/06-architecture.md` sections 3.3, 3.5 and 3.6; decision HOST-2

**Goal.** Every public HTML response carries the `Cache-Control` of its policy, a strong `ETag`, a `Last-Modified` equal to the page's content modified time, never a `Set-Cookie`, and answers conditional requests with 304.

**Steps.**
1. Create `Seo/Caching/Headers/ICacheControlHeaderBuilder.cs` and `CacheControlHeaderBuilder.cs`: `string Build(string policyName)` returns `public, max-age={Browser}, s-maxage={Shared}` plus `, stale-while-revalidate={n}` when `n` is above 0, from `CachingOptions` (SEO-008). Constants `PrivateNoStore = "private, no-store"` and `NotFound = "public, s-maxage=60"`.
2. Create `Seo/Caching/Headers/CacheHeaderPageFilter.cs` (`IAsyncResultFilter`, registered globally): for a `PublicPageModel` handler, read the endpoint's `OutputCacheAttribute.PolicyName`; when present and the result is a `PageResult`, set `Cache-Control` with the builder (unless the page already set one) and set `Last-Modified` from `Metadata.ContentModifiedAtUtc` (RFC 1123, omitted when null). When the handler has no `OutputCacheAttribute`, set `Cache-Control: private, no-store`. For `NotFoundResult` set `public, s-maxage=60`.
3. Create `Seo/Caching/Headers/EntityTagMiddleware.cs`: for `GET` and `HEAD` whose response is status 200 with content type `text/html` and a body of at most 1 MB, buffer the body, compute the SHA-256 of the bytes, set `ETag` to the first 32 hexadecimal characters in double quotes (strong tag), and answer 304 with no body when `If-None-Match` contains that tag, or when `If-None-Match` is absent and `If-Modified-Since` is not earlier than `Last-Modified`. Larger or non-HTML responses stream through untouched. Responses with status 500 or above get `Cache-Control: no-store`.
4. Create `EntityTagMiddlewareRegistration.cs` (`Order` 400), `CacheHeadersServiceCollectionExtensions.cs` (`AddCacheHeaders`) and `CacheHeadersModule.cs`.
5. Tests: `CacheControlHeaderBuilderTests` (each policy string; `stale-while-revalidate` present only for `ItemPage`); `EntityTagMiddlewareTests` (same body gives same tag; `If-None-Match` hit gives 304 with empty body and the same `ETag`; a 404 is not tagged; a 2 MB body streams untouched); `CacheHeaderPageFilterTests`.
6. Integration test `PublicResponsesNeverSetCookiesTests`: enumerate every endpoint from `EndpointDataSource` whose route pattern has no parameters and does not start with `/account`, `/search`, `/health`, `/go`, `/share`, `/webhooks`, `/errors` or `/style-guide`, request each, once without and once with a `Cookie: theme=light; display-currency=EUR; advertising-free=1` request header, and assert there is no `Set-Cookie` header, that `Cache-Control` starts with `public`, and that both bodies are byte-identical (HOST-2).

**Acceptance.**
- [ ] A second request with the `ETag` of the first returns 304.
- [ ] The visible content modified time, `Last-Modified` and `PageMetadata.ContentModifiedAtUtc` are the same instant in the integration test.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fingerprinted asset headers (design system workstream). Maintenance mode 503 (operations workstream).

### SEO-010 robots.txt and the no-index switch

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:robots-txt
- Depends on: SEO-001, SEO-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Robots/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoRobots.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Robots/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 3.6 and 4.5 (with its notes); `docs/06-architecture.md` sections 3.1 (row `Owner/Status/`) and 6 (row "no separate `robots.txt`"); decisions SEO-6, HOST-4, MIN-3 and section 5 (`/go/`)

**Goal.** `GET /robots.txt` returns the file of playbook section 4.5 plus the `/api/` and `/owner/` rules of the architecture. The switch `Seo:ForceNoIndex` (for local runs; there is no staging, MIN-3) gives a disallow-all file and `X-Robots-Tag: noindex, nofollow` on every response.

**Steps.**
1. Create `Seo/Robots/RobotsOptions.cs` bound from `Robots`: `DisallowedPaths` (default `/account/`, `/search/`, `/go/`, `/owner/`, `/api/`), `AllowedPaths` (default `/api/docs/`, written as `Allow:` lines after the `Disallow:` lines), `RetrievalCrawlers` (default `OAI-SearchBot`, `ChatGPT-User`, `PerplexityBot`, `Perplexity-User`, `Claude-SearchBot`, `Claude-User`), `TrainingCrawlers` (default `GPTBot`, `ClaudeBot`, `Google-Extended`, `CCBot`, `Applebot-Extended`). Put the defaults in `Configuration/Web.SeoRobots.json`.
2. Create `Seo/Robots/RobotsFileWriter.cs` with `string Write()`. When `SeoOptions.ForceNoIndex` is true it returns `User-agent: *\nDisallow: /\n`. Otherwise it writes three groups in the order of playbook 4.5 (`User-agent: *`; the retrieval crawlers; the training crawlers), each with one `Disallow:` line per `DisallowedPaths` entry followed by the four parameter lines `Disallow: /*?`, `Allow: /*?page=`, `Disallow: /*?page=*&`, `Allow: /*?utm_`, with the two comment lines of the playbook above the second and third groups, then a blank line and `Sitemap: {PublicOrigin}/sitemap.xml`.
3. Create `Seo/Robots/RobotsEndpointModule.cs` (`IEndpointModule`): `GET /robots.txt` returns the text as `text/plain; charset=utf-8` with `Cache-Control: public, max-age=3600` and `.CacheOutput(OutputCachePolicyNames.Sitemap)`.
4. Create `Seo/Robots/ForcedNoIndexMiddleware.cs` and `ForcedNoIndexMiddlewareRegistration.cs` (`Order` 100): when `SeoOptions.ForceNoIndex` is true, add `X-Robots-Tag: noindex, nofollow` to every response in `Response.OnStarting`.
5. Create `RobotsServiceCollectionExtensions.cs` (`AddRobots`) and `RobotsModule.cs`.
6. Tests: `RobotsFileWriterTests` compares the default output with an expected text stored in the test (the file of playbook 4.5 plus the lines for `/owner/`, `/api/` and `/api/docs/`, character for character) and checks the `ForceNoIndex` output; `ForcedNoIndexMiddlewareTests`.

**Acceptance.**
- [ ] `GET /robots.txt` returns status 200, content type `text/plain`, and a last line `Sitemap: https://virtualeconomyindex.com/sitemap.xml` with default configuration.
- [ ] With `Seo:ForceNoIndex=true` every response, including 404, carries `X-Robots-Tag: noindex, nofollow`.
- [ ] No path under `/styles/`, `/scripts/`, `/images/` or `/share/` is disallowed.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Crawler rate limiting. Verifying crawler tokens on vendor documentation (SEO-034).

### SEO-011 Sitemap index and sitemap file endpoints

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:sitemap-index
- Depends on: SEO-001, SEO-008, contract:ISitemapSectionProvider
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoSitemaps.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Sitemaps/`
- Read first: `docs/06-architecture.md` section 2.3 (sitemap section contract); `docs/03-search-engine-optimisation-playbook.md` sections 4.6, 4.7 and 4.12; decision SEO-5

**Goal.** `/sitemap.xml` lists every file of every registered `ISitemapSectionProvider`, and `/sitemaps/{fileName}.xml` streams one file with `<loc>` and `<lastmod>` only.

**Steps.**
1. `Seo/Sitemaps/ISitemapSectionProvider.cs`, `SitemapFile.cs` and `SitemapUrl.cs` exist (FND-005) with the shapes of architecture section 2.3. Leave them unchanged; rule S10 if they are missing.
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
- Depends on: SEO-011, read-model:PageIndexStateQuery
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

- Phase: 0
- Size: S
- Model: fast
- Provides: seo:sitemap-programmatic, seo:sitemaps
- Depends on: SEO-011, SEO-012, read-model:SitemapFilesQuery, read-model:SitemapUrlsQuery, job:SitemapAssignmentJob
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

**Out of scope.** Choosing file names or cohorts (`SitemapAssignmentJob`). Submitting files to Search Console (SEO-035, with the owner).

### SEO-014 IndexNow key file and client

- Phase: 1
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

**Out of scope.** The submission queue and its once-per-day rule (`IndexNowSubmissionJob`, ingestion workstream; the worker cannot reference the Web project and keeps its own HTTP call). The launch check that calls this client for one test submission (SEO-034).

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

- Phase: 1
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

**Out of scope.** Calling the builder (the home page task of workstream WEB does, on the home page only). The logo file (design system workstream).

### SEO-017 Structured data: Product with AggregateOffer for variant pages, WebPage for item pages

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:structured-data-item
- Depends on: SEO-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Product/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoProductStructuredData.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Product/`
- Read first: decision SEO-4 (it overrides the "Item" row of playbook 5.1 and the page named in 5.2); `docs/03-search-engine-optimisation-playbook.md` sections 5.1 and 5.2 (shape of the `Product` node only); `docs/02-product-specification.md` section 2.3 (no current price); decisions URL-2 and URL-3

**Goal.** The multi-variant item page emits `WebPage` only. A released variant page emits `WebPage` plus one `Product` with `AggregateOffer` in United States dollars, first for a small configured test batch, and never when there is no current price. A price rich result is a bonus; nothing may depend on it.

**Steps.**
1. Create `ProductFacts.cs`: `sealed record ProductFacts(string Name, string Description, string ImagePath, string Path, IReadOnlyList<string> CategoryTrail, IReadOnlyList<KeyValuePair<string, string>> Properties, decimal? LowestPrice, decimal? HighestPrice, int OfferCount)`. For a variant, `Name` is `{Item} ({Variant})`, `Path` is the variant page path, the prices are the variant's own lowest and highest current asks across marketplaces and `OfferCount` its listing count. `CategoryTrail` is for example `Counter-Strike 2`, `Rifles`, `AK-47`; `Properties` is for example `Rarity` → `Classified`, `Exterior` → `Field-Tested`.
2. Create `ProductMarkupMode.cs` (`None`, `TestBatch`, `All`) and `ProductMarkupOptions.cs` bound from `StructuredData:VariantProduct`: `Mode` (default `TestBatch`), `TestBatchPaths` (list of variant page paths, default empty). Create `Configuration/Web.SeoProductStructuredData.json` with these defaults, so no page emits `Product` until the owner names a batch.
3. Create `IProductNodeBuilder.cs` and `ProductNodeBuilder.cs` with three methods:
   - `IReadOnlyList<JsonObject> BuildForItemPage(PageMetadata metadata, string description)`: returns only the `WebPage` node (no `mainEntity`). It has no parameter through which a `Product` could be added.
   - `IReadOnlyList<JsonObject> BuildProductNodes(PageMetadata metadata, ProductFacts facts)`: when `LowestPrice` is `null` or `OfferCount` is below 1 it returns only the `WebPage` node. Otherwise it returns the `WebPage` node with `mainEntity` `{path}#product` and a `Product` node in the shape of playbook 5.2: `@id`, `name`, `description`, `image` (absolute), `url`, `category` (trail joined with ` > `), `additionalProperty` (one `PropertyValue` per entry; omitted when empty), `offers` `{ "@type": "AggregateOffer", "priceCurrency": "USD", "lowPrice", "highPrice", "offerCount" }` with prices from `JsonLdFormats.Money`. `HighestPrice` falls back to `LowestPrice` when null. Never add `review`, `aggregateRating`, `brand` or a single `Offer`. This method applies no gate; SEO-018 calls it for cases.
   - `IReadOnlyList<JsonObject> BuildForVariantPage(PageMetadata metadata, ProductFacts facts)`: calls `BuildProductNodes` only when `metadata.IndexState` is `Indexable` and (`Mode` is `All`, or `Mode` is `TestBatch` and `facts.Path` is in `TestBatchPaths`, ordinal); otherwise returns only the `WebPage` node.
4. Create `StructuredDataProductServiceCollectionExtensions.cs` (`AddStructuredDataProduct`) and `StructuredDataProductModule.cs`.
5. Tests: `BuildProductNodes` output equals the `WebPage` and `Product` nodes of playbook 5.2 for matching facts; no price gives one node; one marketplace still gives `AggregateOffer` with `offerCount` 1; currency is always `USD`; `BuildForItemPage` never contains a node of type `Product`; `BuildForVariantPage` under the three modes, for a path inside and outside the batch, and for a `NoIndex` variant (one node).

**Acceptance.**
- [ ] With default configuration no page emits `Product`.
- [ ] The serialised `lowPrice` of `11.42m` is the string `"11.42"` and `offerCount` is a number.
- [ ] A unit test asserts that no node returned by `BuildForItemPage` has the type `Product` or a `mainEntity`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Mapping the read models to `ProductFacts` (the item and variant page tasks of workstream WEB; the item page calls `BuildForItemPage` only). Choosing the variant test batch: variant pages are first released in cohort 4 (playbook 2.4); the owner then lists about 20 paths in `StructuredData__VariantProduct__TestBatchPaths`, compares the batch with the other variants after 28 days by the measurements of playbook 5.3 step 3, and sets `Mode` to `All` or `None`. Case pages (SEO-018).

### SEO-018 Structured data: case pages and the Product test batch

- Phase: 1
- Size: S
- Model: standard
- Provides: seo:structured-data-case
- Depends on: SEO-017
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/StructuredData/Case/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCaseStructuredData.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/StructuredData/Case/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 5.1 and 5.3; decisions SEO-4 and POS-5; task SEO-017 in this file

**Goal.** A case page describes one product, so decision SEO-4 allows `Product` on it, but only after a test on a small batch: case pages emit `Product` only for the configured test batch (or for all cases after a recorded roll-out), and the markup never contains odds, return figures or gambling words. No forecast or later task may depend on a price rich result for cases.

**Steps.**
1. Create `CaseStructuredDataOptions.cs` bound from `StructuredData:CaseProduct`: `Mode` (enumeration `CaseProductMode` with `None`, `TestBatch`, `All`; default `None`), `TestBatchSlugs` (list of case slugs, default empty), `ForbiddenWords` (default `open`, `unbox`, `win`, `odds`, `expected value`, `return`). Create `Configuration/Web.SeoCaseStructuredData.json`.
2. Create `ICaseNodeBuilder.cs` and `CaseNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string caseSlug, ProductFacts facts)`. It calls `IProductNodeBuilder.BuildProductNodes` (SEO-017, the method without a gate) when `metadata.IndexState` is `Indexable` and `Mode` is `All`, or `TestBatch` and the slug is in `TestBatchSlugs` (ordinal); otherwise it returns only the `WebPage` node, built with `IProductNodeBuilder.BuildForItemPage`. Before calling it checks `facts.Description` and every `Properties` value (not `facts.Name`, which is the game's own name for the case) for a forbidden word (whole word, case-insensitive); when one is found it logs an error and returns only the `WebPage` node.
3. Create `StructuredDataCaseServiceCollectionExtensions.cs` (`AddStructuredDataCase`) and `StructuredDataCaseModule.cs`.
4. Tests: the three modes; a slug outside the batch; a `NoIndex` case; a description containing `unbox` is refused; output for an allowed case equals the playbook 5.3 example for matching facts (`category` `Counter-Strike 2 > Containers`, no `additionalProperty`).

**Acceptance.**
- [ ] With default configuration no case page emits `Product`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Selecting the 10 test cases (SEO-035). Reading the test after 28 days and recording the result in the decisions file (owner, playbook 5.3 steps 3 and 4). The case return calculator page, which never carries `Product` (tools workstream).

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
2. Create `IItemListNodeBuilder.cs` and `ItemListNodeBuilder.cs`: `IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1)`. It returns a `WebPage` node built with `type: "CollectionPage"` and `mainEntity` `{path}#items`, and an `ItemList` node with `@id` `{path}#items`, `name`, `numberOfItems` (`totalItemCount`) and `itemListElement`: at most the first 50 of `shownEntries` (playbook 5.1; list pages show 50 rows) as `ListItem` with `position` (`firstPosition` + index, so page 2 of a list starts at 51), `url` (absolute) and `name`.
3. Create `StructuredDataItemListServiceCollectionExtensions.cs` (`AddStructuredDataItemList`) and `StructuredDataItemListModule.cs`.
4. Tests: 3 entries; 150 entries cut to 50; positions on page 2; empty list gives `numberOfItems` 0 and an empty array.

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

**Out of scope.** Reading front matter (the article page task of workstream WEB).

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

- Phase: 1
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

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:open-graph
- Depends on: SEO-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/OpenGraph/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/OpenGraph/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 3.7; `docs/09-interface-design-system.md` section 1.4 (default social card)

**Goal.** Every page emits the Open Graph and card tags of playbook 3.7, using the static site card until a page supplies its own image.

**Steps.**
1. Create `Seo/OpenGraph/OpenGraphHeadContributor.cs` (`ISeoHeadContributor`, `Order` 200). It writes `<meta property="…" content="…">` for: `og:site_name` (`SeoOptions.SiteName`), `og:type` (`Metadata.OpenGraph.Type`), `og:title` (`Metadata.Title` with a trailing ` - Virtual Economy Index` removed), `og:description` (`Metadata.Description`, omitted when empty), `og:url` (absolute canonical), `og:image` (absolute `OpenGraph.ImagePath`, or `SeoOptions.DefaultSocialImagePath`), `og:image:width` `1200`, `og:image:height` `630`, `og:image:alt` (`OpenGraph.ImageAlternativeText`, or `SeoOptions.SiteName`), `og:locale` `en_US`; and `<meta name="twitter:card" content="summary_large_image">`. When `OpenGraph.Type` is `article` it adds `article:published_time`, `article:modified_time` (both formatted `yyyy-MM-ddTHH:mm:ssZ` with the invariant culture) and `article:author` (absolute `AuthorPath`), each omitted when null.
2. Create `OpenGraphServiceCollectionExtensions.cs` (`AddOpenGraph`) and `OpenGraphModule.cs`.
3. Tests: website page (11 tags, default image); article page (three extra tags); brand suffix removed from `og:title`; values are HTML-attribute-encoded.

**Acceptance.**
- [ ] `og:url` equals the canonical link of SEO-002 for the same metadata.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The server-generated card image (design system component `ShareCard`; page tasks set `OpenGraph.ImagePath` once it exists). The static card file (design system workstream).

### SEO-025 Title, description, heading and alternative text pattern helpers

- Phase: 0
- Size: M
- Model: standard
- Provides: seo:title-patterns, seo:image-alternative-text
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Patterns/`, `site/src/VirtualEconomyIndex.Web/Resources/Seo/Patterns/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Patterns/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 3.1, 3.2, 3.5 and 4.4 (last bullet); decisions URL-1, URL-3 and TECH-12

**Goal.** Page tasks build the title, meta description, H1 and image alternative text of a page type by naming the type and passing values; the length rules of playbook 3.1 are applied in one place.

**Steps.**
1. Create `PagePatternType.cs`: `GameHub`, `ItemList`, `Item`, `Variant`, `Case`, `Collection`, `Movers`, `Marketplace`, `Comparison`, `Index`, `Statistics`, `Release`, `GlossaryTerm`, `Methodology` (the rows of playbook 3.2 that have a pattern).
2. Create `Resources/Seo/Patterns/PagePatternBuilder.resx`. For each type add `<Type>.Title`, `<Type>.TitleWithoutGameTag`, `<Type>.TitleShortest`, `<Type>.Description`, `<Type>.DescriptionExtension` and `<Type>.Heading`. Copy the patterns of playbook 3.2 with lower-camel-case tokens in braces (`{item}`, `{count}`, `{low}`), writing `{gameTag}` for `CS2` and `{gameName}` for `Counter-Strike 2`. `TitleWithoutGameTag` is the title without ` ({gameTag})`; `TitleShortest` also drops the last listed noun (for `Item`: `{item} Price and Chart`). `Movers` uses `{direction}` (`Gainers`, `Losers`) and `{movement}` (`rose`, `fell`). `DescriptionExtension` is one fixed sentence of 30 to 50 characters. Add `BrandSuffix` (` - Virtual Economy Index`) and `PageSuffix` (` - Page {pageNumber}`).
3. Create `IPagePatternBuilder.cs` and `PagePatternBuilder.cs`:
   - `string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1)`: take the first of the three title patterns whose text, plus the page suffix when `pageNumber` is 2 or more, has at most 60 characters; if none fits, use `TitleShortest` and cut the longest value at a word boundary until it fits. Append `BrandSuffix` only when the result stays within 60.
   - `string FinishHandWrittenTitle(string title, int pageNumber = 1)`: the same suffix rules for home, tool and article titles.
   - `string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values)`: under 120 characters, append `DescriptionExtension`; over 155, cut at the last word boundary at or below 154 and end with a full stop.
   - `string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values)`.
   A token without a value throws `KeyNotFoundException` naming the token. Values arrive already formatted (prices as `$12.34`, URL-3).
4. Create `IImageAlternativeTextBuilder.cs` and `ImageAlternativeTextBuilder.cs` with one method per row of playbook 3.5 (`ForItem(itemName, gameName, variantName?)`, `ForCase`, `ForSparkline(subject, changePercent)`, `ForChart(subject, startDate, endDate)`, `ForMarketplaceLogo`), texts in `Resources/Seo/Patterns/ImageAlternativeTextBuilder.resx`.
5. Create `PatternsServiceCollectionExtensions.cs` (`AddSeoPatterns`) and `PatternsModule.cs`.
6. Tests: a theory with one row per type whose expected title, description and heading are typed from playbook 3.2; a 60-character item name gives a title of 30 to 60 characters; brand suffix added at 36 characters and not at 37; ` - Page 2`; description bounds 120 and 155; every alternative text row.

**Acceptance.**
- [ ] `BuildTitle(Item, { item: "AK-47 | Redline", gameTag: "CS2" })` returns `AK-47 | Redline Price, Chart and Markets (CS2)`.
- [ ] No title contains a price, a date or a count that changes daily: `Title` patterns use no numeric token except `{count}` on `ItemList` and `{year}` on `Statistics`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Writing the result into `PageMetadata` (page tasks). Hand-written titles and descriptions (content workstream). H2 texts (page tasks, playbook 3.3).

### SEO-026 Descriptive-text sentence template engine

- Phase: 1
- Size: M
- Model: senior
- Provides: seo:descriptive-text
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/DescriptiveText/Engine/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/DescriptiveText/Engine/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 3.4; decisions SEO-1, HOST-2 and TECH-12; this file, rule S12

**Goal.** A "Data summary" is assembled from sentence families: each family has a condition on the data and at least four phrasings, and the phrasing is chosen by a stable hash of the page identifier, so a page keeps its wording on every render and neighbouring pages differ.

**Steps.**
1. Create `ISentenceFamily.cs`: `public interface ISentenceFamily<TFacts>` with `string Key { get; }`, `int Order { get; }`, `Type ResourceType { get; }`, `IReadOnlyList<string> PhrasingResourceKeys { get; }`, `bool Applies(TFacts facts)` and `IReadOnlyDictionary<string, string> GetValues(TFacts facts)` (token name to formatted value).
2. Create `StablePhrasingSelector.cs`: `static int Select(string familyKey, long pageIdentifier, int phrasingCount)` is the 64-bit FNV-1a hash of the UTF-8 bytes of `"{familyKey}:{pageIdentifier}"` modulo `phrasingCount`. `string.GetHashCode`, `Random` and the clock are forbidden here.
3. Create `SentenceRenderer.cs`: `static string? Render(string template, IReadOnlyDictionary<string, string> values)` replaces `{token}` and returns `null` when a token has no value or an empty value.
4. Create `DataSummary.cs` (`sealed record DataSummary(IReadOnlyList<string> Sentences, bool MeetsMinimum)`), `IDataSummaryBuilder.cs` and `DataSummaryBuilder.cs` (`IDataSummaryBuilder<TFacts>`, registered as an open generic, scoped): `DataSummary Build(long pageIdentifier, TFacts facts, int minimumSentences, int maximumSentences)` takes every registered `ISentenceFamily<TFacts>` in `Order`, keeps those whose `Applies` is true, reads the selected phrasing through `IStringLocalizerFactory.Create(ResourceType)`, renders it, drops `null` results and stops at `maximumSentences`. A family with fewer than 4 phrasing keys or a missing resource throws `InvalidOperationException` naming the family.
5. Create `SummaryNumberFormats.cs` (culture `en-US`): `Money(decimal)` (`$1,234.56`), `Percent(decimal)` (absolute value, one decimal, no sign), `Count(int)`, `Ordinal(int)` (`2nd`), `Multiple(decimal)` (one decimal).
6. Create `DescriptiveTextEngineServiceCollectionExtensions.cs` (`AddDescriptiveTextEngine`) and `DescriptiveTextEngineModule.cs`.
7. In the test folder create the public helper `PhrasingDistribution.cs`: `static double MaximumShare<TFacts>(ISentenceFamily<TFacts> family, IEnumerable<long> pageIdentifiers)` returns the largest share one phrasing receives. Tests: the selector returns the same index in two processes' worth of calls (fixed expected values for three inputs); across identifiers 1 to 500 with four phrasings `MaximumShare` is at most 0.40; a missing value drops the sentence; the maximum cuts; `MeetsMinimum` is false below the minimum; three phrasings throw.

**Acceptance.**
- [ ] Two `Build` calls with the same identifier and facts return identical text; identifiers 1 to 20 produce at least two different phrasings of one family.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Any family (SEO-027, SEO-028). What a page does when `MeetsMinimum` is false (the page task sets `Metadata.IndexState` to `NoIndex` and logs a warning; see the choices table). Prose on any other page type: none is allowed (playbook 3.4).

### SEO-027 Sentence families for item and variant pages

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:descriptive-text-item
- Depends on: SEO-026
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/DescriptiveText/Item/`, `site/src/VirtualEconomyIndex.Web/Resources/Seo/DescriptiveText/Item/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoDescriptiveTextItem.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/DescriptiveText/Item/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 3.4 (item families 1 to 5); decisions SEO-1 and PROD-7; task SEO-026 in this file

**Goal.** Item and variant pages get a data summary of 3 to 6 sentences in which every sentence carries a number the site computed.

**Steps.**
1. Create `ItemSummaryFacts.cs`, a sealed record: `string ItemName`, `string WeaponName`, `decimal? CurrentPrice`, `decimal? PriceThirtyDaysAgo`, `decimal? ThirtyDayChangePercent`, `int MarketplaceCount`, `string? CheapestMarketplaceName`, `decimal? LowestPrice`, `string? DearestMarketplaceName`, `decimal? HighestPrice`, `string? CollectionName`, `int? RankInCollection`, `int? CollectionPricedItemCount`, `decimal? CollectionMedianPrice`, `int? UnitsSoldSevenDays`, `decimal? VolumeTopPercent`, `int? HistoryDays`, `decimal? HistoryLowPrice`, `decimal? HistoryHighPrice`. A variant page passes the variant's own numbers and `ItemName` `{Item} ({Variant})`.
2. Create `ItemSummaryOptions.cs` bound from `DescriptiveText:Item`: `FlatTrendPercent` (3), `MinimumCollectionItems` (5), `MinimumHistoryDays` (30); defaults in `Configuration/Web.SeoDescriptiveTextItem.json`.
3. Create one class per family implementing `ISentenceFamily<ItemSummaryFacts>`, `Order` in steps of 10: `TrendFamily` (change beyond ±`FlatTrendPercent`), `FlatTrendFamily` (within it), `CheapestMarketplaceFamily` (2 or more marketplaces), `PositionInCollectionFamily`, `LiquidityFamily` (the five of playbook 3.4), and `HistoryRangeFamily` (this file's addition; `HistoryDays` at least `MinimumHistoryDays`; first phrasing "Across {days} days of stored history the price has ranged from {low} to {high}."). `Applies` is false when any number the sentence needs is null.
4. One `.resx` per family in `Resources/Seo/DescriptiveText/Item/` with keys `Phrasing1` to `Phrasing4`. `Phrasing1` is the playbook text; write three more that use the same tokens in a different sentence structure. The words `risen` and `fallen` are the token `{direction}`.
5. Create `DescriptiveTextItemServiceCollectionExtensions.cs` (`AddDescriptiveTextItem`) and `DescriptiveTextItemModule.cs`.
6. Tests: per family, `PhrasingDistribution.MaximumShare` over 500 identifiers drawn from `new Random(20261216)` is at most 0.40; every phrasing contains at least one numeric token; facts with only names give zero sentences; complete facts give 5 sentences through `Build(identifier, facts, 3, 6)`; `TrendFamily` and `FlatTrendFamily` never both apply.

**Acceptance.**
- [ ] The pull request description lists all 24 phrasings for the owner's approval (PROD-7).
- [ ] No phrasing contains advice, a prediction or a superlative that the data does not carry.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Mapping read models to `ItemSummaryFacts` and rendering (the item and variant page tasks). Case and group sentences (SEO-028).

### SEO-028 Sentence families for case, collection and list pages

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:descriptive-text-case, seo:descriptive-text-group
- Depends on: SEO-026
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/DescriptiveText/Case/`, `site/src/VirtualEconomyIndex.Web/Seo/DescriptiveText/Group/`, `site/src/VirtualEconomyIndex.Web/Resources/Seo/DescriptiveText/Case/`, `site/src/VirtualEconomyIndex.Web/Resources/Seo/DescriptiveText/Group/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoDescriptiveTextGroup.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/DescriptiveText/Case/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/DescriptiveText/Group/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 3.4 (case families 1 to 3; "Collection and list pages carry 2 to 4 sentences"); decisions SEO-1, POS-5 and PROD-7; task SEO-026 in this file

**Goal.** Case pages get a summary of 3 to 6 sentences and collection and list pages one of 2 to 4 sentences, built the same way as item summaries.

**Steps.**
1. `Case/CaseSummaryFacts.cs`: `string CaseName`, `decimal? CasePrice`, `decimal? ExpectedValue`, `decimal? ReturnPercent`, `bool IsInActiveDropPool`, `DateOnly? LeftDropPoolOn`, `decimal? ChangeSinceDropPoolExitPercent`, `decimal? ThirtyDayChangePercent`, `int? TopItemCount`, `decimal? TopItemsValueSharePercent`, `string? TopItemName`, `decimal? TopItemValueSharePercent`, `int MarketplaceCount`, `string? CheapestMarketplaceName`, `decimal? LowestPrice`, `decimal? HighestPrice`.
2. Case families (`ISentenceFamily<CaseSummaryFacts>`): `ExpectedValueFamily`, `ActiveSupplyFamily` and `RetiredSupplyFamily` (the two halves of playbook family 2), `ValueConcentrationFamily`, plus `CaseTrendFamily` (30-day change, any size) and `CaseCheapestMarketplaceFamily` (2 or more marketplaces) so that 3 sentences are reachable. The text describes; it never tells the reader to open a case (POS-5).
3. `Group/GroupSummaryFacts.cs`: `string GroupName`, `int PricedItemCount`, `decimal? MedianPrice`, `string? CheapestItemName`, `decimal? CheapestItemPrice`, `string? DearestItemName`, `decimal? DearestItemPrice`, `decimal? ThirtyDayMedianChangePercent`. Group families (`ISentenceFamily<GroupSummaryFacts>`): `GroupSizeFamily` (count and median), `GroupRangeFamily` (cheapest and dearest item with prices), `GroupTrendFamily` and `GroupFlatTrendFamily` (split at `DescriptiveText:Group:FlatTrendPercent`, default 3, in `Configuration/Web.SeoDescriptiveTextGroup.json`).
4. One `.resx` per family with `Phrasing1` to `Phrasing4`; `Phrasing1` of the three playbook families is the playbook text.
5. `DescriptiveTextCaseServiceCollectionExtensions.cs` (`AddDescriptiveTextCase`), `DescriptiveTextCaseModule.cs`, and the same pair for `Group`.
6. Tests as in SEO-027 step 6 for every family; complete case facts give at least 4 sentences through `Build(identifier, facts, 3, 6)`; complete group facts give 3 through `Build(identifier, facts, 2, 4)`; a case with no expected value still reaches `MeetsMinimum` only when three other families apply.

**Acceptance.**
- [ ] No phrasing contains the words "open", "unbox", "win", "gamble" or "profit".
- [ ] The pull request description lists every phrasing for the owner's approval (PROD-7).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Mapping read models to the facts (case, collection and list page tasks). Structured data for cases, which must not contain these figures (SEO-018).

### SEO-029 Internal link module rules and anchor text

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:link-modules
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/LinkModules/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoLinkModules.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/LinkModules/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 6.1, 6.2, 6.4 and 4.4 (second bullet); decision MON-5

**Goal.** The rules of the internal linking model are code, not page-task judgement: how many links a module may hold, when it is omitted, which targets are allowed and which anchor texts are refused. Rendering stays with the design system components (`ItemGrid`, `MoversList`, `DataTable`).

**Steps.**
1. Create `LinkModuleOptions.cs` bound from `LinkModules`: `MinimumCandidates` (2), `MaximumGlossaryLinksPerPage` (5), `ForbiddenAnchorTexts` (`view`, `click here`, `more`, `here`) and `Maximums` (`Dictionary<string, int>` keyed `<PageType>:<ModuleName>`). `Configuration/Web.SeoLinkModules.json` holds one entry for every counted module of playbook 6.2, for example `Item:SameCollection` 8, `Item:SameWeapon` 6, `Item:SamePriceBand` 6, `Item:CategoryMovers` 4, `Item:ParentCases` 3, `Item:Tools` 3, `Item:Articles` 3, `Item:GlossaryTerms` 5, `Home:TopMovers` 10. Modules the playbook describes with "every" or "all" have no entry and are not cut.
2. Create `LinkCandidate.cs` (`sealed record LinkCandidate(string Text, string Path, IndexState TargetState)`), `LinkModuleEntry.cs` (`Text`, `Path`) and `LinkModule.cs` (`string Name`, `IReadOnlyList<LinkModuleEntry> Entries`).
3. Create `ILinkModuleBuilder.cs` and `LinkModuleBuilder.cs`: `LinkModule? Build(string pageType, string moduleName, string currentPath, IEnumerable<LinkCandidate> candidates)`. In input order it drops candidates that are `Hidden`, equal `currentPath`, contain `?`, repeat an earlier path, or fail `AnchorTextRules` (logged as an error with the path); cuts to the configured maximum; returns `null` when fewer than `MinimumCandidates` remain.
4. Create `AnchorTextRules.cs`: `bool IsAcceptable(string text)` is false for empty text, a forbidden text (case-insensitive) and a bare price (`^\$?[\d.,]+$`).
5. Create `LinkRelations.cs` with constants `Affiliate = "sponsored nofollow"` and `SortOrFilter = "nofollow"`.
6. Create `GlossaryTermLink.cs` (`Term`, `Path`), `GlossaryLinkMatch.cs` (`Start`, `Length`, `Path`) and `GlossaryLinkPlanner.cs`: `IReadOnlyList<GlossaryLinkMatch> Plan(string plainText, IReadOnlyList<GlossaryTermLink> terms, string currentPath)` finds the first whole-word, case-insensitive occurrence of each term, longest term first, without overlaps, never a term whose path is `currentPath`, at most `MaximumGlossaryLinksPerPage`, ordered by `Start`.
7. Create `LinkModulesServiceCollectionExtensions.cs` (`AddSeoLinkModules`) and `LinkModulesModule.cs`.
8. Tests: each drop rule; the cut; one remaining candidate gives `null`; an uncounted module keeps 200 entries; anchor rules; planner (once per term, limit 5, longest first, self-link skipped).

**Acceptance.**
- [ ] Every number in the playbook 6.2 table appears in the fragment and nowhere in code.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Choosing the candidates (read models) and the markup (page tasks and design system). Inbound-link counts, click depth and the orphan report (`LinkGraphJob`, workstream ING). Applying the planner's matches to rendered Markdown (the article page task).

### SEO-030 Language registry and hreflang sitemap annotations

- Phase: 4
- Size: M
- Model: standard
- Provides: seo:hreflang
- Depends on: SEO-011, SEO-013
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Languages/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Languages/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 4.12; decisions URL-6, TECH-12 and EVD-3; `docs/tasks/EXP-expansion.md` task EXP-021 (configuration keys); task SEO-011 step 3 in this file

**Goal.** When a language is switched on for a page set, the XML sitemaps carry reciprocal, self-referencing `hreflang` annotations with `x-default`; with no language switched on, every sitemap file is byte-identical to before. Run this task only after the translation experiment has passed (EVD-3).

**Steps.**
1. Create `LanguageOptions.cs` bound from `Localisation:Languages` (`Dictionary<string, LanguageSettings>` keyed by language tag such as `de` or `pt-br`) and `LanguageSettings.cs` (`bool Enabled`, `List<string> PageSets`, where a page set is an English path prefix such as `/cs2/items/`). No fragment is created here: with the section absent there are no languages. EXP-021 owns the fragment.
2. Create `ILanguagePathMapper.cs` and `LanguagePathMapper.cs`: `string ToLanguagePath(string englishPath, string languageTag)` (`/de` + path, tag lower-cased), `bool TrySplit(string path, out string languageTag, out string englishPath)` (recognises only configured tags, enabled or not), `IReadOnlyList<string> GetLanguagesFor(string englishPath)` (enabled languages one of whose `PageSets` is a prefix of the path, ordinal order).
3. Create `HreflangSitemapAlternateProvider.cs` implementing `ISitemapAlternateProvider` (SEO-011): for a path (English or prefixed) whose English form has at least one language, return `en`, one entry per language and `x-default` (the English path); otherwise an empty list. The same list is returned for every member of the set, which makes the annotations reciprocal and self-referencing.
4. Create `LanguagesServiceCollectionExtensions.cs` (`AddSeoLanguages`) and `LanguagesModule.cs`.
5. Tests: mapper round trip; an unconfigured prefix (`/xx/`) is not split; no configuration gives empty alternates; with `de` enabled for `/cs2/items/`, the English and German paths of one item return the same three entries; an integration test proves `/sitemaps/static-1.xml` is unchanged without configuration and gains the `xhtml` namespace with it.

**Acceptance.**
- [ ] No `hreflang` link is written into the HTML head by any type in this folder.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Serving `/de/…` pages, the culture provider, the language banner, language cohorts and sitemap entries for translated pages (EXP-021). `og:locale` per language (a later task of this workstream when EXP-021 is split). Translation itself.

### SEO-031 Automated crawl test against the definition of done

- Phase: 1
- Size: L
- Model: senior
- Provides: seo:crawl-test
- Depends on: SEO-002, SEO-003, SEO-005, SEO-007, SEO-009, SEO-013, SEO-015, SEO-017, SEO-024, SEO-025, contract:DatabaseFixture, read-model:PageIndexStateQuery
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Web.Tests/Seo/CrawlTest/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 11.2, 3.1, 3.3, 3.5 to 3.7, 4.2, 4.4, 4.6, 5.1 and 5.8; decisions SEO-4, HOST-2 and section 5 (URL scheme); this file, the choices table

**Goal.** One test crawls the whole site on the sample data set in continuous integration and fails when any page of any released page type breaks a machine-checkable line of the definition of done. A new page type is covered the day its first page becomes reachable, without editing this test.

**Steps.**
1. `SiteCrawler.cs`: starts `WebApplicationFactory<Program>` on `DatabaseFixture`; start paths are `/` and every `<loc>` of every file in `/sitemap.xml`; follows every same-origin `<a href>` once (AngleSharp, already used by the test project; rule S10 if absent), at most 2,000 pages; skips `/account/`, `/search/`, `/go/`, `/share/` and `/style-guide/`. It records `CrawledPage(Path, StatusCode, Headers, Document, LinkedFromPaths)`.
2. `CrawlPageType.cs` and `CrawlPageTypeClassifier.cs`: path to type by the URL scheme of decisions section 5 (`Home`, `GameHub`, `ItemList`, `Item`, `Variant`, `Case`, `Collection`, `Movers`, `Release`, `Tool`, `Marketplace`, `Comparison`, `Index`, `Statistics`, `Article`, `GlossaryTerm`, `Methodology`, `AllItems`, `Hub` for list hubs such as `/cs2/cases/`, `Company`, `Legal`, `Other`).
3. `CommonChecks.cs`: one static method per line of playbook 11.2 "Common to every page type" that a response can prove, each returning a list of `CrawlFailure(Path, Rule, Detail)`: title 30 to 60 characters; description 120 to 155; exactly one H1 and no skipped level; self-referencing absolute canonical; robots meta equal to the stored state from `IPageIndexStateQuery` (playbook 2.1 table); visible breadcrumb texts equal the `BreadcrumbList` names; exactly one JSON-LD script, valid JSON, one `BreadcrumbList`, none of the types of playbook 5.8; the Open Graph fields of 3.7; the `<time datetime>` freshness value equals `Last-Modified` and `dateModified`; `Cache-Control` starts with `public`, an `ETag` is present and a repeat request with `If-None-Match` answers 304; no `Set-Cookie`; every `<img>` has `width`, `height` and `alt`.
4. `PageTypeChecks.cs` with `ExpectedHeadings.cs` (the H2 lists of playbook 3.3 as data): the expected H2 texts that are present appear in the listed order; `Item` pages contain no `Product` node and `Product` appears only on `Variant` and `Case` pages, always with `AggregateOffer`, `priceCurrency` `USD` and no rating (decision SEO-4); a `NoIndex` variant has `noindex, follow`, a self-canonical and no sitemap entry; list-type pages have an `ItemList` of at most 50 entries, answer 301 for `?page=1` and 404 for a page beyond the last, and page 2 is self-canonical with ` - Page 2` in the title.
5. `SiteGraphChecks.cs`: every sitemap URL answers 200, is `Indexable`, is self-canonical and is in one file only; no internal link leads to a 404, a 410, a redirect or a `Hidden` page; every crawled `Indexable` page is reachable from `/`.
6. `DefinitionOfDoneCrawlTests.cs` (`[Trait("Category", "Integration")]`, one crawl shared through a class fixture): one `[Fact]` per method of steps 3 to 5; a failing fact lists up to 20 `path: rule: detail` lines. A type with no crawled page passes. `ReportsPageTypesFound` writes the page count per type to the test output.
7. `KnownFailures.cs`: a list of `(string PathPrefix, string Rule, string FollowUp)`. If a page that already exists on `main` fails a check, do not weaken the check and do not edit the page: add one entry, and report it under "Follow-up needed". A known failure does not fail its fact; an entry that no longer fails does, so the list only shrinks. A page task that fixes its page removes the entry, which is the one permitted edit of this folder by another task.
8. Unit tests `CommonChecksTests` and `PageTypeChecksTests`: for every check one passing and one failing HTML fixture string, and `CrawlPageTypeClassifierTests` with one path per type.

**Acceptance.**
- [ ] The crawl passes on `main` with the pages that exist; a page with two H1 elements or an item page with a `Product` node makes exactly the matching fact fail (proved by the fixture tests).
- [ ] Pages are found only by crawling; `KnownFailures` is the only list of paths, and each entry names its follow-up.
- [ ] The crawl finishes in under 3 minutes on the sample data set.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Lines of 11.2 that need a browser or judgement: layout shift, advertising slot heights, "usable without JavaScript" (the page tasks' end-to-end tests and DES-074), and the Rich Results Test (playbook 10.3). Inbound-link minimums and click depth on real data (`LinkGraphJob`). Fixing a page that fails: the failing page's task owner does that.

### SEO-032 Cohort administration command: list, open, close, prune

- Phase: 1
- Size: M
- Model: senior
- Provides: seo:cohort-administration
- Depends on: SEO-001, contract:IHostCommand, table:urls-indexation-search-content, contract:DatabaseFixture, read-model:SitemapUrlsQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Cohorts/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Cohorts/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.3, 2.5 to 2.7 and 6.6; `docs/07-data-model.md` section 2.4 (`release_cohorts`, `page_index_states`, `link_graph_reports`); `docs/06-architecture.md` section 4.2 (`IndexStateEvaluationJob`, `PagePruningJob`); decision SEO-2; this file, rules S7 and S11

**Goal.** The owner operates the indexation gate with one command instead of editing the database: see the cohorts, open or close one, and return one page to `NoIndex`. The command changes only cohort status and prune columns; filling a cohort with pages stays with `IndexStateEvaluationJob`.

**Steps.**
1. Create `ICohortStore.cs` and `CohortStore.cs`, the only class here that uses `VirtualEconomyIndexDbContext` (entities `ReleaseCohort` and `PageIndexState` of `VirtualEconomyIndex.Domain.Site`; raw SQL through `context.Database` for `link_graph_reports`): `GetCohortsAsync`, `GetPagesAsync(cohortNumber)`, `GetNewestLinkGraphCheckAsync` (`bool?`), `SetStatusAsync(cohortNumber, status, openedAtUtc)`, `PrunePageAsync(urlPath, reason, nowUtc)` (sets `pruned_at_utc`, `prune_reason`, `state` `NoIndex` and `content_changed_at_utc`, so the sitemap and IndexNow jobs pick the page up).
2. Create `CohortsHostCommand.cs` (`Name` `seo-cohorts`, rule S11) with sub-commands:
   - `list`: one line per cohort: number, status, size limit, page count, indexed share, opened date.
   - `list --pages <cohortNumber>`: one tab-separated line per page (path, page type, demand score, inbound link count). For an `Open` or `Closed` cohort these are its pages. For a `Planned` cohort they are the candidates: rows with `passes_data_quality = 1`, no cohort and no `pruned_at_utc`, by `release_priority` descending, at most `size_limit`. This is a preview; `IndexStateEvaluationJob` makes the real selection.
   - `open <cohortNumber>`: allowed only when the cohort is `Planned`, every lower cohort is `Open` or `Closed`, no other cohort is `Open`, and the newest link graph check passed (the orphan rule of playbook 6.6; `--ignore-link-graph` overrides and prints a warning). Sets `Open` and `opened_at_utc` from `TimeProvider`.
   - `close <cohortNumber>`: `Open` to `Closed`. Pages stay `Indexable`; no page is added afterwards.
   - `prune <urlPath> <reason>`: `reason` is one of the three values of `prune_reason`; refused when the page is not `Indexable` or is already pruned.
   Each refusal prints its reason and returns 1.
3. Create `CohortsServiceCollectionExtensions.cs` (`AddSeoCohorts`) and `CohortsModule.cs`.
4. Tests: argument parsing and every refusal with a fake store; integration tests on the sample data (cohort 1 is `Open`): `list` prints five lines; `list --pages 1` prints the 20 sample pages; `open 2` without `--confirm` changes nothing and with it is refused while cohort 1 is open; `close 1 --confirm` then `open 2 --confirm` succeed; `prune` of a sample `Indexable` page removes it from `ISitemapUrlsQuery` results.

**Acceptance.**
- [ ] Without `--confirm` no row changes (asserted by row comparison in the integration test).
- [ ] The command never sets `state` to `Indexable` and never writes `cohort_identifier`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The demand score, the choice of pages and the automatic opening after a passed weekly check (`DemandScoreJob`, `IndexStateEvaluationJob`, `seo:cohort-release`). The monthly pruning rules (`PagePruningJob`). Freezing releases: set `IndexationGate__Paused=true` (architecture section 8).

### SEO-033 Search Console indexation report import

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:indexation-report
- Depends on: SEO-032, contract:IHostCommand, table:urls-indexation-search-content, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Indexation/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoIndexation.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Indexation/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.5, 2.6 and 10.2; `docs/07-data-model.md` section 2.4 (`indexation_checks`); `docs/06-architecture.md` sections 4.2 (`IndexationWeeklyCheckJob`) and 8 (`IndexationGate:*`); decisions SEO-2 and EVD-5

**Goal.** The figures that only the Search Console Page indexing report shows are entered per cohort with one command and stored as a `ManualEntry` row, which the worker never overwrites and which decides whether the next cohort opens. These rows are also the indexation measurements of validation gate B.

**Steps.**
1. Create `IndexationDecisionOptions.cs` bound from `IndexationGate`: `RequiredIndexedPercent` (70), `MinimumCohortAgeDays` (14), `MaximumCrawledNotIndexedPercent` (20), `StallIndexedPercent` (40), and two additions, `StallCrawledNotIndexedPercent` (30) and `StallAfterDays` (28). `Configuration/Web.SeoIndexation.json` holds all six defaults, because the worker's fragment with the first four is not loaded by the Web host; a production override is one setting in the configuration that the publish workflow writes into `web.config` (HOST-5), which the single application process reads for pages and jobs alike.
2. Create `IndexationCheckEntry.cs` (a record with every column of `indexation_checks`) and `IndexationDecisionRule.cs`: `static IndexationCheckEntry Decide(IndexationCheckEntry entry, IndexationDecisionOptions options)` fills both shares, `passes_all_checks` and `decision` by playbook 2.5 and 2.6: `Stall` when the indexed share is below `StallIndexedPercent` at `StallAfterDays` or the crawled-not-indexed share is above `StallCrawledNotIndexedPercent`; `OpenNextCohort` when every threshold passes and no hand-entered or copied check is null or false; otherwise `Hold`.
3. Create `IIndexationCheckStore.cs` and `IndexationCheckStore.cs` (raw SQL through `VirtualEconomyIndexDbContext.Database`; rule S7): `GetAsync(cohortNumber, checkDate)`, `GetNewestAsync(cohortNumber)`, `UpsertManualEntryAsync(entry)` (`INSERT … ON DUPLICATE KEY UPDATE` on `(cohort_identifier, check_date)`, `source_name` `ManualEntry`).
4. Create `IndexationImportHostCommand.cs` (`Name` `seo-indexation-import`, rule S11): arguments `<cohortNumber> <checkDate> --submitted <n> --indexed <n> --crawled-not-indexed <n> --discovered-not-indexed <n> [--core-web-vitals pass|fail] [--search-engine-update pass|fail] [--note <text>]`. `checkDate` must be a Monday. Spot check, crawler and link graph columns are copied from the existing row of that date when the worker wrote one, otherwise left null. The command prints the decided row and one Markdown table row for `docs/tasks/done/indexation-log.md`.
5. Create `IndexationServiceCollectionExtensions.cs` (`AddSeoIndexation`) and `IndexationModule.cs`.
6. Tests: decision rule theory (70 percent at day 14 with all checks passed opens; 69 holds; 39 at day 28 stalls; crawled-not-indexed 31 stalls; a null Core Web Vitals check holds); integration test on the sample `indexation_checks` row: the import replaces `source_name` with `ManualEntry`, keeps the worker's crawler columns, and a second run is idempotent.

**Acceptance.**
- [ ] `indexed > submitted`, a negative count or a date that is not a Monday returns 2 and writes nothing.
- [ ] Without `--confirm` the decided row is printed and nothing is written.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Calling any Search Console interface (`SearchConsoleInspectionJob`, `IndexationWeeklyCheckJob`). Opening the cohort (`IndexStateEvaluationJob` reads the row; or `seo-cohorts open`). The BigQuery export and click measurements of gate B (workstream VAL).

### SEO-034 Launch checklist command

- Phase: 1
- Size: M
- Model: standard
- Provides: seo:launch-checklist
- Depends on: SEO-005, SEO-006, SEO-009, SEO-010, SEO-013, SEO-014, SEO-016, contract:IHostCommand
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/LaunchChecklist/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/LaunchChecklist/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 11.1, 4.2, 4.3, 4.5, 4.8 and 4.9; decisions HOST-2 and HOST-4; this file, rule S11

**Goal.** Every line of the launch checklist that a program can check is checked by one command against a running origin, and the remaining lines are printed as a list for a person. SEO-035 runs it against production.

**Steps.**
1. Create `LaunchCheckResult.cs` (`Name`, `LaunchCheckOutcome` of `Pass`, `Fail`, `Manual`, `Detail`), `ILaunchCheck.cs` (`string Name`, `Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)`) and one class per check in `Checks/`, all using a client that does not follow redirects:
   - `HostRedirectCheck`: `http://` and `www.` answer one 301 to the origin.
   - `NormalisationCheck`: `/CS2` answers one 301 to `/cs2/` and that answers 200.
   - `RobotsFileCheck`: body equals `RobotsFileWriter.Write()`; last line names the sitemap.
   - `SitemapCheck`: every file in the index answers 200; a sample of 50 URLs per file answers 200 with a self-canonical and an indexable robots meta.
   - `IndexNowKeyCheck`: the key file answers 200; with `--submit-indexnow`, `IIndexNowClient.SubmitAsync` for `/` returns `Accepted`.
   - `ConditionalRequestCheck`: a second request with `If-None-Match` answers 304.
   - `CacheAndCookieCheck`: `/` and one item URL from the sitemap have `Cache-Control` starting with `public` and no `Set-Cookie`, with and without a `Cookie` request header; `/search/?q=test` is `private, no-store`.
   - `NotFoundCheck`: an unknown path answers 404.
   - `HomeStructuredDataCheck`: the home page graph holds `Organization` and `WebSite` with the `@id` values of SEO-016.
2. Create `ManualLaunchItems.cs`: the checklist lines, or parts of lines, that no check covers, each with where to look: the redirect table (proved by the integration test of SEO-006), Search Console verification, the page-view counter on `/owner/status/`, the crawler table, maintenance mode, the definition of done and the Rich Results Test (the crawl test of SEO-031 is green on the released commit), script and CSS budgets, the orphan report, cohort 0 content, the cohort 1 list, the `Product` test batch and the indexation log. They are printed as `MANUAL`. Command output is operator text, not interface text, so it is written as string constants, not resources.
3. Create `LaunchCheckHostCommand.cs` (`Name` `seo-launch-check`, argument `<origin>`): runs every `ILaunchCheck`, prints `PASS`, `FAIL` or `MANUAL` per line and returns 1 when any check failed.
4. Create `LaunchChecklistServiceCollectionExtensions.cs` (`AddSeoLaunchChecklist`) and `LaunchChecklistModule.cs`.
5. Tests: each check against a stub `HttpMessageHandler` (one passing and one failing response); an integration test runs the command against `WebApplicationFactory` and expects no `FAIL` except `HostRedirectCheck`, which is skipped for a loopback origin.

**Acceptance.**
- [ ] Every line of playbook 11.1 is either covered by a named check or listed in `ManualLaunchItems` (a unit test counts 21 lines in total; a line about staging, Cloudflare, Bing or the BigQuery export is listed as `MANUAL` with the note "upgrade, MIN-6").
- [ ] No test sends a request outside the test server.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Fixing a failed line (the owning workstream). Running against production (SEO-035).

### SEO-035 Release cohort 1 and close phase 1

- Phase: 1
- Size: M
- Model: senior
- Provides: milestone:phase-1-live
- Depends on: SEO-018, SEO-027, SEO-028, SEO-029, SEO-031, SEO-032, SEO-033, SEO-034, SEO-036, seo:cohort-release, milestone:production-live, milestone:prices-flowing, job:IndexStateEvaluationJob, job:DemandScoreJob, job:LinkGraphJob, job:SitemapAssignmentJob, job:IndexNowSubmissionJob, seo:crawler-hit-recorder, owner:search-console, page:home, page:cs2-game-hub, page:cs2-item-list, page:cs2-item, page:cs2-variant, page:cs2-case, page:cs2-collection, page:cs2-movers, page:cs2-all-items, page:marketplace-profile, page:index, page:learn-article, page:glossary-term, page:methodology, page:tools-hub, content:glossary-batch-1, content:company-pages
- Locks: none
- Owned paths: `docs/tasks/done/indexation-log.md`, `docs/tasks/done/cohort-1-membership.md`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.2 to 2.5, 5.3, 6.6 and 11.1; decisions SEO-2, SEO-3, SEO-4, EVD-5 and section 10 (phase 1 exit); tasks SEO-018, SEO-032 and SEO-034 in this file; `docs/tasks/OWN-owner-actions.md` task OWN-021

**Goal.** Cohort 1 (300 pages) is released on production with every launch check passed and its membership recorded, which starts the 90-day clock of validation gate B. This task writes no application code. Production on simply.com has no shell (HOST-1). The launch check is run from a development machine against the public origin. The `seo-cohorts` commands need the production database: first verify whether simply.com accepts remote connections to it and record the answer; if it does, the agent prepares the exact commands and the owner runs them from a development machine with the production connection string and pastes the output; if it does not, stop and report (rule S11).

**Steps.**
1. Confirm in `docs/tasks/done/` that every "Depends on" entry is done and that the crawl test of SEO-031 reported at least one page for each of: `Home`, `GameHub`, `ItemList`, `Item`, `Case`, `Collection`, `Movers`, `Tool`, `Marketplace`, `Index`, `Article`, `GlossaryTerm`, `Methodology`. A missing type stops the task.
2. Run `dotnet run --project site/src/VirtualEconomyIndex.Web -- --seo-launch-check https://virtualeconomyindex.com --submit-indexnow` from a development machine (with `IndexNow__Key` set in its environment). Every line must be `PASS`; work through the `MANUAL` lines with the owner and record each result.
3. Run `--seo-cohorts list` (cohort 1 must be `Planned`) and `--seo-cohorts list --pages 1`. Write the candidate lines as a table to `docs/tasks/done/cohort-1-membership.md`. Check the composition against playbook 2.4 row "1 (300)" and note every difference, and note every candidate whose inbound link count is below 5.
4. From the 40 cases in the list choose 10 with `new Random(20261216)` over the slugs in ordinal order; record them in the membership file and set `StructuredData__CaseProduct__Mode=TestBatch` and `StructuredData__CaseProduct__TestBatchSlugs__0` to `__9` in the settings that the publish workflow writes into `web.config` (`operations:publish-configuration`), then re-run the publish workflow (playbook 5.3 step 1).
5. After the owner merges the pull request (the review of the list): run `--seo-cohorts open 1 --confirm`, then run the two jobs at once from a browser with `/jobs/run?key=<Owner:Key>&job=IndexStateEvaluationJob` and then `&job=SitemapAssignmentJob` (architecture section 4.1), repeating each call while its answer reports remaining work. Check that `/sitemap.xml` lists the cohort files and that their URL count equals the membership file, allowing for pages that failed the inbound-link minimum (list them).
6. The owner submits each new cohort file in Search Console (the sitemap index was submitted in phase 0, OWN-014). Bing Webmaster Tools is an upgrade (HOST-7); IndexNow already reaches Bing.
7. Create `docs/tasks/done/indexation-log.md` with the header row (date, cohort, submitted, indexed share, crawled-not-indexed share, discovered-not-indexed, decision, note) and a first row for the release day, and write below the table the two gate B review dates: release date plus 90 and plus 180 days (EVD-5).

**Acceptance.**
- [ ] `--seo-cohorts list` on production shows cohort 1 `Open`, and `list --pages 1` equals the membership file except for the differences listed in step 5.
- [ ] `docs/tasks/done/cohort-1-membership.md` lists the pages and the 10 test-batch cases; `docs/tasks/done/indexation-log.md` exists with its first row and both gate B dates.
- [ ] The launch check output with zero `FAIL` lines is pasted into the completion note.
- [ ] No code file changed in this pull request.

**Out of scope.** The second-vertical pilot pages (workstream EXP, which depends on this milestone). The weekly check from the following Monday (OWN-021). Reading the case `Product` test after 28 days (owner, playbook 5.3 steps 3 and 4). Demand tests of gate C (workstream VAL).

### SEO-036 Crawler request logging at the origin

- Phase: 1
- Size: S
- Model: fast
- Provides: seo:crawler-request-log
- Depends on: SEO-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/CrawlerLogging/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCrawlerLogging.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/CrawlerLogging/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 10.1 (row "Server log analysis") and 10.2; `docs/06-architecture.md` sections 9.7 and 11 (what logs may contain); this file, the choices table (row "Crawler logging") and rule S3

**Goal.** Requests from search and assistant crawlers that reach the origin are visible as one log entry and one metric each, so a crawl error is seen the same hour. There is no console on shared hosting (HOST-7): the entry is kept only where the `application_log` table receives it, so `/owner/status/` shows crawler 5xx answers, which are logged at `Warning`. The daily table `crawler_hits_daily`, with verified crawlers, stays the record and is built by `CrawlerLogAnalysisJob` from the host's access log (ING-053). (Since decision SEO-8 of 2026-12-19 the table is built inside the application by SEO-038; ING-053 is superseded.)

**Steps.**
1. Create `CrawlerRequestLogOptions.cs` bound from `CrawlerRequestLog`: `Enabled` (default `true`) and `Crawlers` (`Dictionary<string, string>`, crawler name to user-agent token). `Configuration/Web.SeoCrawlerLogging.json` lists `Googlebot`, `Bingbot` and every crawler named in `Robots:RetrievalCrawlers` and `Robots:TrainingCrawlers` (SEO-010), each with its own name as token.
2. Create `CrawlerRequestClassifier.cs`: `string? Classify(string? userAgent)` returns the first crawler name, in ordinal order of name, whose token occurs in the user agent (ordinal, case-insensitive), otherwise `null`. No verification is done here.
3. Create `CrawlerRequestLogMiddleware.cs`: when enabled and the classifier returns a name, measure the request with `Stopwatch.GetTimestamp` around `next`, then write one log entry, at `Warning` when the status code is 500 or above and at `Information` otherwise, with the template `Crawler request {CrawlerName} {Method} {Path} {StatusCode} {ElapsedMilliseconds}` (path without query string) and record the counter `virtualeconomyindex.seo.crawler_requests` (tags `crawler`, `status_code`) and the histogram `virtualeconomyindex.seo.crawler_request_duration` (milliseconds) on a `Meter` named `VirtualEconomyIndex.Web.Seo`. The client address and the user-agent string are never logged. Other requests pass through with no measurement.
4. Create `CrawlerRequestLogMiddlewareRegistration.cs` (`Order` 50, outside the redirect and entity-tag middleware so that 301, 304, 404 and 410 answers are counted), `CrawlerLoggingServiceCollectionExtensions.cs` (`AddSeoCrawlerLogging`) and `CrawlerLoggingModule.cs`.
5. Tests: classifier (match, no match, null, `Claude-SearchBot` not classified as `ClaudeBot`); middleware with a fake logger and a `MeterListener`: one entry and one measurement for a crawler request with the final status code, none for a browser user agent, none when disabled, no query string and no address in the entry.

**Acceptance.**
- [ ] The response body, status and headers are unchanged by the middleware (asserted in a test), so public HTML stays identical for every visitor (HOST-2).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** The host's access log (written by IIS on simply.com). Verification by reverse DNS or address ranges and the table `crawler_hits_daily` (`CrawlerLogAnalysisJob`, workstream ING). Rate limiting of crawlers (FND-014). Exporting the meter (no exporter at launch, MIN-6; the log line is the record).

### SEO-037 Indexation dashboard page for the owner

- Phase: 2
- Size: M
- Model: standard
- Provides: seo:indexation-dashboard
- Depends on: SEO-033, milestone:accounts, read-model:IndexationDashboardQuery, read-model:LinkGraphProblemsQuery, job:IndexationWeeklyCheckJob, job:LinkGraphJob, seo:crawler-hit-recorder, component:DataTable, component:StatisticTile, component:Badge, component:FormField, component:Button, component:Pagination
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Pages/Owner/Indexation/`, `site/src/VirtualEconomyIndex.Web/Resources/Pages/Owner/Indexation/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/IndexationDashboard/`
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.5, 2.6 and 10.2; `docs/07-data-model.md` sections 2.4 (`indexation_checks`, `link_graph_reports`, `crawler_hits_daily`) and 7 (`IndexationDashboard`, `LinkGraphProblems`); `docs/06-architecture.md` sections 3.6, 3.8 (anti-forgery) and 7 ("Owner pages"); decisions SEO-2, EVD-5 and HOST-2

**Goal.** The owner reads the weekly check of playbook 2.5 on one page and enters the two checks only a person can make, instead of running queries. The page is the indexation half of the weekly dashboard of playbook 10.2.

**Steps.**
1. In `Pages/Owner/Indexation/` create `Index.cshtml` and `Index.cshtml.cs` with `@page "/account/owner/indexation/"`, `[Authorize(Roles = "Owner")]`. The folder is outside `Pages/Account/`, so it gets its own `_ViewStart.cshtml` that sets the same `Layout` value as `Pages/Account/_ViewStart.cshtml` (read that file; do not edit it). The model inherits `PageModel`, not `PublicPageModel`, so the head is `noindex, nofollow` and the response is `private, no-store`. It receives `IIndexationDashboardQuery`, `ILinkGraphProblemsQuery`, `IIndexationCheckStore`, `IOptions<IndexationDecisionOptions>` and `IStringLocalizer<IndexModel>`; no database context.
2. Sections, in this order, all server-rendered with design system components: (a) one row per cohort: status, pages, the newest check's indexed share, crawled-not-indexed share, cohort age, spot check, decision as a `Badge`, each figure beside its threshold from `IndexationDecisionOptions`; (b) link graph: the six counts of the newest `link_graph_reports` row and a paged table of `LinkGraphProblems` (`?problem=<type>&page=<n>`); (c) crawlers: requests per crawler and status class for 7 and 30 days, Googlebot share of 5xx and 429, median response time, share of indexable pages crawled in 30 days; (d) a GET link per cohort to the form of step 3.
3. `Edit.cshtml` and `Edit.cshtml.cs` at `/account/owner/indexation/{cohortNumber:int}/{checkDate}/`: a POST form with anti-forgery token for `passes_core_web_vitals`, `passes_search_engine_update_check` and `note` of that row. `OnPostAsync` loads the row with `IIndexationCheckStore.GetAsync`, sets the three values, runs `IndexationDecisionRule.Decide` and saves with `UpsertManualEntryAsync`, then redirects to the dashboard (303). A missing row is 404.
4. All text in `Resources/Pages/Owner/Indexation/Index.resx` and `Edit.resx`.
5. Tests (integration, sample data; the test factory replaces authentication with a test scheme that signs a user in from the request header `X-Test-Role`): a request without the header gets the challenge (401); a user without the role gets 403; the owner sees cohort 1 with the sample check row and the sample link graph report; posting the form stores `ManualEntry` and the recomputed decision; a POST without the token is 400; the response has `Cache-Control: private, no-store`.

**Acceptance.**
- [ ] The page needs no script and contains no chart library.
- [ ] Every threshold shown comes from `IndexationGate:*` configuration.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx` and `dotnet test site/VirtualEconomyIndex.slnx` pass.

**Out of scope.** Clicks, impressions, positions and click-through by page type for gate B (BigQuery export; workstream VAL). Review pages for distribution posts and index closes (other workstreams' owner pages). The owner navigation entry under `/account/owner/` (workstream ACC). Opening a cohort from the page: use `seo-cohorts open`.

### SEO-038 Crawler hit recorder and the shared crawler list

- Phase: 1
- Size: L
- Model: senior
- Provides: seo:crawler-hit-recorder, seo:crawler-list
- Depends on: SEO-001, SEO-036, contract:ICrawlerHitWriter
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Crawlers/`, `site/src/VirtualEconomyIndex.Web/Seo/CrawlerHits/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCrawlers.json`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCrawlerHits.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/Crawlers/`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/CrawlerHits/`
- Read first: `docs/01-decisions.md` SEO-8, HOST-2, TECH-4 and TECH-13; `docs/06-architecture.md` sections 4.1 (no timers), 8 (`CrawlerLogs:*`), 9.7 ("Crawler hit recorder" and "Page-view counter") and 11 (client address); `docs/07-data-model.md` section 2.4 (`crawler_hits_daily`, `page_index_states.last_crawled_at_utc`); `docs/03-search-engine-optimisation-playbook.md` sections 2.5 and 4.5; task SEO-036 and its completion note `docs/tasks/done/SEO-036.md`; task DAT-087 in `docs/tasks/DAT-data-platform.md`; this file, rules S1 to S12

**Goal.** Every request from a crawler named in the one crawler list `CrawlerLogs:Crawlers` is verified and added to the daily counts of `crawler_hits_daily` and to `page_index_states.last_crawled_at_utc`, from inside the application, because the application cannot read the host's access logs (decision SEO-8). A page request never waits on the database or on a name lookup, and public HTML stays identical for every visitor (HOST-2). This replaces `CrawlerLogAnalysisJob` (ING-053, superseded).

**Steps.**
1. Shared crawler list, folder `Seo/Crawlers/` (namespace `VirtualEconomyIndex.Web.Seo.Crawlers`). `CrawlerDefinitionOptions.cs`: `UserAgentToken` (`[Required]`), `VerificationMethod` (enumeration `CrawlerVerificationMethod.cs`: `ReverseDns`, `AddressRanges`, `None`), `HostNameSuffixes` (list of strings), `AddressRangesUrl` (string, nullable). `CrawlerListOptions.cs` bound from `CrawlerLogs` with `Crawlers` (`Dictionary<string, CrawlerDefinitionOptions>`, `[MinLength(1)]`), validated on start: `ReverseDns` needs at least one suffix, `AddressRanges` needs an absolute HTTPS `AddressRangesUrl`. `CrawlerUserAgentClassifier.cs`: `string? Classify(string? userAgent)` with exactly the rule of SEO-036 (first name in ordinal order of name whose token occurs in the user agent, ordinal and ignoring case; null or empty gives null). `CrawlersServiceCollectionExtensions.cs` (`AddSeoCrawlers`, registers the options and the classifier as a singleton) and `CrawlersModule.cs`.
2. Fragment `Configuration/Web.SeoCrawlers.json`: `CrawlerLogs:Crawlers` with the same 13 names as `Web.SeoCrawlerLogging.json` (Googlebot, Bingbot and the crawlers of `Robots:RetrievalCrawlers` and `Robots:TrainingCrawlers`), each with its name as `UserAgentToken`. Verify each vendor's published verification method on its own documentation page and record the URL and result per crawler in the completion note. Expected, to confirm: `Googlebot` `ReverseDns` with `.googlebot.com`, `.google.com`, `.googleusercontent.com`; `Bingbot` `ReverseDns` with `.search.msn.com`; `GPTBot`, `OAI-SearchBot`, `ChatGPT-User`, `PerplexityBot` and `Perplexity-User` `AddressRanges` with the JSON list each vendor publishes. A crawler whose vendor publishes no method, or a list in another format than the one of step 5, gets `None`. Do not remove or rename `CrawlerRequestLog:Crawlers` in `Web.SeoCrawlerLogging.json`; SEO-039 moves SEO-036 onto this list.
3. Recorder options, folder `Seo/CrawlerHits/` (namespace `VirtualEconomyIndex.Web.Seo.CrawlerHits`): `CrawlerHitRecorderOptions.cs` bound from `CrawlerLogs:Recorder` with the keys and defaults of architecture section 8 (`Enabled` true, `FlushIntervalSeconds` 60, `ShutdownFlushSeconds` 5, `QueueCapacity` 10000, `MaximumPathsPerFlush` 5000, `VerificationCacheMinutes` 1440, `MaximumCachedAddresses` 10000, `AddressRangesRefreshHours` 24, `AddressRangesDownloadTimeoutSeconds` 30, `DnsTimeoutSeconds` 5), in `Configuration/Web.SeoCrawlerHits.json`.
4. `CrawlerHitEntry.cs` (time, crawler name, `IPAddress` client address, path without query string, status code, milliseconds, bytes) and `CrawlerHitQueue.cs` (singleton; a bounded `System.Threading.Channels` channel of `QueueCapacity` entries; `TryEnqueue` returns false and counts the drop when full). `CrawlerHitRecorderMiddleware.cs`: when `Enabled` and the classifier names a crawler, measure with `Stopwatch.GetTimestamp` around `next`, count the bytes written through a pass-through stream that wraps `HttpResponse.Body` for this request only and is restored in `finally`, enqueue one entry with the final status code (500 when `next` throws, then rethrow, as SEO-036 does), and ask the flusher to start a flush when one is due. Any other request passes through with no measurement. `CrawlerHitRecorderMiddlewareRegistration.cs`: `ISeoMiddlewareRegistration` with `Order` 55 (rule S3).
5. Verification, behind `ICrawlerVerifier.cs` (`Task<CrawlerVerificationResult> VerifyAsync(string crawlerName, IPAddress address, bool allowLookups, CancellationToken)` with results `Verified`, `Failed`, `NotChecked`): `ReverseDnsCrawlerVerification` through `ICrawlerDnsResolver.cs` (reverse and forward lookups; the default `SystemCrawlerDnsResolver` wraps `System.Net.Dns` with the `DnsTimeoutSeconds` timeout) checks the suffix and the forward confirmation; `AddressRangeCrawlerVerification` downloads `AddressRangesUrl` through the named `HttpClient` `CrawlerAddressRanges` (`User-Agent` from the configuration value `Ingestion:UserAgent`, timeout `AddressRangesDownloadTimeoutSeconds`), parses `{"prefixes": [{"ipv4Prefix": "..."} or {"ipv6Prefix": "..."}]}`, refreshes at most every `AddressRangesRefreshHours`, and keeps the last good list when a download or parse fails (logged at `Warning`); `None` is `Verified`. `CrawlerVerificationCache.cs`: results by crawler name and a SHA-256 hash of the address salted with 32 random bytes chosen at construction, kept `VerificationCacheMinutes`, at most `MaximumCachedAddresses` entries (the oldest is evicted). A lookup error or timeout is `Failed` and is not cached. With `allowLookups` false (the last flush) an uncached pair is `NotChecked`.
6. `CrawlerHitFlusher.cs` (singleton; no `BackgroundService` and no timer, TECH-4): the first crawler request after `FlushIntervalSeconds` since the last flush starts one flush without awaiting it in the request (an `Interlocked` flag lets only one run at a time); on construction it registers with `IHostApplicationLifetime.ApplicationStopping` a last flush with `allowLookups` false that it waits for at most `ShutdownFlushSeconds`. A flush: drains the queue; verifies each distinct crawler and address pair (step 5; `Failed` gives the crawler name `Unverified`, `NotChecked` drops the entry and counts it); finds page types of at most `MaximumPathsPerFlush` distinct paths with `ICrawlerHitWriter.GetPageTypesAsync` (further paths and unknown paths are `Other`); aggregates per `(hit_date, crawler_name, page_type, status_code)` with `CrawlerHitAggregation.cs` (static, pure: request count, bytes, median and nearest-rank 95th percentile of the milliseconds); calls `ICrawlerHitWriter.AddAsync`; and calls `AdvanceLastCrawledAsync` with the newest time per path of verified `Googlebot` entries. A failed write is logged at `Warning` and its aggregates and crawled pages are kept and merged into the next flush (the merge adds counts and bytes, takes the request-weighted median and the larger 95th percentile, and the newest time per path). Each flush logs, at `Information`, the entries per crawler, unverified, dropped and not-checked counts and the number of paths resolved; never an address, a hash of one, a user agent or a query string.
7. `CrawlerHitsServiceCollectionExtensions.cs` (`AddSeoCrawlerHits`) and `CrawlerHitsModule.cs` (rule S2): register the options, queue, verifiers, cache, flusher, the named client and the middleware registration only when `CrawlerLogs:Recorder:Enabled` is true.
8. Tests, all without network or database (fake `ICrawlerHitWriter`, fake `ICrawlerDnsResolver`, `FakeTimeProvider`, address-range fixtures recorded from the vendors' published files and cut to a few prefixes in `Fixtures/<crawler>-address-ranges-<yyyy-MM-dd>.json`, served by a fake `HttpMessageHandler`): classifier cases of SEO-036 (including `Claude-SearchBot` not classified as `ClaudeBot`); a verified Googlebot request gives one aggregate under `Googlebot` and one crawled page; a spoofed Googlebot (wrong host name, or a forward lookup that does not return the address) is `Unverified` and moves no crawl time; an address inside and outside a recorded range; a failed range download keeps the last good list; the cache answers a second flush without a lookup and evicts the oldest entry at the limit; a browser user agent and a disabled recorder record nothing; the response body, status and headers are unchanged (assert byte for byte) and no `Set-Cookie` is added; status 304 and 404 answers are recorded; a full queue drops and counts; only one flush runs at a time and a request does not wait for it (the fake writer blocks until released while the request completes); a throwing writer keeps the aggregates for the next flush; the last flush makes no lookup and drops uncached entries; aggregation arithmetic (median and 95th percentile of 1, 2 and 20 values); paths above `MaximumPathsPerFlush` become `Other`; no log entry contains the client address or the user agent (capturing logger).

**Acceptance.**
- [ ] No type in `Seo/CrawlerHits/` or `Seo/Crawlers/` uses `VirtualEconomyIndexDbContext` or `MySqlDataSource`; every database statement goes through `ICrawlerHitWriter` (rule S7: this task's only data access).
- [ ] Every number of the steps is a `CrawlerLogs:Recorder:*` key (TECH-13), and the only crawler list read is `CrawlerLogs:Crawlers`.
- [ ] The completion note lists the verification method found for each of the 13 crawlers, with the documentation URL and the date read, and whether the address of a request and reverse lookups work on the simply.com host (Verify after the first publish; if reverse lookups fail there, say so under "Follow-up needed").
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The writer (DAT-087). Moving SEO-036 onto the shared list and removing `CrawlerRequestLog:Crawlers` (SEO-039). Reading `crawler_hits_daily` (`IndexationWeeklyCheckJob`, ING-054; the dashboard, SEO-037; `/owner/status/`, WEB-058). Blocking or rate limiting crawlers (FND-014). Linking the crawler list to the `Robots` lists at run time (a crawler added to `robots.txt` is added to this fragment by hand, as SEO-036 records).

### SEO-039 Crawler request log reads the shared crawler list

- Phase: 1
- Size: S
- Model: fast
- Provides: none
- Depends on: SEO-036, SEO-038
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/CrawlerLogging/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SeoCrawlerLogging.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Seo/CrawlerLogging/`
- Read first: `docs/01-decisions.md` SEO-8 and TECH-13; `docs/06-architecture.md` section 8 (row `CrawlerLogs:Crawlers:<CrawlerName>:*`); tasks SEO-036 and SEO-038 in this file and their completion notes; this file, rules S1 to S12

**Goal.** The crawler request log of SEO-036 classifies crawlers from the one crawler list `CrawlerLogs:Crawlers` (decision SEO-8), so the site has a single crawler list in configuration instead of two.

**Steps.**
1. In `CrawlerRequestLogOptions.cs` remove the property `Crawlers`; keep `Enabled`. In `Configuration/Web.SeoCrawlerLogging.json` remove `CrawlerRequestLog:Crawlers` and keep `CrawlerRequestLog:Enabled`.
2. Replace `CrawlerRequestClassifier.cs` by the shared `CrawlerUserAgentClassifier` of `Seo/Crawlers/` (SEO-038): the middleware receives `CrawlerUserAgentClassifier` instead; delete `CrawlerRequestClassifier.cs`. `AddSeoCrawlerLogging` calls `AddSeoCrawlers` (which uses `TryAdd` registrations, so calling it twice is harmless; if it does not, stop and report under rule S10).
3. Update the tests of `Seo/CrawlerLogging/`: the classifier tests move to SEO-038's tests and are deleted here; the middleware tests build the classifier from a `CrawlerLogs:Crawlers` in-memory configuration; add a test that a configuration with only `CrawlerLogs:Crawlers` (and no `CrawlerRequestLog:Crawlers`) logs a Googlebot request.

**Acceptance.**
- [ ] `git grep -n "CrawlerRequestLog:Crawlers\|CrawlerRequestLogOptions.Crawlers" site/` finds nothing.
- [ ] The log entry, its level, the meter names and the middleware order 50 are unchanged.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The crawler list itself and its verification fields (SEO-038). The page-view counter (WEB-057) and the validation counter (VAL-004), which already read `CrawlerLogs:Crawlers:*:UserAgentToken` and need no change.
