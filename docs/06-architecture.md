# Architecture

Date: 2026-12-16. This document agrees with `docs/01-decisions.md`; decision identifiers are cited in brackets. The schema and the named read models are in `docs/07-data-model.md`. Payment provider details are in `docs/05-monetisation-plan.md`.

Conventions used here:

- "Verify" marks a fact not confirmed on a primary source. The first task that depends on it confirms it and records the result in its completion note.
- All times are Coordinated Universal Time (suffix `Utc` in identifiers). All intervals are seconds unless stated.
- Names imposed by a third party (`Id` on ASP.NET Core Identity classes, the environment variable names of section 9.5) are exempt from TECH-14. Everything we name ourselves is written in full.
- Minimal first (MIN-1 to MIN-6). This document describes what runs at launch. Anything heavier (a content delivery network, a separate database server, staging, error tracking, uptime monitoring, external backups, a separate server for background work) is in section 13 with the measured problem that switches it on. Nothing in section 13 is built before its trigger.

## 1. System overview

```
        Visitors, crawlers, API clients          simply.com URL cron, every 5 minutes
                     |                                     |  GET /jobs/run?key=<Owner:Key>
                     |  DNS at simply.com (HOST-3)         |
                     v                                     v
+--------------------------------------------------------------------------------+
| simply.com Standard Suite, ASP variant: Windows, IIS 10, shared, 1 GB (HOST-1) |
|                                                                                |
|  IIS (HTTPS with the control panel's Let's Encrypt certificate, logs)          |
|    |  ASP.NET Core Module, out-of-process hosting                              |
|    +--> VirtualEconomyIndex.Web, self-contained win-x86, one process:          |
|    |      Razor Pages                                                          |
|    |      /api/v1/... and /embed/... (Api class library)                       |
|    |      /jobs/run: bounded job steps (Worker class library, TECH-4)          |
|    |      in-process output cache                                              |
|    |                                                                           |
|    +--> arbitrage.virtualeconomyindex.com, owned by the CS Arbitrage plan      |
|                                                                                |
|  simply.com backups of web space and databases (HOST-6)                        |
+-------+------------------------------------+-----------------------------------+
        | MySQL protocol, inside simply.com  | outbound HTTPS
        v                                    v
  MySQL 8.4 at simply.com              Marketplace APIs, ByMykel catalogue files,
  virtualeconomyindex_com_db on        Google Search Console, IndexNow; later:
  mysql46.unoeuro.com                  European Central Bank, email provider,
  (TECH-3, HOST-8)                     Telegram, Discord, payment provider

  GitHub Actions --FTP over TLS--> web space (HOST-5)
```

There is one application process. Pages, API endpoints and jobs share the process and the database; they never call each other over HTTP. The one exception is `LinkGraphJob` (section 4.2), which reads rendered public pages through the public address the way a crawler would. Only jobs call marketplaces. Only page handlers under `/account/` and `/owner/` handle accounts and owner access. Jobs do not run on timers: they run in bounded steps when the simply.com URL cron calls `/jobs/run`, and a MySQL lock makes sure only one call runs jobs at a time (section 4.1). IIS may stop the process when it is idle and recycles it when it chooses; nothing in the design depends on the process staying alive between requests.

**Page view, output-cache hit.** Browser → IIS → the application, in process. Middleware order: forwarded headers, trailing-slash and lowercase redirect, redirect table lookup, rate limiter, security headers, page-view counter (section 9.7), output cache. The stored response is returned (budget 20 ms). The database is not contacted.

**Page view, output-cache miss.** As above, then routing and the page. The page model calls one or more read-model queries (each cached in memory), renders, and the response is stored in the output cache with its tags and returned with normal `Cache-Control` and `ETag` headers (section 3.3), which browsers use and a future content delivery network would use (section 13).

**Marketplace to rendered page.**

1. At a `/jobs/run` call, `ConnectorPollingJob` calls the marketplace through the connector's rate-limited `HttpClient`.
2. The connector yields `MarketplaceObservation` records.
3. The pipeline matches each record to an `item_variants` row by market hash name, converts the price to United States dollars when needed, rejects an observation more than 10 times away from the last reference price (PROD-4), and compares with `marketplace_listing_summaries`.
4. Changed rows are written to `price_observations` with multi-row `INSERT` statements of at most 1,000 rows, duplicates ignored; summaries are upserted the same way (TECH-3, DATA-2).
5. `ReferencePriceJob` recomputes `reference_prices` for changed variants and writes `cache_invalidation_events`.
6. `HourlyRollupJob` and `DailyRollupJob` build the history tables; index (hourly, PROD-3), movers and capitalisation jobs read reference prices.
7. At the end of every job step the job runner hands new `cache_invalidation_events` to the cache invalidation step handler, which evicts matching tags from the in-process output cache (section 3.4). The next request re-renders.

Worst-case delay from marketplace change to visitor: the polling interval, rounded up to the next `/jobs/run` call (`Jobs:CallIntervalSeconds`, 300), plus the reference price interval (300), plus one call if the budget of the first call was used up, plus the browser's `max-age` (at most 60 on price pages). In practice prices refresh every 5 to 15 minutes (TECH-4).

## 2. Solution structure

### 2.1 Projects and dependency rules

All projects are under `site/src/`. A reference not in this table is forbidden; `VirtualEconomyIndex.Domain.Tests` contains an architecture test that fails the build on a forbidden reference.

| Project | Responsibility | May reference |
|---|---|---|
| `VirtualEconomyIndex.Domain` | Entities, value objects, enumerations, fee mathematics, index mathematics, slug generation, calculators. Pure C#; no packages | nothing |
| `VirtualEconomyIndex.Data` | `VirtualEconomyIndexDbContext`, entity configurations, migrations, read-model queries, bulk writers, the migrator, the composition contracts of section 2.3 | Domain |
| `VirtualEconomyIndex.Ingestion` | Marketplace connectors, catalogue and exchange-rate source clients. Fetch and normalise only; never touches the database context | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Notifications` | Senders for email, Telegram, Discord and web push; message templates | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Worker` | Class library, no `Program.cs`: the schedule reader, the step-based job runner, the `/jobs/run` endpoint and all jobs. Loaded by Web through module scanning (TECH-4) | Domain, Data, Ingestion, Notifications |
| `VirtualEconomyIndex.Api` | Class library, no `Program.cs`: public data endpoints under `/api/` and embeds under `/embed/`, mapped by Web through `IEndpointModule` (HOST-4) | Domain, Data |
| `VirtualEconomyIndex.Web` | The one deployable application and the only `Program.cs`: Razor Pages, accounts, owner pages, billing webhook; hosts the Api endpoints and the Worker jobs | Domain, Data, Api, Worker. The references to Api and Worker exist only so their assemblies ship with Web and are found by module scanning (section 2.3); Web code never names an Api or Worker type |
| `tests/<Project>.Tests` | Tests for one project | that project and what it references |
| `tests/VirtualEconomyIndex.EndToEnd` | Playwright tests against a running site | none (drives HTTP) |

### 2.2 Folder convention

One feature is one folder. A task creates or edits files only inside its own feature folder.

| Project | Folders |
|---|---|
| Domain | `Catalogue/`, `Pricing/`, `Fees/`, `Indexes/`, `Slugs/`, `Accounts/`, `Calculators/<CalculatorName>/` |
| Data | `Composition/` (including `Composition/Jobs/`, the step-completed hook of section 4.1), `Context/`, `Configurations/<Area>/` (one `IEntityTypeConfiguration` class per entity), `Migrations/`, `Queries/<Area>/` (one query interface, one implementation and its read-model records per file set), `Writers/`, `Seeding/`, `Imaging/` (the rasteriser of section 3.9) |
| Ingestion | `Shared/` (HTTP client helper, rate limiter handler, recorded-response handler), `Connectors/<ConnectorName>/`, `Catalogue/<GameName>/`, `ExchangeRates/` |
| Notifications | `Shared/`, `Channels/<ChannelName>/`, `Templates/<TemplateName>/` |
| Worker | `Scheduling/` (schedule reader, job runner, `/jobs/run` endpoint), `Jobs/<JobName>/`, `Distribution/` (GRO workstream) |
| Web | `Pages/<Area>/`, `Pages/Shared/`, `Components/`, `Features/<FeatureName>/`, `Seo/`, `Styles/`, `Resources/`, `wwwroot/` |
| Api | `Shared/` (envelope, key authentication, rate limiting), `Endpoints/<ResourceName>/`, `Embeds/<EmbedName>/`, `Documentation/` (the `/docs/` page of section 6) |
| every project | `Configuration/<ProjectShortName>.<FeatureName>.json` (section 8) |

File names equal the type name. One public type per file.

### 2.3 Self-registration (REPO-3)

No task edits `Program.cs`, a central list, or a shared configuration file. Four contracts make this possible.

**Feature module** — `VirtualEconomyIndex.Data/Composition/IFeatureModule.cs`. It lives in Data because Domain may not reference dependency-injection packages and every other project references Data.

```csharp
public interface IFeatureModule
{
    void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment);
}
```

Each feature folder contains `<FeatureName>ServiceCollectionExtensions.cs` with one method `public static IServiceCollection Add<FeatureName>(this IServiceCollection services, IConfiguration configuration)` and `<FeatureName>Module.cs`, a three-line `IFeatureModule` that calls it. Web features that map endpoints also implement:

```csharp
public interface IEndpointModule   // Data/Composition/IEndpointModule.cs
{
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
```

**Discovery.** `Data/Composition/ModuleDiscovery.cs` exposes:

```csharp
public static IHostApplicationBuilder AddVirtualEconomyIndexModules(this IHostApplicationBuilder builder);
public static IEndpointRouteBuilder MapVirtualEconomyIndexEndpoints(this IEndpointRouteBuilder endpoints);
```

`AddVirtualEconomyIndexModules` (a) loads every assembly named `VirtualEconomyIndex.*` listed in `DependencyContext.Default.RuntimeLibraries` (package `Microsoft.Extensions.DependencyModel`; `Assembly.GetReferencedAssemblies` is not used because the compiler drops unused references), (b) adds every `Configuration/*.json` file from `AppContext.BaseDirectory` in ordinal file-name order, then `appsettings.json`, `appsettings.<Environment>.json`, then environment variables, (c) instantiates every non-abstract `IFeatureModule` with a public parameterless constructor, in ordinal order of full type name, and calls `Register`. Modules must not depend on registration order. `VirtualEconomyIndex.Web/Program.cs` is the only `Program.cs`. It is written once in the foundation wave and calls only these two methods plus the middleware of section 1; the Api endpoints and the Worker jobs are registered by their own modules, found by the same scan because Web references both projects.

**Background job** — `VirtualEconomyIndex.Worker/Scheduling/IBackgroundJob.cs`. A job does one bounded step per call and says whether its run is complete (TECH-4).

```csharp
public interface IBackgroundJob
{
    string Name { get; }   // configuration section Jobs:<Name>
    Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken);
}

public sealed record JobStepContext(
    long JobRunIdentifier,                  // the job_runs row of this step
    DateTime StepStartedAtUtc,
    DateTime DeadlineUtc,                   // finish the step before this time
    DateTime RunStartedAtUtc,               // start of the first step of the current run
    DateTime? PreviousSuccessStartedAtUtc,  // start of the first step of the last completed run
    string? SavedState);                    // what the previous step returned; null at the start of a run

public sealed record JobStepResult(
    bool IsComplete,          // true: the run is finished; false: call again with SavedState
    string? SavedState,       // opaque text, usually JSON, at most 4,000 characters
    int ProcessedCount,
    int FailedCount,
    int? RemainingCount,      // the job's own estimate of the backlog, shown on /owner/status/
    string Summary)
{
    public static JobStepResult Completed(int processedCount, int failedCount, string summary);
    public static JobStepResult Continue(string savedState, int processedCount, int failedCount, int? remainingCount, string summary);
}

public interface IBackgroundJobSource   // for jobs created from data, for example one per connector
{
    IEnumerable<IBackgroundJob> CreateJobs();
}
```

A job class is registered by its feature module with `services.AddBackgroundJob<TJob>()` (scoped). Nothing runs on a timer: the job runner (`Worker/Scheduling/`) runs due jobs only when `/jobs/run` is called, or once when the host command `--run-job <Name>` is used (section 4.1). The schedule is read from `Jobs:<Name>` (section 8); a job with no configuration section stops the application at start with a clear error. A job that finishes its work in one step simply returns `JobStepResult.Completed(...)`; a job with more work than fits in `DeadlineUtc` stores where it stopped in `SavedState` and returns `JobStepResult.Continue(...)`.

**Sitemap section** — `VirtualEconomyIndex.Web/Seo/Sitemaps/ISitemapSectionProvider.cs`.

```csharp
public interface ISitemapSectionProvider
{
    string SectionName { get; }
    Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, CancellationToken cancellationToken);
}
public sealed record SitemapFile(string FileName, DateTime LastModifiedUtc);
public sealed record SitemapUrl(string Path, DateTime LastModifiedUtc);
```

`/sitemap.xml` lists every file of every provider; `/sitemaps/{fileName}.xml` streams one file. One generic provider (`ProgrammaticPagesSitemapProvider`, SEO workstream) reads `page_index_states`; areas with hand-made pages (legal, company, tools) add their own provider in their own folder.

**Navigation entry** — `VirtualEconomyIndex.Web/Components/Navigation/INavigationEntryProvider.cs`.

```csharp
public interface INavigationEntryProvider
{
    ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken);
}
public sealed record NavigationEntry(NavigationArea Area, string LabelResourceKey, Type ResourceType, string Path, int Order, string? ParentPath);
public enum NavigationArea { Header, HeaderGameMenu, Footer, AccountMenu }
```

`NavigationService` merges all providers, sorts by `Order` then `Path`, and caches the result for 600 seconds.

Razor Pages are discovered by file path. Entity configurations are discovered with `ApplyConfigurationsFromAssembly`. Localisation resources are one file per page or component. Tests are one class per file.

### 2.4 Database access (TECH-3)

Finding, checked on nuget.org on 2026-12-16: `Pomelo.EntityFrameworkCore.MySql` has no stable release for Entity Framework Core 10 (latest stable 9.0.0, August 2025, limited to Entity Framework Core 9). Oracle's `MySql.EntityFrameworkCore` 10.0.12 targets `net10.0` and Entity Framework Core 10. By the rule in TECH-3 the provider is therefore **`MySql.EntityFrameworkCore`** (`options.UseMySQL(connectionString)`).

Consequences:

- Oracle's provider uses the `MySql.Data` driver. Raw-SQL writers and jobs use **`MySqlConnector`** (`MySqlDataSource`). Both drivers are in the process: Entity Framework Core through `MySql.Data`; everything in `Data/Writers/` and raw-SQL jobs through `MySqlConnector`. Both read `ConnectionStrings:VirtualEconomyIndex`; use only connection-string keys both drivers accept.
- **Bulk writes** (TECH-3) are multi-row `INSERT ... ON DUPLICATE KEY UPDATE` statements (or `INSERT IGNORE` where duplicates are simply ignored) of at most `Data:BulkInsertRowsPerStatement` (1,000) rows, with parameters, one statement per batch, each batch its own short transaction. Shared hosting usually disables `LOAD DATA LOCAL INFILE`, which `MySqlBulkCopy` needs; `MySqlBulkCopy` may be used only if the check below shows `local_infile` is on, and it is never required.
- The production database is `virtualeconomyindex_com_db` on `mysql46.unoeuro.com`, reached from the same hosting, so no remote access is needed (TECH-3, HOST-8). Verify after the first publish, from the host (the database facts row of `/owner/status/`, section 9.7): the MySQL version (8.4 expected), `@@local_infile`, `@@max_connections` and `@@max_user_connections`, whether the connection can use TLS, the round-trip time of a simple query, and the size limit of the plan. Server-level settings (buffer pool, `ngram_token_size`, time zone) cannot be changed on the shared database; the application therefore sets the session time zone to `+00:00` on every connection and relies on the default `ngram_token_size` of 2. Named locks (`GET_LOCK`) are server-wide on a shared server, so every lock name starts with the database name.
- For local development and tests the database is MySQL 8.4 in Docker (TECH-9). Developers reach the production database only through the simply.com control panel's tools, if at all; continuous integration never does.
- The first foundation task verifies, against a MySQL 8.4 container: (a) migrations apply, including the migration lock introduced in Entity Framework Core 9; (b) ASP.NET Core Identity stores work with `long` keys; (c) the `snake_case` naming convention of the data model works; (d) a multi-row `INSERT ... ON DUPLICATE KEY UPDATE` of 1,000 rows updates existing keys and inserts new ones, and `INSERT IGNORE` skips duplicate keys (optional: `MySqlBulkCopy` with `ConflictOption.Ignore`, recorded but not required); (e) both drivers accept the one connection string. If (a) to (c) fail, the fallback is `Microting.EntityFrameworkCore.MySql` 10.x, a maintained fork of Pomelo on `MySqlConnector` (one driver only); that switch is a change to TECH-3.

## 3. Web application

### 3.1 Razor Pages conventions

Every page declares its route explicitly with `@page "<template>"`. Folders mirror section 5 of the decisions file:

| Folder `Pages/…` | Routes |
|---|---|
| `Home/` | `/` |
| `Games/` | `/{gameSlug:game}/` |
| `ItemLists/` | `/{gameSlug:game}/{categorySlug}/`, `/{gameSlug:game}/{categorySlug}/{subcategorySlug}/` |
| `Items/` | `/{gameSlug:game}/items/{itemSlug}/`, `…/{itemSlug}/{variantSlug}/` |
| `Containers/` | `/{gameSlug:game}/cases/`, `…/cases/{containerSlug}/` |
| `Collections/` | `/{gameSlug:game}/collections/`, `…/{collectionSlug}/` |
| `Movers/` | `/{gameSlug:game}/movers/gainers/`, `…/losers/` |
| `Updates/` | `/{gameSlug:game}/updates/{updateSlug}/` |
| `Tools/` | `/{gameSlug:game}/tools/{toolSlug}/` (one page file per tool, literal slug) |
| `Marketplaces/` | `/marketplaces/`, `/marketplaces/{marketplaceSlug}/`, `/marketplaces/{firstSlug}-vs-{secondSlug}/` |
| `Indexes/`, `Currencies/`, `Statistics/`, `Learn/`, `Glossary/`, `Methodology/` | as in the URL scheme |
| `Company/` | `/pricing/`, `/about/`, `/press/`, `/contact/`, `/authors/{authorSlug}/` |
| `Legal/` | `/legal/{documentSlug}/` |
| `Account/` | `/account/…` |
| `Owner/Indexation/` | `/account/owner/indexation/`, `/account/owner/indexation/{cohortNumber:int}/{checkDate}/` (the owner's indexation dashboard; role `Owner`; the folder is outside `Account/` because workstream SEO owns it, and the URL stays under `/account/` because the session cookie is scoped there, HOST-2) |
| `Owner/Status/` | `/owner/status/` (HOST-7; section 9.7). Protected by `Owner:Key`, not by an account, so it works from phase 0 before accounts exist (TECH-11). `noindex`, `private, no-store`, disallowed in `robots.txt` |
| `AllItems/` | `/{gameSlug:game}/all-items/` (HTML sitemap, 500 links per page; read model `AllItemsPage`) |
| `Share/` | `/share/{shareToken}/` (public value card page, `noindex, nofollow`; section 3.9) |
| `StyleGuide/` | `/style-guide/`, `/style-guide/{componentName}/`; mapped only when `StyleGuide:Enabled` is true, otherwise 404 (design system section 10.1) |
| `Search/` | `/search/` |
| `Errors/` | `/errors/{statusCode}/` |

Rules:

1. `{gameSlug:game}` is a route constraint (`Seo/GameSlugRouteConstraint.cs`) that accepts only slugs in `games` (cached 600 seconds). Literal segments outrank parameters, so `/cs2/cases/` never reaches the category page. Category slugs may not equal a reserved word (`items`, `cases`, `collections`, `movers`, `updates`, `tools`, `all-items`).
2. `RouteOptions.LowercaseUrls = true`, `AppendTrailingSlash = true`. `CanonicalPathMiddleware` answers 301 for a path with upper-case letters or without the trailing slash. `RedirectMiddleware` answers 301 from `url_redirects` (cached 300 seconds) (URL-5).
3. A public page model inherits `PublicPageModel` (`Seo/PublicPageModel.cs`), which exposes `PageMetadata Metadata` (title, description, canonical path, robots directive, breadcrumb, structured-data objects, cache tags). The layout renders the head from it.
4. A page model receives only query interfaces from `Data/Queries` and `IStringLocalizer<T>`. It never receives the database context. `OnGetAsync` returns `NotFound()` when the read model is `null` or its index state is `Hidden` (SEO-2); for `NoIndex` it sets `robots` to `noindex, follow`.
5. The view's model is the page model; the data is one immutable read-model record. Views contain no `@inject` of data services and no database calls. View components receive data through parameters.
6. Public pages contain no POST forms. Sorting, filtering, paging and calculators use links or GET forms (URL-4, TECH-2). The canonical is the bare path; a page number above 1 is self-canonical. A filter combination with no results returns 404.
7. Every displayed price is rendered by the `PriceDisplay` component (`docs/09-interface-design-system.md` section 4.1) with source marketplace and observation time (DATA-3).

### 3.2 Query layer

Each page type has one query interface in `Data/Queries/<Area>/` returning one read model (listed in `docs/07-data-model.md` section 7). Implementations use `AsNoTracking` projections or raw SQL, never lazy loading. Each is wrapped by `CachedQuery` using `HybridCache` (in-memory only) with the durations of section 3.3 and the same tags as the output cache. Budget: at most 8 SQL statements per uncached page, no statement inside a loop.

### 3.3 Output caching

Policies are named constants in `Seo/OutputCachePolicyNames.cs`, configured from `Caching:Policies:<Name>`, and applied with `[OutputCache(PolicyName = …)]`. The output cache is in-memory, size limit `Caching:OutputCacheSizeLimitMegabytes` (64, because the suite has 1 GB of memory shared with the CS Arbitrage application, HOST-1), maximum body 1 MB.

| Policy | Pages | Output-cache duration | `Cache-Control` | Tags |
|---|---|---|---|---|
| `Home` | `/` | 60 | `public, max-age=60, s-maxage=60` | `home`, `prices:all` |
| `GameHub` | game hub | 120 | `…s-maxage=120` | `game:{gameIdentifier}`, `prices:{gameIdentifier}` |
| `ItemList` | lists, movers | 300 | `…s-maxage=300` | `prices:{gameIdentifier}`, `catalogue:{gameIdentifier}` |
| `ItemPage` | item, variant, case, collection | 600 | `public, max-age=60, s-maxage=300, stale-while-revalidate=86400` | `item:{itemIdentifier}`, `prices:{gameIdentifier}` |
| `Marketplace` | marketplace pages | 600 | `…s-maxage=600` | `marketplace:{marketplaceIdentifier}` |
| `Index` | index pages | 300 | `…s-maxage=300` | `index:{indexIdentifier}` |
| `Tool` | calculators, varies by query | 300 | `…s-maxage=300` | `prices:{gameIdentifier}` |
| `Editorial` | learn, glossary, methodology, statistics, company, legal, updates | 3600 | `…s-maxage=3600` | `content` |
| `Sitemap` | sitemaps, `robots.txt` | 3600 | `…s-maxage=3600` | `sitemap` |
| `ShareCard` | `/images/share-cards/…` (section 3.9) | 86400 | `public, max-age=86400, s-maxage=86400` | `item:{itemIdentifier}` or `index:{indexIdentifier}`; never evicted by price changes |
| none | `/account/`, `/owner/`, `/search/`, `/health`, `/jobs/run`, `/go/`, `/share/` | not cached | `private, no-store` | |

A 404 is sent with `public, s-maxage=60`; a 5xx with `no-store`. Responses carry `ETag` (hash of body) and answer conditional requests with 304. Maintenance returns 503 with `Retry-After`.

The output cache in the process is the only server cache at launch (HOST-2). The `Cache-Control` values above are still sent exactly as listed: `max-age` lets browsers reuse a page, and `s-maxage` and `stale-while-revalidate` cost nothing today and make the content delivery network of section 13 a configuration change. Because the output cache lives in the process, it is empty after every publish, every recycle and every idle stop of the application; the first request per page re-renders.

### 3.4 Invalidation

- Producers (jobs) insert rows into `cache_invalidation_events` (`tag`, `purges_edge`).
- `ReferencePriceJob` writes one `item:{itemIdentifier}` row per changed item when at most `Caching:MaximumItemTagsPerRun` (500) items changed, otherwise one `prices:{gameIdentifier}` row.
- `CacheInvalidationListener` (`Data/Composition/CacheInvalidation/`) is not a hosted service and has no timer. Jobs and pages share one process (MIN-2), so it implements the job runner's step-completed hook (`IJobStepCompletedHandler`, section 4.1): at the end of every job step, and at the end of every `/jobs/run` call, it reads events with an identifier above the last one it saw and calls `IOutputCacheStore.EvictByTagAsync` and `HybridCache.RemoveByTagAsync` once per distinct tag. The last seen identifier is kept in memory; after a start or a recycle it begins at the newest identifier, because the caches are empty then anyway. The table is kept, rather than evicting directly, so that producers stay independent of the cache and the same events can drive an edge purge later.
- Structural events (new item or case released, index daily close, index-state change, content import, marketplace display switch) still set `purges_edge = 1`. Nothing reads that column at launch; it exists for the edge purge of the content delivery network upgrade (section 13). Removed: `CacheInvalidationJob` and the purge on deploy, which existed only for Cloudflare.

### 3.5 Cache headers without a content delivery network

Removed at launch: the Cloudflare cache rules, the `Cache-Tag` header and the origin lock (HOST-2, MIN-6). The upgrade is in section 13.

What stays, because it keeps that upgrade a configuration change: public responses never contain `Set-Cookie` (an integration test asserts this for every public route), public HTML is identical for every visitor (section 3.6), and the headers of section 3.3 are sent on every response.

### 3.6 Signed-in state on cached pages

Public HTML is identical for every visitor. The session cookie is `__Secure-virtualeconomyindex-session` with `Path=/account`, `HttpOnly`, `Secure`, `SameSite=Lax`, so it is never sent with public page requests. `wwwroot/scripts/account-state.js` calls `GET /account/state.json` (`private, no-store`) which returns `{ isSignedIn, displayName, planName, showAdvertising, watchedItemIdentifiers, watchedVariantIdentifiers, watchedIndexIdentifiers, antiForgeryToken }`. The script swaps the header sign-in link and marks watched items, variants and indexes.

**Advertising for subscribers (MON-7).** The server renders a slot only when it is enabled in configuration for the page type; a disabled slot takes no space, and an enabled slot always reserves its fixed height and shows a house promotion when no network fills it. Subscribers are handled on the client without a layout shift:

1. At sign-in, and on every `/account/state.json` response (so a plan change reaches the browser within one page view), the server sets the readable marker cookie `advertising-free=1` (name from `Advertising:MarkerCookieName`; `Path=/`, `Secure`, `SameSite=Lax`, not `HttpOnly`, 30 days) when the entitlement `ShowAdvertising` is false (Plus, Pro and the metered plans), and deletes it otherwise and at sign-out. Both responses are `private, no-store`; public responses still never carry `Set-Cookie`.
2. The inline head script (the same script that applies the theme, design system section 9.5; the only inline script) reads the cookie and sets the attribute `data-advertising-free` on the root element before first paint.
3. One CSS rule, `:root[data-advertising-free] .advertising-slot { display: none }`, hides every slot, so nothing is reserved and nothing shifts. The advertising loader script checks the same attribute and never loads the network script.

The cookie grants nothing: it only hides advertising, and the server never reads it. A visitor who sets it by hand sees no advertising, which is accepted. Entitlement-gated data (history beyond a year, CSV export) is served only from `/account/data/…` endpoints that check entitlements on the server (MON-1, MON-2).

### 3.7 Currency, localisation, errors

- **Currency (URL-3).** HTML and structured data are in United States dollars: `<data class="price" value="12.34">$12.34</data>`. `currency.js` reads the client-set cookie `display-currency` (ISO 4217 code, one year; the theme uses the client-set cookies `theme` and `change-palette` in the same way, `docs/09-interface-design-system.md` section 9.5), fetches `/data/exchange-rates.json` (public, 3600 seconds) and rewrites the text of `.price` elements. The server never reads this cookie.
- **Localisation (TECH-12).** `AddLocalization(ResourcesPath = "Resources")`; one `.resx` per page or component at the mirrored path (`Resources/Pages/Items/Item.resx`); no literal interface text in `.cshtml`. Supported cultures: `en`. Numbers and dates are formatted with `en-US`. `Resources/Shared.resx` is owned by the design-system workstream; page tasks do not edit it.
- **Errors.** `UseStatusCodePagesWithReExecute("/errors/{0}/")` and `UseExceptionHandler("/errors/500/")`. Error pages are `noindex`, keep the status code, and offer search and hub links.

### 3.8 Rate limiting, security, health

IIS receives the request and hands it to the application inside the same process (in-process hosting, HOST-1), so `HttpContext.Connection.RemoteIpAddress` and `Request.IsHttps` come from IIS directly. `ForwardedHeadersMiddleware` stays registered as a safeguard and trusts `X-Forwarded-For` and `X-Forwarded-Proto` only from the loopback address (`127.0.0.1` and `::1`) with a forward limit of 1, so `HttpContext.Connection.RemoteIpAddress` is the visitor's address and `Request.IsHttps` is true for HTTPS requests. Verify on the first publish that the address seen is the visitor's own and not a simply.com front server; if simply.com puts another proxy in front of IIS, its address range is added to `ForwardedHeaders:KnownNetworks` and the completion note says so.

| Limiter (`RateLimiting:<Name>`) | Scope | Default |
|---|---|---|
| `Pages` | per address, all page requests | 120 per minute |
| `Search` | per address | 120 per minute |
| `SignIn` | per address, sign-in starts, owner-key attempts on `/owner/status/`, and every call of `/jobs/run` (section 4.1) | 10 per 15 minutes |
| `MagicLink` | per email address | 3 per hour |
| `AccountWrite` | per user, POST under `/account/` | 60 per minute |
| `InventoryLookup` | per address, profiles submitted to the inventory value tool | 5 per hour |
| `NewsletterSignUp` | per address | 5 per hour |
| `ShareCard` | per address, share-card images not served from cache | 30 per minute |

Rejections return 429 with `Retry-After`.

Security headers on every response: `Strict-Transport-Security: max-age=31536000; includeSubDomains`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: geolocation=(), camera=(), microphone=()`, and this content security policy (no inline style; no nonces because HTML is cached; the one inline head script of section 3.6 is static, so it is allowed by its SHA-256 hash, which the build computes and writes into the policy):

```
default-src 'self'; script-src 'self' 'sha256-<hash of the inline head script>';
style-src 'self'; img-src 'self' data: <Security:ImageSources>; font-src 'self';
connect-src 'self'; frame-ancestors 'none';
base-uri 'self'; form-action 'self'
```

Additional sources for advertising and consent come from `Security:ContentSecurityPolicy:Additional*Sources` and are added only when an advertising network is switched on, and only on pages that can show advertising; every other page keeps the policy above. Google supports AdSense only with a nonce, which cached HTML cannot carry, or with a more permissive policy ([help page](https://support.google.com/adsense/answer/16283098), read 2026-12-23), so these sources are wide.

Anti-forgery: every POST under `/account/` validates the anti-forgery token (form field, or header `RequestVerificationToken` taken from `state.json`). `/webhooks/…` is exempt and validates a provider signature instead.

Health (HOST-7): `GET /health` answers 200 with `Healthy` when the process is up, the database answers within 2 seconds and migrations are applied, otherwise 503. It is exempt from the trailing-slash rule (like `/robots.txt` and `/sitemap.xml`), is not rate limited, and is called by the publish workflow after every upload (section 9.4). The healthy answer also says, from memory, when the process started, when `/jobs/run` was last called, when a call last found the lock held, when the last step ended and which step runs now; stopped jobs do not make it 503.

### 3.9 Share cards and the rasteriser

The share card is a PNG of 1200 by 630 pixels, always in the dark theme, with the layout of `docs/09-interface-design-system.md` section 4.11. It is the `og:image` of item, case and index pages and the image of the public inventory value card.

**Rasteriser.** The server builds the card as an SVG document from the template in `Web/Components/ShareCard/` and turns it into a PNG with **`Svg.Skia`** (MIT licence), which draws SVG with **`SkiaSharp`**; the Windows native library (`win-x86`) ships in the `SkiaSharp` package itself, and `SkiaSharp.NativeAssets.Linux.NoDependencies` provides the Linux library that tests in continuous integration need. Verify, in the task that adds the packages (`packages: yes`): the package versions that run on `net10.0` in a self-contained `win-x86` publish on the simply.com host (32-bit process); that the card's text renders with the bundled fonts (weight 600, tabular figures); and render time and memory against the budget below. No headless browser is used, and no system fonts: the two font files of the design system are loaded from `ShareCards:FontDirectory` into a private font collection at start.

The contract lives in `VirtualEconomyIndex.Data/Imaging/` because pages (Web) and jobs (Worker) both draw images and Data is the one project both reference that may carry packages:

```csharp
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);
}
```

The distribution jobs use the same service for the chart images of automated posts (1200 by 675, and 1080 by 1920 for the weekly recap; growth playbook section 5.1) and write them to the folder `Storage:GeneratedImagesDirectory` in the web space (section 9.2), which the site serves under `/images/posts/`.

| Route | Returns |
|---|---|
| `GET /images/share-cards/{gameSlug}/items/{itemSlug}.png` | card of an item (reference price of the default variant) |
| `GET /images/share-cards/{gameSlug}/items/{itemSlug}/{variantSlug}.png` | card of one variant |
| `GET /images/share-cards/{gameSlug}/cases/{containerSlug}.png` | card of a case |
| `GET /images/share-cards/indexes/{indexSlug}.png` | card of an index, value with two decimals |
| `GET /share/{shareToken}/card.png` | inventory value card from `portfolios.share_card_snapshot`; 404 when `is_share_enabled` is 0; `no-store` |

Rules: the three public card routes use the output-cache policy `ShareCard` (86400 seconds, the "cached for 24 hours" of the search playbook section 3.7); a card is rendered at most once a day per page and is not evicted by price changes. They return 404 for a `Hidden` page. At most `ShareCards:MaximumConcurrentRenders` (2) renders run at once; further requests wait up to 5 seconds and then receive the static card. Budget per render: 150 ms and 40 MB. Cards carry no item art (data sources document section 2.2). While `Features:ShareCards` is false, `PageMetadata` points `og:image` at the static `/images/social-default.png` and the card routes return 404.

`/share/{shareToken}/` is a Razor Page with the card image, the figures as text and a "Value your own inventory" button. It is `noindex, nofollow`, never cached, and returns 404 the moment the owner revokes the card or deletes the account.

## 4. Worker

### 4.1 Job runner rules

Shared IIS hosting cannot keep a process running: IIS stops an idle application and recycles it at times it chooses (TECH-4). Jobs therefore never run on timers. Each job does a bounded step when the simply.com URL cron calls `/jobs/run`, and saves where it stopped. There is no `BackgroundService`, no `PeriodicTimer`, no Hangfire and no Quartz, and no separate worker process.

**Parts** (all in `Worker/Scheduling/` unless named otherwise):

| Part | What it does |
|---|---|
| `IBackgroundJob` (section 2.3) | One bounded step: `RunStepAsync(JobStepContext, CancellationToken)` returns `JobStepResult` |
| `JobScheduleReader` | Reads `Jobs:<Name>` and decides whether a job is due |
| `JobRunner` | Runs due jobs step by step inside one call until the budget is used |
| `JobRunEndpoint` | Maps `GET /jobs/run` (an `IEndpointModule` of the Worker project) |
| `IJobRunRecorder` | Writes one `job_runs` row per step |
| `IJobStateStore` | Reads and writes the `job_state` row of each job |
| `IJobStepCompletedHandler` (`Data/Composition/Jobs/`) | A hook every module may implement; the runner calls each one after every step. The cache invalidation listener is one (section 3.4) |
| `RunJobHostCommand` | `--run-job <Name>` for local use (section 9.1) |

**Tables.** `job_runs` (one row per step: job name, start, end, status `Running`, `Succeeded`, `Failed` or `Skipped`, counts, summary, error text; data model section 2.6) and `job_state` (one row per job name, the progress that survives a recycle):

| Column of `job_state` | Type | Meaning |
|---|---|---|
| `job_name` | `VARCHAR(100)`, primary key | `Jobs:<Name>`; the reserved name `JobRunEndpoint` holds the last call of `/jobs/run` |
| `saved_state` | `TEXT` null | The `SavedState` of the last successful step; null when no run is in progress |
| `has_pending_work` | `TINYINT(1)` | 1 when the last successful step returned `IsComplete = false` |
| `current_run_started_at_utc` | `DATETIME(6)` null | Start of the first step of the unfinished run |
| `last_completed_run_started_at_utc`, `last_completed_at_utc` | `DATETIME(6)` null | The last run that completed: when its first step started and when its last step ended |
| `last_step_started_at_utc`, `last_step_finished_at_utc` | `DATETIME(6)` null | The last step, whatever its result |
| `remaining_count` | `INT` null | The backlog the job reported in its last step |
| `consecutive_failure_count` | `INT` | Reset to 0 by a successful step |
| `last_summary` | `VARCHAR(1000)` null | Summary of the last step, or of the last call for `JobRunEndpoint` |
| `created_at_utc`, `updated_at_utc` | `DATETIME(6)` | When the runner first saw the job; last change |

The job runner reads and writes both tables with parameterised SQL through `MySqlDataSource`; they have no entity class in the runner. The migration that creates them belongs to workstream DAT; `job_state` is not yet in `docs/07-data-model.md` and is added there with the columns above.

**One call of `GET /jobs/run?key=<Owner:Key>`.** The simply.com URL cron makes a plain GET request every `Jobs:CallIntervalSeconds` (300; verify the shortest interval the control panel allows and set this key to it).

1. **Key.** The `key` query parameter is compared with `Owner:Key` in constant time (`CryptographicOperations.FixedTimeEquals` on the SHA-256 hashes of both values). With no key configured, or a wrong key, the answer is 404. The endpoint carries the `SignIn` rate limit policy (section 3.8; 10 calls in 15 minutes per address), which leaves room for the URL cron's 3 calls and stops key guessing; it is exempt from the `Pages` limiter. The response is `text/plain`, `Cache-Control: no-store`, `X-Robots-Tag: noindex`; `/jobs/run` is disallowed in `robots.txt`, never output-cached and not counted by the page-view counter. The key travels in the query string because the URL cron cannot send headers, so it appears in the IIS logs of the suite, which only the owner can read; this is accepted.
2. **Switch.** When `Jobs:Enabled` is false the answer is 503 with the text `jobs are switched off`, and nothing runs.
3. **Lock.** The runner opens one dedicated connection and takes `GET_LOCK('<database>:jobs:run', 0)` on it. If another call holds the lock, the answer is 200 with the text `another call is running` and nothing runs. MySQL releases a named lock when its connection closes, so a recycle or a crash in the middle of a call frees the lock without help.
4. **Abandoned steps.** Every `job_runs` row still in `Running` that started more than `Jobs:StepBudgetSeconds` plus `Jobs:AbandonedStepGraceSeconds` (120) ago is set to `Failed` with the error text `abandoned: the process stopped during the step`, and that job's `consecutive_failure_count` goes up by one. Only the lock holder does this, so it never touches a step that is still running.
5. **Due jobs.** A job is due when `Jobs:<Name>:Enabled` is true and one of these holds:
   - `has_pending_work` is 1 (an unfinished run continues);
   - an interval job (`IntervalSeconds`) has no completed run, or `last_completed_run_started_at_utc` plus the interval is at or before now; missed intervals are never replayed, and an interval shorter than the call interval means "at every call";
   - a daily job (`DailyAtUtc`, with `DaysOfWeek` or `DayOfMonth` when set) has a scheduled time at or before now that is later than its `last_completed_run_started_at_utc` (or, when it has never completed, later than `job_state.created_at_utc`, so a new daily job waits for its first time; `RunAtStartup` true makes a job that has never completed due at once).

   A failed step leaves `saved_state` unchanged, so the job is due again at the next call; it is not retried in the same call. Due jobs are ordered by their place (`Jobs:FirstJobs` in that order, all others, `Jobs:LastJobs`), then those whose last step did not fail within `Jobs:FailedJobStepsBackSeconds`, then by the time they became due, oldest first, then by name; when last jobs waited longer than `Jobs:LastJobMaximumWaitSeconds`, the one that waited longest goes before all. A job that has more to do in the same call goes behind the others of its place, and a first job then behind the jobs that are neither first nor last.
6. **Steps until the budget is used.** The call budget is `Jobs:StepBudgetSeconds` (240). While a due job remains and at least `Jobs:MinimumStepSeconds` (10) of the budget is left, the runner: inserts a `Running` row into `job_runs`; resolves the job in a new dependency-injection scope; sets `DeadlineUtc` to the earliest of the end of the budget, now plus `Jobs:<Name>:TimeoutSeconds` and now plus `Jobs:StepSeconds` (45); calls `RunStepAsync` with a token that is cancelled 5 seconds after the timeout or the end of the budget, or when the application stops, and leaves a step behind that has not ended 10 seconds later, so that the call ends and frees the lock (the job starts no new step while the old one still runs). A job with a `TimeoutSeconds` of its own, or whose last step failed, starts only when at least that time, at most `Jobs:StepSeconds`, is left; then records the result:
   - success: the `job_runs` row becomes `Succeeded` with the counts and summary; `job_state` gets the new `saved_state`, `has_pending_work`, `remaining_count` and step times, and, when `IsComplete` is true, the completed-run times, with `saved_state` cleared. A job that returned `IsComplete = false` goes to the back of the queue, so a long backfill uses spare budget without starving other jobs;
   - exception or cancellation: the row becomes `Failed` with the error text; `job_state.consecutive_failure_count` goes up by one; `saved_state` stays as it was. The runner logs `Error`, and `Critical` from the third failure in a row. A failing job never stops the call or the process.

   After every step, successful or not, and once more at the end of every call even when no step ran (so events written by page handlers or by `--run-job` in another process are picked up too), the runner calls every registered `IJobStepCompletedHandler`; a handler failure is logged at `Warning` and ignored.
7. **Answer.** The runner writes the `JobRunEndpoint` row of `job_state` (time of the call, duration, summary), releases the lock and answers 200 with one line per step (`<JobName> <status> processed=<n> failed=<n> remaining=<n> milliseconds=<n>`) and a last line with the budget used and the number of jobs still due.

`GET /jobs/run?key=<Owner:Key>&job=<Name>` runs only the named job, due or not, under the same lock and budget. It is the owner's way to rerun a job in production, for example a failed daily close (section 4.2), from a browser.

**Budget and timeouts.** 240 seconds use most of the 300 seconds between two calls and leave a minute of quiet for the last step to finish. The URL cron may stop waiting earlier; the call does not use the request's cancellation token, so it still finishes its steps in the process. A long backfill sets `Jobs:<Name>:TimeoutSeconds` to 45, so it goes to the back of the queue after each step and never holds the whole call. If `/owner/status/` shows abandoned steps, or page response times rise while jobs run, lower the budget in configuration.

**Recycles and idle stops.** IIS may stop the process at any moment, including in the middle of a step. Then: the step's work is lost or half written; the lock is freed with its connection; the `job_runs` row is marked abandoned at the next call (step 4); `job_state` still holds the state from before the step, so the next call repeats the step. Two rules make this safe:

- **Every write is idempotent.** Rows are written with natural keys and `INSERT ... ON DUPLICATE KEY UPDATE` or `INSERT IGNORE`, deletes are by key or age, and a step that is repeated with the same saved state leaves the same rows. A job's state is saved by the runner only after the step returns, so a step must never depend on the runner having saved anything it did not return.
- **Outside effects are claimed in the database.** A job that sends something (notifications, IndexNow, distribution posts) claims the row first and marks it sent right after the send, each in its own short transaction. A crash between the send and the mark can cause one duplicate send; this is accepted, and receivers that support it get a deduplication key.

**Chunked backfills.** Work that does not fit in one step (a first catalogue import, a history backfill, the retention delete, the link graph crawl, the sitemap assignment) is cut into batches. The job walks its rows in key order, keeps the last processed key (or page number, or file position) in `SavedState`, checks `DeadlineUtc` between batches, and returns `Continue` when time is short. A batch must finish in a few seconds: no single statement may approach `Database:CommandTimeoutSeconds`, and inserts are at most 1,000 rows (TECH-3). A job whose result must appear all at once (for example the link graph) writes its partial results under the run's identifier during the run and makes them visible in its final step in one short transaction. Memory is small too: the suite has 1 GB shared with the CS Arbitrage application, so a step streams rows instead of loading whole tables.

**Other rules.**

- `Jobs:Enabled` (bool; `true` in production, `false` in `appsettings.Development.json`) is the master switch of `/jobs/run`; `--run-job <Name>` works whatever its value. `Jobs:<Name>:Enabled` switches one job.
- Schedule per job from `Jobs:<Name>`: `Enabled`, `IntervalSeconds` or `DailyAtUtc` (`HH:mm`), `TimeoutSeconds` (the longest one step may take; default 600, always cut to the call budget), `RunAtStartup`. A job with `DailyAtUtc` may also set `DaysOfWeek` (list of day names; weekly jobs) or `DayOfMonth` (1 to 28; monthly jobs); without them it runs every day. `StartupDelaySeconds` is still accepted because existing fragments carry it, and is ignored: there is no long-running process whose start a job could wait for.
- A job runs in one place only: one call at a time holds the `jobs:run` lock, and `--run-job` takes the same lock.
- Every step logs at start (name, run identifier) and at end (duration, processed, failed, remaining), plus the job-specific counts of section 4.2. Warnings and errors reach the `application_log` table (section 9.7).
- The rate at which work happens is the call interval: prices refresh every 5 to 15 minutes, and a job whose interval is shorter than 300 seconds runs once per call (TECH-4).

### 4.2 Jobs

Every schedule below is the earliest time a job becomes due; it runs at the first `/jobs/run` call after that, in as many steps as it needs (section 4.1). "Retry next tick" means "the step is repeated at the next call".

| Job (`Jobs:<Name>`) | Default schedule | Reads → writes | Idempotency rule | On failure; must log |
|---|---|---|---|---|
| `CatalogueImportJob` | 21600 (every 6 hours, data sources document section 2.1); also at the first call when `items` is empty (a first import is cut into steps, section 4.1) | catalogue source files → `items`, `item_variants`, `containers`, `collections`, `rarities`, `slugs` | Upsert by `(game, source_key)`; never deletes; never changes a slug | Keep previous catalogue; abort if the source has over 2 percent fewer entries. Logs added, changed, unchanged |
| `ConnectorPollingJob:<ConnectorName>` | `Connectors:<ConnectorName>:PollingIntervalSeconds` | connector → `price_observations`, `marketplace_listing_summaries`, `connector_health` | Write on change; primary key `(variant, marketplace, observed_at_utc)` with duplicates ignored. A snapshot prepared in steps (DATA-9, section 5.2) is applied only in the step that finds it complete | Nothing written for a failed poll; health row updated. Logs fetched, matched, unmatched, changed, HTTP status counts, and for a snapshot in preparation the connector's progress summary |
| `ExchangeRateImportJob` | daily 15:30 (16:30 Central European Time, after the bank publishes; data sources document section 2.11); at first start with an empty table it loads the 90-day file. `Enabled: false` until the currency selector ships (DATA-7); prices are stored and shown in dollars until then | European Central Bank daily file → `exchange_rates` (DATA-7) | Upsert by `(currency, rate_date)` | Keep last rates; error when newest rate is older than 4 days. Logs rate date |
| `ExchangeRateSecondImportJob` | daily 17:30 (18:30 Central European Time; the second fetch of data sources document section 2.11, for days when the bank publishes late); switched on together with `ExchangeRateImportJob` | same file → `exchange_rates`; the same class as `ExchangeRateImportJob`, registered a second time under this name | Upsert by `(currency, rate_date)`; a no-operation when the first fetch already stored the day's rates | Same. Logs rate date and whether anything changed |
| `HourlyRollupJob` | 600 | `price_observations` → `price_rollups_hourly`, `reference_price_hourly` | Recompute every hour bucket from the previous success minus 1 hour; `INSERT … ON DUPLICATE KEY UPDATE` | Retry next tick. Logs buckets, rows |
| `PriceDayRecoveryJob` | once | `price_observations` → `reference_price_hourly`, `reference_price_daily` | Gives the days of `PriceDayRecovery:FirstDay` to `LastDay`, at most to yesterday, on which `HourlyRollupJob` was cut off, their own closes; `INSERT IGNORE` at the last hour of the day, then the daily rollup of that day | Retry next tick; after its first success it does nothing. |
| `DailyRollupJob` | 3600 | hourly rollups → `price_rollups_daily`, `reference_price_daily` | Recompute the current and previous day, range by range of variants; a step stops between two ranges | Same |
| `ReferencePriceJob` | 300 | `marketplace_listing_summaries` changed since last success → `reference_prices`, `cache_invalidation_events` | Deterministic from summaries; upsert by variant | Retry next tick. Logs variants recomputed, changed |
| `ContainerValuationJob` | 900 | `reference_prices`, container contents → `container_valuation_daily` | Upsert by `(container, date)` | Retry. Logs containers valued, skipped for missing prices |
| `IndexCalculationJob` | 3600 (hourly, PROD-3; `GameUpdates:EventMode:IndexIntervalSeconds`, 900, while an event mode window is open) | `reference_prices`, `index_constituents` → `index_values` (granularity `Hourly`, the indicative value), `indexes.current_value`, both rounded to two decimals | Upsert by `(index, granularity, period_start_utc)` with hourly buckets; a run inside the same hour overwrites that hour's row | Retry; value is not published when under 90 percent of weight has a fresh price. Logs value, coverage |
| `IndexDailyCloseJob` | daily 00:10 (at the first call after 00:10) | as above → `index_values` (daily; the close of the day that ended at 00:00, from the last valid price of each constituent before 00:00, to two decimals; PROD-3), rebalances `index_constituents` on `RebalanceDayOfMonth`. The close is stored with `is_final = 1` when the quality gate `Distribution:QualityGate:*` passes, otherwise as provisional. A larger move becomes final by itself when the closes of the next `ConfirmingCloses` days stay at the new level with full coverage and enough live marketplaces (ING-073) | Upsert by date; rebalance keyed by effective date | `Critical`; the owner reruns it with `/jobs/run?key=…&job=IndexDailyCloseJob` (section 4.1). Logs close, change, gate result |
| `MoversJob` | 3600 (product specification section 3.9) | `reference_prices`, `reference_price_daily` → `movers_snapshots` | Replace the snapshot per `(game, window, direction)` in one transaction; a step takes as many games as fit in its time | Keep previous snapshot |
| `MarketCapitalisationJob` | 3600; the first run after 00:00 also writes the daily close | `reference_prices`, summaries → `market_capitalisation_snapshots` | Upsert by `(scope, snapshot_at_utc)` | Retry |
| `IndexStateEvaluationJob` | daily 05:00 | catalogue, summaries, history → `page_index_states` (including `data_quality_failed_since_date`), `release_cohorts`. Fills an open cohort in `release_priority` order (from `DemandScoreJob`), admits release-day pages of a `game_updates` row up to `IndexationGate:MaximumReleaseDayPages`, leaves a page `NoIndex` while its `inbound_link_count` is below `LinkGraph:MinimumInboundLinks` or `pruned_at_utc` is set, and opens the next cohort only when the newest `indexation_checks` rows say `OpenNextCohort` | State is a pure function of data, rules and cohort state; a released page is never reverted to `Hidden` | Keep states. Logs counts per state and type, cohort fill |
| `SearchConsoleInspectionJob` | daily 06:00 | Search Console URL Inspection API → `page_index_states.search_engine_*`, `release_cohorts.indexed_share` | Upsert by page | Skip the day. Verify quota (believed 2,000 per day). Logs inspected, indexed share |
| `SitemapAssignmentJob` | every 30 minutes | `page_index_states` → `sitemap_file_name`, `content_changed_at_utc` | A page keeps its file once assigned; a file holds at most 10,000 (SEO-5) | Keep assignment |
| `IndexNowSubmissionJob` | 900 | pages with `content_changed_at_utc` after `index_now_submitted_at_utc`, at most once per page per day → IndexNow | Marks submitted only after HTTP 200 or 202 | Retry next tick. Logs submitted count |
| `SearchDocumentRefreshJob` | daily 04:30 | catalogue, content → `search_documents` | Upsert by `(document_type, entity_identifier)` | Keep previous |
| `ContentMetadataImportJob` | at the first call, then 3600 | `Content:Directory` (the published `content/` folder in the web space) `**/*.md` front matter → `content_pages` | Upsert by path; hash comparison | Keep previous. Logs files read, changed, invalid |
| `AlertEvaluationJob` | 300 | `alerts`, `reference_prices`, summaries → `alert_events`, `notification_outbox` | Unique `(alert, trigger_bucket_utc)`; outbox deduplication key | Retry. Logs alerts evaluated, triggered |
| `NotificationDispatchJob` | 15, so in practice every call (section 4.1) | `notification_outbox` → senders | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a row is sent at most once per attempt | Backoff 60, 300, 1800, 7200 seconds; `Failed` after 5 attempts |
| `PortfolioValuationJob` | daily 00:30 | `portfolio_holdings`, `reference_price_daily` → `portfolio_valuation_daily` | Upsert by `(portfolio, date)` | Retry next day covers gaps of up to 7 days |
| `MarketplaceConfigurationSyncJob` | at the first call, then 60 (every call) | `Connectors:*`, `Marketplaces:*` → `marketplaces` rows (created when absent; switches updated); `Indexes:Definitions` → `indexes` rows | Upsert by `connector_name` and `configuration_key` | Configuration errors stop the application at start through options validation; a failed step is retried at the next call |
| `DataRetentionJob` | daily 03:30 | deletes expired rows per `Retention:*`: the price tables of DATA-2 (`price_observations` older than `Retention:RawObservationDays`, 14; `price_rollups_hourly` and `reference_price_hourly` older than `Retention:HourlyRollupDays`, 90; data model section 3), and expired `job_runs`, `alert_events`, `affiliate_clicks`, `notification_outbox`, `billing_webhook_events`, `cache_invalidation_events`, `inventory_imports`, unconfirmed and long-unsubscribed `newsletter_subscriptions`, old `account_deletions`, `notification_throttle_counters` and `export_usage_counters`, and `application_log` rows older than `Retention:ApplicationLogDays` (14, HOST-7) | Deletes by age through the time index, in batches of `Retention:DeleteBatchSize` (10,000) rows, each batch its own short transaction; stops at the step deadline and continues at the next call with the current table in its saved state | Retry next day; a run stopped half-way leaves only fewer old rows. Logs rows deleted per table |
| `DemandScoreJob` | every 6 hours (a new game's pages cannot enter a cohort before their first score) | `price_rollups_daily`, `marketplace_listing_summaries`, `reference_price_daily`, `items.released_on` → `page_index_states.demand_score`, `demand_score_calculated_at_utc`, `release_priority` | Pure function of the data and `DemandScore:Weights:*`; upsert by page | Keep previous scores. Logs pages scored, pages without volume data, the score at the 50th and 90th percentile |
| `LinkGraphJob` | daily 01:30 | requests every `Indexable` and `NoIndex` page of `page_index_states` and every sitemap URL from `LinkGraph:BaseAddress` (default `https://virtualeconomyindex.com`, the public address, because the application's own Kestrel listener accepts only requests forwarded by the ASP.NET Core Module; at most `LinkGraph:RequestsPerSecond`), parses the anchors → `internal_links` (replaced), `page_index_states.inbound_link_count`, `click_depth`, `links_checked_at_utc`, one `link_graph_reports` row. The crawl takes many steps: the position in the page list is the saved state and the links found are kept under the run's identifier | The final step replaces the graph in one transaction; upsert of the report by `report_date` | Keep the previous graph and write no report when more than 1 percent of requests fail. Logs pages crawled, links found, each orphan-report count; `Warning` when any count is not zero |
| `IndexationWeeklyCheckJob` | daily 07:00 with `DaysOfWeek` Monday (after `SearchConsoleInspectionJob`) | `page_index_states.search_engine_*`, a spot check of `IndexationGate:SpotCheckPageCount` (200) pages through the URL Inspection API, page impressions and clicks from the Search Console Search Analytics API, `crawler_hits_daily`, `link_graph_reports` → one `indexation_checks` row per open or closed cohort, `page_index_states.search_impressions_*`, `search_clicks_last_180_days`, `release_cohorts.indexed_share`. Verify that both interfaces and their quotas cover this; the Page indexing report itself has no interface, so its two "not indexed" shares are derived from inspection results and can be corrected by hand (`source_name = ManualEntry`) | Upsert by `(cohort, check_date)`; never overwrites a `ManualEntry` row or a hand-entered column | Skip the week; `Warning`. Logs the measurements and the decision per cohort. The job never opens a cohort itself: `IndexStateEvaluationJob` opens the next cohort when the newest row says `OpenNextCohort` and `IndexationGate:Paused` is false |
| `PagePruningJob` | daily 04:30 with `DayOfMonth` 1 | `page_index_states` (`data_quality_failed_since_date`, `released_at_utc`, `search_engine_*`, `search_impressions_*`, `search_clicks_last_180_days`) → `pruned_at_utc`, `prune_reason`, `state = NoIndex`, `content_changed_at_utc`; one `cache_invalidation_events` row per page with `purges_edge = 1` (the sitemap and IndexNow jobs then pick the page up) | The three rules of the search playbook section 2.7 with thresholds from `Pruning:*`; a page already pruned is skipped; hubs (`ItemList`, `Collection`, `Index`, `Marketplace`) are exempt from the two traffic rules | Prune nothing. Stops without pruning and logs `Critical` when more than `Pruning:MaximumPagesPerRun` (500) pages qualify. Logs pages pruned per reason |
| `GameUpdateMonitorJob` | 300 | the public Steam news feed of each game in `GameUpdates:Sources:<GameSlug>:NewsFeedUrl` (through a rate-limited client of the Ingestion project) and the newest hourly `index_values` → `game_updates` (new official posts), event mode start and end, one `notification_outbox` row to the owner per new update or index move | Upsert by `(game, source_name, source_key)`; event mode starts once per update, or once per index move above `GameUpdates:EventMode:IndexMovePercent` (4) within `WindowHours` (6), and ends after `DurationHours` (24) | Retry next tick; error after 12 consecutive failures. Logs posts seen, new updates, event mode changes |
| `SubscriptionReconciliationJob` | daily 01:45 | every `subscriptions` row not `Expired` → `IBillingProvider.GetSubscriptionAsync` → `subscriptions`, `entitlements` (monetisation plan section 7.2). Skipped while `Features:Billing` is false | Writes the provider's state only when it is newer than `updated_at_utc`; the same transaction as the webhook handler uses | Retry next day; rows that could not be fetched are left untouched. Each difference found is logged at `Warning`. Logs checked, corrected, failed |
| `InactiveAccountDeletionJob` | daily 04:00 | `users.last_signed_in_at_utc` older than `Accounts:InactiveAfterMonths` (24) minus `Accounts:InactivityWarningDays` (30) and no active subscription → warning email through `notification_outbox`, `users.inactivity_warning_sent_at_utc`; 30 days after the warning without a sign-in → the same deletion as `/account/delete/`, with an `account_deletions` row of reason `Inactivity` (data sources document section 8.1) | Outbox deduplication key `inactivity-warning:<user>:<date of the warning>`; deletion is one transaction per user; a sign-in clears the warning | Retry next day. Never deletes a user without a sent warning that is at least 30 days old. Logs warned, deleted, skipped for subscription |
| `InventoryImportJob` | 5, so in practice every call (section 4.1) | `inventory_imports` rows in `Queued` → the public Steam inventory endpoint (Ingestion project; `Inventory:*` limits; DATA-4: no logged-in endpoints) → the row's result and status; for a linked portfolio also `portfolio_holdings`. Skipped while `Features:InventoryValue` is false | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a finished row is never fetched again | Status `SourceUnavailable` after 3 attempts; the previous good import stays in use. Logs fetched, private, failed |
| `PortfolioInventoryRefreshJob` | daily 03:00 | `portfolios` with a `steam_identifier` → one `Queued` `inventory_imports` row each | At most one queued row per portfolio per day | Retry next day |

Removed jobs:

- `PartitionMaintenanceJob`: there is no table partitioning at launch (TECH-3). Retention of the price tables is a nightly batched delete in `DataRetentionJob`. Upgrade: section 13.
- `BackupSupervisionJob`: backups are made by simply.com (HOST-6, section 9.6); the application has nothing to supervise.
- `CacheInvalidationJob`: it only purged Cloudflare (section 3.4). Upgrade: section 13.
- `CrawlerLogAnalysisJob`: it was to read the suite's IIS access log files, which the application cannot read: simply.com shows and offers them for download only in its control panel, never in the web space (support article https://www.simply.com/en/support/faq/php/333-php-error-messages-logs-and-log-files/, verified 2026-12-19; decision SEO-8). `crawler_hits_daily` and `page_index_states.last_crawled_at_utc` are written by the crawler hit recorder inside the web application instead (section 9.7, "Crawler hit recorder").

The jobs that write `distribution_posts` and send them (post generator and one sender per channel), the weekly email and the daily digest are named in the growth playbook section 5 and live in `Worker/Distribution/`; each is an `IBackgroundJob` with its own `Jobs:<Name>` section and obeys the rules of section 4.1. Before every send they check `Distribution:Enabled`, the channel and post-type switches, and the `operational_flags` row `DistributionPaused`.

## 5. Connector contract

### 5.1 Interface (`Ingestion/Shared/`)

```csharp
public interface IMarketplaceConnector
{
    string ConnectorName { get; }               // equals Connectors:<ConnectorName> and marketplaces.connector_name
    ConnectorCapabilities Capabilities { get; }
    IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken);
}

public sealed record ConnectorCapabilities(bool ReturnsCompleteSnapshot, bool RequiresItemList);

public sealed record ConnectorFetchContext(
    string GameSlug, string SourceGameKey, DateTime PollStartedAtUtc,
    IReadOnlyList<string> RequestedMarketHashNames, string? ResumeCursor);

public sealed record MarketplaceObservation(
    string MarketHashName, string? ExternalItemIdentifier,
    decimal? LowestPrice, string CurrencyCode, int? Quantity,
    decimal? MedianPrice, decimal? HighestBuyOrderPrice, int? SalesCountLast24Hours,
    string? ListingUrl, DateTime ObservedAtUtc, string? NextResumeCursor);

// Optional (decision DATA-9): a complete-snapshot connector whose snapshot takes more than one step to prepare.
public interface ISnapshotPreparingConnector : IMarketplaceConnector
{
    Task<SnapshotPreparation> PrepareSnapshotAsync(
        ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken);
}

public enum SnapshotPreparationStatus { InProgress, Ready }

public sealed record SnapshotPreparation(
    SnapshotPreparationStatus Status, string? ResumeCursor,
    long CompletedUnits, long? TotalUnits, string Summary);
```

**Snapshots prepared in steps (DATA-9).** A connector whose source is one large file that cannot be downloaded and read inside one step (TECH-4; the Scryfall `default_cards` file is about 77 MB gzipped and 594 MB decompressed) implements `ISnapshotPreparingConnector` as well, and must have `ReturnsCompleteSnapshot` true. `PrepareSnapshotAsync` does a bounded part of the preparation and returns before `deadlineUtc`: it downloads the file into its own folder `<Storage:ConnectorDataDirectory>/<ConnectorName>/` (resuming a partial download where the source allows it) and reads it into a compact staged file there, and returns `InProgress` with the cursor to continue from, or `Ready` when the staged snapshot is complete (also when the source has not changed since the last staged snapshot). The connector keeps every position it needs in `ResumeCursor` (at most 500 characters, `connector_health.resume_cursor`); repeating a call with the same cursor gives the same result, because a recycle can repeat any step (section 4.1). After `Ready`, `FetchAsync` emits the whole staged snapshot from the local file, which is quick because nothing is downloaded. The connector still never touches the database (connector procedure C6); `IConnectorDataDirectory` (`Ingestion/Shared/Snapshots/`, with the three types above; task ING-060) gives it its folder.

A connector is registered in its module with `services.AddMarketplaceConnector<TConnector>(configuration)`, which creates the named `HttpClient` with: base address and headers from configuration; `User-Agent` = `Ingestion:UserAgent` (default `VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/; data@virtualeconomyindex.com)`) (DATA-4); automatic decompression including Brotli; a `TokenBucketRateLimiter` handler from `RateLimit:*`; a resilience handler: at most 3 retries with exponential jitter from 2 seconds, `Retry-After` honoured, attempt timeout 30 seconds, total timeout 120 seconds, circuit breaker opening for 300 seconds at 50 percent failures over 60 seconds with at least 5 calls. HTTP 429 or 403 opens the circuit immediately.

### 5.2 Pipeline (`Worker/Jobs/ConnectorPolling/`)

1. Skip when `Connectors:<ConnectorName>:Enabled` is false (the kill switch, read with `IOptionsMonitor` at every step). Operator action: merge `Enabled: false` to the connector's configuration file, which publishes within minutes (section 9.4). In an emergency the owner can instead set the environment variable `Connectors__<ConnectorName>__Enabled` to `false` in the `web.config` of the suite through the simply.com file manager; IIS restarts the application when `web.config` changes, and the next publish overwrites the file, so the same change must also be merged.
2. Load the marketplace's summaries into a dictionary keyed by variant.
3. For each observation: match `MarketHashName` exactly (ordinal) to `item_variants.market_hash_name` within the game, then through `marketplace_variant_mappings`. Unmatched names are counted and the first 20 are logged; they are never auto-created.
4. Convert to United States dollars with the latest `exchange_rates` row when `CurrencyCode` is not `USD`.
5. Ingestion outlier rule (PROD-4): an observation whose price is more than `Ingestion:OutlierRejectionFactor` (10) times above, or less than one tenth of, the variant's last reference price is rejected: it is not written, the summary keeps its previous price, the count goes to `connector_health.last_rejected_count`, and the first 20 are logged with marketplace, market hash name, price and reference price. A variant with no reference price yet accepts every price. This rule is separate from the reference price rule (`ReferencePrice:OutlierFactor`).
6. A row is "changed" when price or quantity differs from the summary. Changed rows go to `price_observations` with multi-row `INSERT IGNORE` statements of at most 1,000 rows (duplicates ignored, TECH-3); summaries and `last_seen_at_utc` of all seen rows are written with multi-row `INSERT ... ON DUPLICATE KEY UPDATE`. A connector whose full poll does not fit in one step keeps its `ResumeCursor` in the job's saved state (section 4.1).
7. When `ReturnsCompleteSnapshot` is true and the enumeration ended without error, variants in the summary but absent from the poll get one observation with `price = NULL, quantity = 0`.
   A connector that implements `ISnapshotPreparingConnector` is first asked to prepare (section 5.1), with `deadlineUtc` the step deadline. While it answers `InProgress` the step writes no observation and no summary, delists nothing, stores the returned cursor, records an attempt in `connector_health` that is neither a success nor a failure (`last_attempt_at_utc`, `resume_cursor`; `last_success_at_utc` and `consecutive_failure_count` keep their values), and returns `Continue`, so the job is due again at the next `/jobs/run` call (section 4.1) whatever its polling interval. When it answers `Ready` and at least `ConnectorPolling:MinimumSnapshotApplySeconds` (20) remain before the deadline, the same step enumerates `FetchAsync` and applies the snapshot by steps 2 to 8, delisting included; with less time left it stores the cursor and returns `Continue`, and the next step starts from `Ready`. A failure during preparation is a failure of the poll under the existing rule: nothing is written, the cursor is not advanced, and the next call repeats the step. A step that finds the kill switch off stops the preparation where it is; the cursor stays, so switching the connector on again resumes it.
8. Update `connector_health`.

### 5.3 Tests and checklist

`Ingestion/Shared/RecordedResponseHandler` maps a request URL to a file. Each connector's tests live in `tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/` with `Fixtures/*.json` (real responses trimmed to at most 200 items, keys and personal data removed; named `<endpoint>-<yyyy-MM-dd>.json`, data sources document section 1.2). Tests never use the network.

Checklist for every connector task:

1. Read the official documentation and terms; record URL and date in `Connectors/<ConnectorName>/README.md`.
2. Add `Configuration/Ingestion.<ConnectorName>.json` with every key of section 8, `Enabled: false`.
3. Implement the connector and its module; no database access; no `Thread.Sleep`.
4. Tests from fixtures: normal response, empty response, malformed row (skipped, counted), HTTP 429 (no retry storm), currency other than dollars.
5. Put the marketplace's name, slug, website and type in the same configuration file under `Marketplaces:<ConnectorName>`; `MarketplaceConfigurationSyncJob` creates the `marketplaces` row. The task edits nothing in the Data project.
6. Confirm the "Verify" cells below and update this table.

### 5.4 Launch connectors

The phase of each source follows MIN-4: phase 0 sources need no account and no key; phase 1 sources are added when their price list is confirmed keyless; phase 2 sources need a key the owner creates when that connector task starts (MIN-1). A connector of a later phase is not built earlier. Exchange rates arrive only with the currency selector (DATA-7).

| Connector | Phase | Endpoint | Authentication | Published limit | Default interval | Status |
|---|---|---|---|---|---|---|
| `Skinport` | 0 | `GET api.skinport.com/v1/items?app_id=730&currency=USD` | none; `Accept-Encoding: br` required | 8 requests per 5 minutes; cached 5 minutes | 300 | Verified in research |
| `WhiteMarket` | 0 | public price export per application | none | not applicable | 900 | Verify URL |
| `SteamCommunityMarket` | 0, at a low rate | `GET steamcommunity.com/market/search/render/?appid=730&norender=1&start=…&count=100` | none | unpublished; about 20 per minute observed | 1 request per 15 seconds, one pass every 21600 | Grey area (DATA-4); the first connector switched off on a complaint; counts as one marketplace in reference prices whenever it is enabled for display (PROD-2; product specification section 4), and no page, index or calculator may depend on it |
| `Waxpeer` | 1, if the price list is confirmed keyless | `GET api.waxpeer.com/v1/prices?game=csgo` | believed optional key | unknown | 600 | Verify; if a key is required it moves to phase 2 |
| `BitSkins` | 1, if confirmed keyless | `GET api.bitskins.com/market/insell/730` | believed none | unknown | 600 | Verify; if a key is required it moves to phase 2 |
| `MarketCsgo` | 1, if confirmed keyless | `GET market.csgo.com/api/v2/prices/USD.json` | believed none | about 5 per second with key | 600 | Verify; check sanctions exposure before display |
| `CsFloat` | 2 (key) | `GET csfloat.com/api/v1/listings?market_hash_name=…` | key in `Authorization` | in response headers | 1 request per 3 seconds; 7200 per cycle for the top 2,000 variants (`RequiresItemList`), the rest every 48 hours as budget allows | Verify; ask permission |
| `DMarket` | 2 (key pair) | aggregated-prices endpoint, batched by title | key pair, signed requests | per endpoint group | 1800 | Verify |
| `EuropeanCentralBank` (not a marketplace) | when the currency selector ships (DATA-7) | `ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` | none | none | daily 15:30 | Verify URL |

Catalogue source (phase 0): the ByMykel CSGO-API JSON files fetched every 6 hours from a configured Git reference, validated, with the last good copy kept in the folder `Storage:CatalogueDataDirectory` in the web space (section 9.2). Verify file paths and licence.

## 6. Public API

Project `VirtualEconomyIndex.Api`, a class library whose `IEndpointModule` maps its routes into the web process. Everything is on the main host `virtualeconomyindex.com` (HOST-4): data endpoints under `/api/`, embeds under `/embed/`. There is no `api` subdomain. The version is the first segment after `/api/` (or `/embed/`); a breaking change creates `/api/v2/` and `/api/v1/` stays for 12 months. The routes are live only while `Features:PublicApi` (and `Features:Embeds` for `/embed/`) is true; otherwise they return 404.

| Route | Returns |
|---|---|
| `GET /api/v1/games` | games |
| `GET /api/v1/games/{gameSlug}/items?page=&pageSize=` | items with reference price (page size at most 500) |
| `GET /api/v1/games/{gameSlug}/items/{itemSlug}` | item, variants, reference prices |
| `GET /api/v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/prices` | current price per marketplace (only marketplaces with `allows_api_redistribution = 1`, DATA-5) |
| `GET /api/v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/history?interval=&from=&to=` (`interval` is `hourly` or `daily`) | reference price history; range limited by tier |
| `GET /api/v1/games/{gameSlug}/movers?window=&direction=` | movers snapshot |
| `GET /api/v1/indexes`, `/api/v1/indexes/{indexSlug}`, `/api/v1/indexes/{indexSlug}/values?from=&to=`, `/api/v1/indexes/{indexSlug}/constituents` | indexes |
| `GET /api/v1/indexes/{indexSlug}/history.csv` | every final daily close of the index as CSV; no key needed (below) |
| `GET /api/v1/games/{gameSlug}/exports/daily-aggregates.csv?year=` | bulk export: one row per variant per day (reference close, lowest ask, marketplace count, listed quantity); needs a key whose owner has `CanBulkExport` (Pro and metered plans); counted in `export_usage_counters.bulk_export_count`; derived data only (DATA-5) |
| `GET /api/v1/marketplaces` | marketplaces and fees |
| `GET /api/v1/search?query=&gameSlug=&limit=` | items, variants and indexes matching a name (`query` 2 to 100 characters; `limit` default 10, at most 50); an empty result is 200 with an empty list |
| `GET /api/v1/exchange-rates` | latest rates |
| `GET /api/openapi/v1.json` | OpenAPI document (`Microsoft.AspNetCore.OpenApi`), public, cached 3600 |
| `GET /api/docs/` | API documentation page (below) |
| (no separate `robots.txt`) | The site's `robots.txt` disallows `/api/` except `/api/docs/`, and allows `/embed/` to be fetched; embeds are `noindex` by header |
| `GET /api/v1/webhooks`, `POST /api/v1/webhooks` (body `{ "url": "https://…" }`), `DELETE /api/v1/webhooks/{webhookIdentifier}` | webhook addresses of the key's user (`notification_channels` rows of type `Webhook`); needs a key whose owner has `CanUseWebhooks` (Pro and metered plans); the address is verified with a signed request before it is stored as verified; at most `Api:Webhooks:MaximumEndpointsPerUser` (5) |
| `GET /api/extension/v1/status` | `{ "isEnabled": true, "minimumVersion": "1.0.0" }` from `Api:ExtensionStatus:*`, without the envelope; no key; `Cache-Control: public, max-age=300`; the remote switch of the browser extension; not in the OpenAPI document |
| `GET /embed/v1/items/{gameSlug}/{itemSlug}/card` | HTML card for an inline frame |
| `GET /embed/v1/indexes/{indexSlug}/chart`, `/embed/v1/indexes/{indexSlug}/badge.svg` | HTML chart, SVG badge |

**Authentication.** Header `Authorization: Bearer <key>`. A key is `vei_` + 40 random base-62 characters, shown once, stored as a SHA-256 hash with its first 8 characters as a visible prefix (`api_keys`). Keys are created under `/account/api-keys/`. Embeds need no key.

Removed: the `/internal/v1/users/…/api-keys` routes and `Api:InternalAccess:*`. They existed only so a separate `web` container could reach a separate `api` container. In one process the `/account/api-keys/` page lists, creates, revokes and counts keys through the key queries and writers in `Data/Queries/Api/` and `Data/Writers/`, which Web and Api both reference.

**Index CSV download (PROD-6).** `GET /api/v1/indexes/{indexSlug}/history.csv` returns `text/csv; charset=utf-8` with the header row `date,value,open,high,low,constituent_count` and one row per final daily close since the base date, oldest first, values with two decimals. It needs no key and is free for every visitor, because index values and daily closes are free to quote with attribution; it is the `contentUrl` of the `Dataset` structured data on index pages and the target of the "daily closes" download link. Headers: `Content-Disposition: attachment; filename="<indexSlug>-daily-closes.csv"`, `Link: <https://creativecommons.org/licenses/by/4.0/>; rel="license"`, `Cache-Control: public, s-maxage=3600`, `X-Robots-Tag: noindex`. Requests without a key share the limit of 30 per hour per address. A retired index keeps its file; an unknown or `Draft` index returns 404. What is sold is depth: hourly index values and item history as CSV are served to signed-in Plus and Pro users from `GET /account/data/exports/index-values.csv?index=&granularity=`, `GET /account/data/exports/item-history.csv?variant=&granularity=` and `GET /account/data/exports/portfolio.csv?portfolio=`, each checked against `CanExportCsv` and `CsvExportsPerDay` and counted in `export_usage_counters`.

**API documentation.** `GET /api/docs/` (`Api/Documentation/`) is one HTML page, complete without JavaScript, built at start from the OpenAPI document (every route with parameters, response schema and an example) around hand-written sections from `Api/Documentation/Sections/*.md`: getting a key, authentication, limits per tier, the attribution requirement, commercial use (the one upgrade link to `/pricing/` that monetisation plan section 6.4 allows here), embeds, the index CSV download and the changelog. It uses the site's compiled CSS, sets no cookies, is `index, follow` with a self canonical, and is sent with `Cache-Control: public, s-maxage=3600`. It is the only indexable path under `/api/`. No documentation package is added; if an interactive console is wanted later, that is a `packages: yes` task.

**Rate limits** (`Api:Tiers:<TierName>`; the monetisation plan is authoritative for the numbers):

| Tier | Per minute | Per day (monetisation plan section 8) | History range |
|---|---|---|---|
| `Free` (attribution required) | 30 | 500 with a key; 30 per hour per address without a key | 90 days |
| `Pro` | 120 | 5,000 | all |
| `Metered49` / `Metered199` / `Metered499` (sold as Developer, Business and Scale) | 300 / 600 / 1,200 | 25,000 / 100,000 / 500,000 | all |

Per-minute limits use an in-memory token bucket per key. Daily counts are added to `api_usage_counters` every 60 seconds with `ON DUPLICATE KEY UPDATE request_count = request_count + VALUES(request_count)`. Responses carry `RateLimit-Limit`, `RateLimit-Remaining`, `RateLimit-Reset`; over the limit returns 429 with `Retry-After`.

**Envelope.** Success:

```json
{ "data": { }, "meta": { "generatedAtUtc": "2027-01-05T12:00:00Z", "currencyCode": "USD",
  "attribution": "Data: virtualeconomyindex.com", "page": 1, "pageSize": 100, "totalCount": 2412 } }
```

Errors use `application/problem+json` (RFC 9457) with `type`, `title`, `status`, `detail`, `traceId`. Property names are camelCase; times are ISO 8601 with `Z`; prices are JSON numbers in United States dollars with source and observation time beside them.

**Caching.** Handlers read the same cached read models as the site. Keyed responses send `Cache-Control: private, max-age=60`. Embeds send `public, s-maxage=300`, `X-Robots-Tag: noindex`, `Content-Security-Policy: frame-ancestors *`, and contain a visible link back to the site.

A plan may hold at most `Api:Tiers:<TierName>:MaximumKeys` active keys (Free 1, Pro 1, metered plans 2, 5 and 20; monetisation plan section 8). API limits are counted per day (PROD-8).

**Arbitrage export (REPO-1).** The arbitrage application may call this API at its public address (`https://virtualeconomyindex.com/api/v1/…`) with a key of the internal tier `Internal` (no limits). It gets no access to the site's database (HOST-8).

## 7. Accounts, notifications and billing

**Identity (TECH-11).** ASP.NET Core Identity with `IdentityUser<long>` subclass `ApplicationUser`, stored through the main context in tables `users`, `user_external_logins`, `user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims`. No password hash is ever set. Data protection keys persist in the folder `DataProtection:KeysDirectory` in the web space, outside the published files, so sessions survive publishes and recycles (section 9.2).

| Flow | Steps |
|---|---|
| Steam OpenID | `/account/sign-in/steam/` → Steam → callback → find or create user by `(Steam, steamIdentifier)` → session. Package `AspNet.Security.OpenId.Steam` (verify a release for .NET 10). Steam gives no email; the account page asks for one before email alerts can be used |
| Magic link | POST email → `magic_link_tokens` row (SHA-256 of a 32-byte random token, expiry 15 minutes, single use) → outbox email → `GET /account/sign-in/confirm/?token=` shows a confirm button → POST consumes the token → session. The response to the first POST is identical whether or not the email is known |
| Google | `Microsoft.AspNetCore.Authentication.Google`; an account is linked by verified email |

Session: cookie of section 3.6, 30 days sliding, security stamp revalidated every 30 minutes. `/account/` pages are `noindex`, never cached.

**Entitlements.** `IEntitlementService.GetAsync(long userIdentifier)` (`Web/Features/Accounts/`) returns `Entitlements(PlanName, MaximumAlerts, MaximumPortfolios, HistoryDays, ShowAdvertising, CanExportCsv, ApiTierName, MaximumWatchlists, MaximumWatchlistEntries, CsvExportsPerDay, CanBulkExport, CanUseWebhooks, HourlyHistoryDays, MaximumNotificationsPerChannelPerDay, ApiRequestsPerDay)` (the last from `Api:Tiers:<ApiTierName>:RequestsPerDay`; `HistoryDays` null means full history), computed from the `entitlements` row and `Plans:<PlanName>` configuration, cached 60 seconds per user. Every limit is checked on the server at the write or read that it protects.

**Notification outbox.** Any code that wants to notify inserts one `notification_outbox` row in the same transaction as its business change. `NotificationDispatchJob` claims due rows, resolves the template in `Notifications/Templates/`, and calls the channel's `INotificationSender`:

```csharp
public interface INotificationSender
{
    NotificationChannelType ChannelType { get; }
    Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
```

Senders are discovered through dependency injection; each has a switch `Notifications:Channels:<ChannelName>:Enabled`.

**Email (PROD-9).** The `Email` channel sends through `IEmailTransport` (`Notifications/Channels/Email/`), with one implementation per provider, chosen by `Email:Provider`: `Resend` (the choice), `AmazonSimpleEmailService` (the fallback) and `Log` (development and tests: writes the message to the log and sends nothing). Both real transports use the provider's HTTPS interface through a named `HttpClient`; no provider package is required. Verify the free-tier limits of both before integration. Alert, magic-link and service email is transactional and uses `Email:FromAddress`; the newsletter and the daily digest use `Email:MarketingFromAddress`, go only to `newsletter_subscriptions` rows in `Confirmed`, and carry the `List-Unsubscribe` and `List-Unsubscribe-Post` headers.

**Alerts.** `AlertEvaluationJob` evaluates each enabled alert against its `price_basis` (the reference price, or the lowest ask across marketplaces or on one marketplace), writes one `alert_events` row and one outbox row per row of `alert_notification_channels`, and maintains the throttle state on `alerts` (`state`, `is_armed`, `cooldown_ends_at_utc`). A one-time alert moves to `Triggered` and stops. A repeating alert waits `cooldown_minutes` and fires again only after the value has moved back across the threshold by `Alerts:RearmPercent`. `NotificationDispatchJob` counts sent alert notifications in `notification_throttle_counters`; above the entitlement `MaximumNotificationsPerChannelPerDay` the rest of the day is merged into one summary message. It holds a message during the user's quiet hours by moving `next_attempt_at_utc` to their end, and after `Alerts:ChannelFailureLimit` consecutive failures it disables the channel, sets its alerts to `ChannelFailed` and sends one email.

**Newsletter.** Sign-up inserts a `newsletter_subscriptions` row in `PendingConfirmation` and one outbox email. `GET /account/newsletter/confirm/?token=` shows a confirm button and its POST sets `Confirmed`; `GET` and `POST /account/newsletter/unsubscribe/?token=` set `Unsubscribed` (the POST is the one-click unsubscribe of the `List-Unsubscribe-Post` header and is exempt from anti-forgery, because the token is the proof). Neither page needs a session.

**Inventory value and value card.** The tool page inserts an `inventory_imports` row and redirects to `?result={token}`; `InventoryImportJob` fills it. "Create value card" (signed in) writes `portfolios.share_card_snapshot`, issues a new `share_token` and sets `is_share_enabled`; "Revoke" clears the flag. Section 3.9 serves the card.

**Owner pages.** A user in the Identity role `Owner` sees `/account/owner/` with the review pages for `distribution_posts` (approve, reject, manual queue), provisional index closes, and the weekly indexation dashboard at `/account/owner/indexation/` (page folder `Pages/Owner/Indexation/`; `indexation_checks`, `link_graph_reports`, `crawler_hits_daily`), where the hand-entered columns are filled in. They follow every rule of `/account/` pages. They need accounts (phase 2, TECH-11); the operational page of phase 0 is `/owner/status/` (section 9.7), protected by `Owner:Key` instead.

**Outbound marketplace links (MON-5).** Every link to a marketplace is `GET /go/{marketplaceSlug}/` with the query parameters `item`, `variant` and `placement` (section 5 of the decisions file; monetisation plan section 5.2) (`Web/Features/Affiliates/`), rendered with `rel="sponsored nofollow noopener"` and a visible label when `AffiliateEnabled` is true. The endpoint inserts an `affiliate_clicks` row (with `country_code` null at launch, because without Cloudflare no country header exists; it is filled from `CF-IPCountry` once the content delivery network upgrade of section 13 is on; and a `device_class` derived from the request; requests from known crawlers are not logged), builds the target from `ListingUrlTemplate`, `listing_url` or `AffiliateUrlTemplate`, and answers 302 with `no-store`. `/go/` is disallowed in `robots.txt`.

**Billing webhook.** `POST /webhooks/billing/{providerName}` (`Web/Features/Billing/`): verify the signature, insert the raw event into `billing_webhook_events` (unique provider event identifier; a duplicate returns 200), then apply it to `subscriptions` and `entitlements` in one transaction. The provider is hidden behind `IBillingProvider` (`CreateCheckoutUrlAsync`, `CreateCustomerPortalUrlAsync`, `ParseWebhookAsync`, `GetSubscriptionAsync`); the implementation is chosen by `Billing:Provider`. The handler accepts only a signature that validates against `Billing:WebhookSecret` with a timestamp within `Billing:WebhookToleranceSeconds`, then fetches the current subscription from the provider and writes that state. `SubscriptionReconciliationJob` (section 4.2) repeats that fetch for every live subscription each night. The provider, products and prices are decided in `docs/05-monetisation-plan.md` (MON-3).

## 8. Configuration reference

Configuration is JSON fragments, one per feature, named `Configuration/<ProjectShortName>.<FeatureName>.json`, plus `appsettings.json` for host-level keys and environment variables for overrides and secrets (TECH-13). Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`.

Removed with the services they configured (MIN-2, HOST-2, HOST-7): `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken`, `Partitioning:MonthsCreatedAhead`, `Partitioning:DaysCreatedAhead`, `Sentry:Dsn`, `OpenTelemetry:Endpoint`, `OpenTelemetry:Headers`, `Api:InternalAccess:SharedSecret`, `Api:InternalAccess:AllowedHosts`. Each comes back with its upgrade in section 13.

| Key | Type | Default | Meaning |
|---|---|---|---|
| `ConnectionStrings:VirtualEconomyIndex` | string | none (secret) | MySQL connection. In production the publish workflow builds it from the GitHub secrets `DATABASE_USER` and `DATABASE_PASSWORD` (server `mysql46.unoeuro.com`, database `virtualeconomyindex_com_db`) and writes it into the published `web.config` as the environment variable `ConnectionStrings__VirtualEconomyIndex` (section 9.5) |
| `DailyRollup:VariantsPerStatement` | int | 5000 | Range of variant identifiers one statement writes the daily rows and closes of |
| `HourlyRollup:VariantsPerStatement` | int | 5000 | Range of variant identifiers one statement stores an hour of |
| `MarketCapitalisation:VariantsPerStatement` | int | 5000 | Range of variant identifiers one statement reads the daily rows of |
| `Database:CommandTimeoutSeconds` | int | 30 | Default command timeout; the server ends a reading query of Entity Framework Core itself after the same time |
| `Database:MaximumIdleSeconds` | int | 10 | A connection a page or job step did not use for longer is opened again before its next query |
| `Data:BulkInsertRowsPerStatement` | int | 1000 | Rows per multi-row `INSERT` statement (TECH-3, section 2.4) |
| `Ingestion:UserAgent` | string | see 5.1 | Sent on every outbound request |
| `Connectors:<Name>:Enabled` | bool | false | Kill switch for polling (DATA-4) |
| `Connectors:<Name>:DisplayEnabled` | bool | true | Show this marketplace on pages and in the API |
| `Connectors:<Name>:BaseAddress` | string | per connector | API base URL |
| `Connectors:<Name>:PollingIntervalSeconds` | int | per 5.4 | Poll interval |
| `Connectors:<Name>:RateLimit:TokenLimit` / `TokensPerPeriod` / `PeriodSeconds` | int | per connector | Token bucket |
| `Connectors:<Name>:MaximumItemsPerCycle` | int | 2000 | For connectors that need an item list |
| `Connectors:<Name>:IncludeInReferencePrice` | bool | true | Use in reference price |
| `Connectors:<Name>:AttributionText`, `TermsUrl`, `TermsReviewedOnDate` | string | per connector | Shown and recorded (DATA-3) |
| `Connectors:<Name>:ApiKey` (and `ApiSecret`) | string | none (secret) | Credentials |
| `ConnectorPolling:MinimumSnapshotApplySeconds` | int | 20 | Time a step must have left to apply a prepared snapshot in the same step (section 5.2, DATA-9) |
| `Marketplaces:<Name>:Name`, `Slug`, `WebsiteUrl`, `MarketplaceType`, `QuoteCurrencyCode` | string | per marketplace; `USD` | Source of the `marketplaces` row |
| `Marketplaces:<Name>:Fees:FeeModel` (`Percentage` or `SteamExact`), `SellerFeePercent`, `BuyerFeePercent`, `DepositFeePercent`, `WithdrawalFeePercent`, `MinimumFeeAmount` | string, decimal | Verify per marketplace (Steam seller fee 15) | Fee mathematics inputs |
| `Marketplaces:<Name>:Fees:SellerFeeNote`, `BuyerFeeNote`, `DepositFeeNote`, `WithdrawalFeeNote` | string | none | A published fee that one number cannot state, in about 60 characters. Shown instead of the number; calculations ignore it |
| `Marketplaces:<Name>:Fees:VerifiedOnDate`, `SourceUrl` | string | none | Shown beside fees |
| `Marketplaces:<Name>:ListingUrlTemplate` | string | empty | Page of one item at the marketplace, used instead of the stored listing URL; placeholders `{encodedMarketHashName}`, `{marketHashNameSlug}` |
| `Marketplaces:<Name>:AffiliateUrlTemplate`, `AffiliateEnabled` | string, bool | empty, false | Outbound link (MON-5) |
| `Jobs:Enabled` | bool | true; false in `appsettings.Development.json` | Master switch of `/jobs/run` (TECH-4, section 4.1) |
| `Jobs:StepBudgetSeconds` | int | 240 | Time one `/jobs/run` call may spend on steps (TECH-4) |
| `Jobs:StepSeconds` | int | 45 | Time after which a step is told to stop, so that long jobs share a call |
| `Jobs:FirstJobs`, `Jobs:LastJobs` | string[] | in the file | Jobs that go first in a call (prices) and jobs that use the time left (history imports, link crawl); `*` stands for any text |
| `Jobs:LastJobMaximumWaitSeconds` | int | 900 | When last jobs waited longer, the one that waited longest goes first, one in each call |
| `Jobs:FailedJobStepsBackSeconds` | int | 900 | For this long after a failure a job goes behind the others of its place |
| `Jobs:HandlerSeconds` | int | 30 | What follows a step (removing cached pages) is left behind after this long |
| `Jobs:EarlyStartSeconds` | int | 120 | How much before the end of its interval a job may start, at most half the interval |
| `Jobs:MinimumStepSeconds` | int | 10 | No new step starts with less budget left |
| `Jobs:AbandonedStepGraceSeconds` | int | 120 | A `Running` step older than the budget plus this is marked abandoned |
| `Jobs:RateLimitPolicyName` | string | `SignIn` | Rate limit policy on `/jobs/run` (section 4.1) |
| `Jobs:CallIntervalSeconds` | int | 300 | The interval set in the simply.com URL cron; `/owner/status/` flags a missing call after 3 intervals |
| `Jobs:<Name>:Enabled` | bool | true | Job switch |
| `Jobs:<Name>:IntervalSeconds` / `DailyAtUtc` | int / `HH:mm` | per 4.2 | Schedule; exactly one is set |
| `Jobs:<Name>:DaysOfWeek` / `DayOfMonth` | list / int | none | Optional with `DailyAtUtc`: weekly or monthly jobs (section 4.1) |
| `Jobs:<Name>:TimeoutSeconds` | int | 600 | Longest one step may take; always cut to the call budget (section 4.1) |
| `Jobs:<Name>:RunAtStartup` | bool | false | A job that has never completed is due at once instead of at its first scheduled time |
| `Jobs:<Name>:StartupDelaySeconds` | int | none | Accepted and ignored (section 4.1) |
| `Retention:RawObservationDays` | int | 14 | DATA-2 |
| `Retention:HourlyRollupDays` | int | 90 | DATA-2 |
| `Retention:JobRunDays`, `AlertEventDays`, `AffiliateClickDays`, `NotificationOutboxDays`, `WebhookEventDays` | int | 30, 365, 730, 30, 90 | `DataRetentionJob` |
| `Retention:AccountDeletionLogDays`, `NewsletterConsentProofDays`, `ThrottleCounterDays`, `ExportUsageCounterDays` | int | 400, 730, 30, 730 | `DataRetentionJob`; the deletion log must outlive the oldest backup (HOST-6) |
| `Retention:ApplicationLogDays` | int | 14 | `application_log` rows (HOST-7) |
| `Retention:DeleteBatchSize` | int | 10000 | Rows per delete statement in `DataRetentionJob` (section 4.2) |
| `ReferencePrice:MaximumAgeMinutes` | int | 360 | Summary older than this is stale and ignored (product specification section 2.3; equals `Freshness:StaleAfterMinutes`) |
| `Freshness:AgeingAfterMinutes`, `Freshness:StaleAfterMinutes`, `Freshness:ExpiredAfterMinutes` | int | 15, 360, 4320 | Display states of a price: ageing dot, "Stale" label, row not shown (product specification section 2.3; design system section 4.0) |
| `ReferencePrice:MinimumMarketplaces` | int | 1 | Sources needed for a reference price to exist (a page needs 3 to be eligible for the index, PROD-5: `IndexationGate:Rules`) |
| `ReferencePrice:OutlierFactor` | decimal | 2.0 | Reference price rule of PROD-4: with 3 or more sources, exclude an ask above factor × median or below median ÷ factor |
| `ReferencePrice:TwoAskFactor` | decimal | 3.0 | Reference price rule of PROD-4: with exactly 2 sources, exclude the higher ask when it is above factor × the lower |
| `Ingestion:OutlierRejectionFactor` | decimal | 10 | Ingestion rule of PROD-4: reject and log an observation more than this many times away from the last reference price (section 5.2) |
| `Jobs:ReferencePriceJob:IntervalSeconds` | int | 300 | The reference price interval (PROD-3) |
| `Jobs:IndexCalculationJob:IntervalSeconds` | int | 3600 | Hourly index values (PROD-3) |
| `Indexes:Definitions:<IndexSlug>:Name`, `GameSlug`, `SelectionRule`, `ConstituentCount`, `Weighting`, `RebalanceDayOfMonth`, `BaseValue`, `BaseDateUtc` | mixed | per index; base 1000 | Index definitions (POS-3) |
| `Indexes:MinimumCoveragePercent` | int | 90 | Below this the value is not published |
| `Indexes:DecimalPlaces` | int | 2 | Rounding of index values and closes (PROD-3) |
| `Movers:Windows`, `Movers:ListSize`, `Movers:MinimumPrice`, `Movers:MinimumMarketplaces` | list, int, decimal, int | `24-hours,7-days,30-days`; 50; 1.00; 3 | Movers filters (product specification section 3.9) |
| `IndexationGate:Paused` | bool | false | Freeze releases |
| `IndexationGate:CohortSizes` | list | 300, 1500, 5000, 10000, 20000 (pages added per cohort) | SEO-2 |
| `IndexationGate:RequiredIndexedPercent`, `MinimumCohortAgeDays` | int | 70, 14 | Condition to open the next cohort |
| `IndexationGate:Rules:<PageType>:MinimumMarketplaces`, `MinimumHistoryDays` | int | Item 3, 30; Variant 3, 30; Container 3, 30 | Data-quality rule (SEO-1, PROD-5; product specification section 3). Only marketplaces with a current price count (`Freshness:StaleAfterMinutes`) |
| `IndexationGate:OpenFirstCohort` | bool | true | Cohort 1 opens at the next evaluation (SEO-2) |
| `IndexationGate:FirstInboundLinkCohort` | int | 1000 | The first cohort whose pages need `LinkGraph:MinimumInboundLinks`; 1000 means none, because SEO-2 names only the data rule and an open cohort. The link graph still reports pages below the minimum |
| `IndexationGate:MinimumAgreeingMarketplaces` | int | 3 | An item or container page enters a cohort only when its reference price rests on this many marketplaces after the outlier rule |
| `IndexationGate:MaximumReleaseDayPages` | int | 60 | Release-day exception per game update (SEO-2) |
| `IndexationGate:MaximumCrawledNotIndexedPercent`, `StallIndexedPercent`, `SpotCheckPageCount` | int | 20, 40, 200 | Weekly check (search playbook section 2.5); Verify |
| `IndexationGate:MaximumCrawlerErrorPercent`, `MaximumMedianCrawlerResponseMilliseconds` | decimal, int | 0.5, 200 | Weekly check, from `crawler_hits_daily` |
| `DemandScore:Weights:TradingVolume`, `ListingCount`, `MedianPrice`, `Recency` | decimal | 0.40, 0.25, 0.20, 0.15 | Demand score (search playbook section 2.4); Verify |
| `DemandScore:VolumeWindowDays`, `RecencyDays` | int | 30, 90 | Same |
| `LinkGraph:BaseAddress`, `RequestsPerSecond` | string, int | `https://virtualeconomyindex.com`, 10 | Where `LinkGraphJob` reads rendered pages |
| `LinkGraph:MinimumInboundLinks`, `MaximumClickDepth` | int | 5, 3 | Orphan report thresholds (search playbook section 6.6) |
| `CrawlerLogs:Recorder:Enabled`, `FlushIntervalSeconds`, `ShutdownFlushSeconds`, `QueueCapacity`, `MaximumPathsPerFlush`, `VerificationCacheMinutes`, `MaximumCachedAddresses`, `AddressRangesRefreshHours`, `AddressRangesDownloadTimeoutSeconds`, `DnsTimeoutSeconds` | bool, int | true, 60, 5, 10000, 5000, 1440, 10000, 24, 30, 5 | The crawler hit recorder (section 9.7, "Crawler hit recorder"; decision SEO-8) |
| `CrawlerLogs:Crawlers:<CrawlerName>:UserAgentToken`, `VerificationMethod` (`ReverseDns`, `AddressRanges`, `None`), `HostNameSuffixes`, `AddressRangesUrl` | string, list | one entry per crawler named in `robots.txt`, plus `Googlebot` and `Bingbot`; Verify each vendor's method | The one crawler list of the site (decision SEO-8), in the fragment `Web.SeoCrawlers.json` (SEO-038). Read by the crawler hit recorder (classification and verification), the crawler request log (SEO-036, aligned by SEO-039), the page-view counter (WEB-057) and the validation counter (VAL-004), which use only `UserAgentToken`. No other crawler list may exist in configuration |
| `Pruning:FailedDataQualityDays`, `NotIndexedDays`, `LowTrafficDays`, `LowTrafficMaximumImpressions`, `MaximumPagesPerRun` | int | 14, 90, 180, 10, 500 | `PagePruningJob` (search playbook section 2.7) |
| `SearchConsole:SiteUrl`, `SearchConsole:ServiceAccountJson`, `SearchConsole:DailyInspectionLimit` | string, secret, int | `sc-domain:virtualeconomyindex.com`, none, 2000 | Search Console interfaces; Verify the quota |
| `GameUpdates:Sources:<GameSlug>:NewsFeedUrl`, `OfficialFeedNames` | string, list | Steam news feed for application 730; Verify the URL | `GameUpdateMonitorJob` |
| `GameUpdates:EventMode:IndexMovePercent`, `WindowHours`, `DurationHours`, `IndexIntervalSeconds` | decimal, int | 4, 6, 24, 900 | Event mode (growth playbook section 3.5) |
| `Sitemaps:MaximumUrlsPerFile` | int | 10000 | SEO-5 |
| `IndexNow:Enabled`, `IndexNow:Key`, `IndexNow:LiveDatabaseName` | bool, string, string | true, committed, `virtualeconomyindex_com_db` | IndexNow. The key is public by design (the site serves it at `/<key>.txt`), so the owner allowed it in the repository on 2026-12-23. Only the live database submits |
| `Caching:Policies:<Name>:DurationSeconds`, `SharedMaximumAgeSeconds` | int | per 3.3 | Cache durations |
| `Caching:MaximumItemTagsPerRun` | int | 500 | See 3.4 |
| `Caching:MaximumQueryResultBytes` | int | 8388608 | Largest query result the in-memory cache takes without an error in the log |
| `Caching:OutputCacheSizeLimitMegabytes` | int | 64 | Size limit of the in-process output cache (section 3.3) |
| `RateLimiting:<Name>:PermitLimit`, `WindowSeconds` | int | per 3.8 | Site limits |
| `Api:Tiers:<TierName>:RequestsPerMinute`, `RequestsPerDay`, `HistoryDays` | int | per 6 | API tiers; limits are counted per day (PROD-8) |
| `Api:Tiers:<TierName>:HourlyHistoryDays`, `MaximumKeys` | int | Free 0, 1; Pro 90, 1; metered 90 with 2, 5, 20 keys | Monetisation plan section 8 |
| `Api:KeylessRequestsPerHour` | int | 30 | Per address, for requests without a key, including the index CSV download |
| `Plans:<PlanName>:MaximumAlerts`, `MaximumPortfolios`, `HistoryDays`, `ShowAdvertising`, `CanExportCsv`, `ApiTierName` | mixed | Free 50, 3, 365, true, false, Free; Plus 500, unlimited, all, false, true, Free; Pro 5000, unlimited, all, false, true, Pro | MON-1, MON-2 |
| `Plans:<PlanName>:MaximumWatchlists`, `MaximumWatchlistEntries` | int | Free 1, 200; Plus 10, 500; Pro 10, 500 | Watchlist limits; entries are counted per watchlist (MON-1; product specification section 6.2) |
| `Plans:<PlanName>:CsvExportsPerDay`, `CanBulkExport`, `CanUseWebhooks`, `HourlyHistoryDays`, `MaximumNotificationsPerChannelPerDay` | mixed | Free 0, false, false, 0, 20; Plus 10, false, false, 90, 20; Pro 100, true, true, 90, 200 | MON-2; monetisation plan section 6.2. The metered plans `Metered49`, `Metered199`, `Metered499` take the Pro values with their own `ApiTierName` |
| `Advertising:Enabled`, `Advertising:Network`, `Advertising:Slots:<SlotName>:Enabled` | bool, string, bool | false, `None`, false | MON-4, MON-7. Slot names: `Leaderboard`, `Rail`, `InContent`, `AfterContent`, `Anchor` (design system section 3.5) |
| `Advertising:PageTypes:<PageType>:<SlotName>:Desktop`, `Mobile` | bool | monetisation plan section 3.3 | A slot is rendered only when enabled for the page type (MON-7) |
| `Advertising:MarkerCookieName`, `Advertising:MarkerCookieDays` | string, int | `advertising-free`, 30 | The readable marker cookie for Plus and Pro (MON-7, section 3.6) |
| `Advertising:Slots:<SlotName>:Sizes`, `ReservedHeight`, `Refresh`; `Advertising:Networks:<Network>:PublisherIdentifier`, `ScriptUrl`; `Advertising:SplitTest:*`; `Advertising:ServeWithoutConsent`; `Advertising:BlockedAdvertiserDomains`; `Advertising:AdsTxt:*` | mixed | monetisation plan section 3.4 | Defined there; listed here so the reference is complete |
| `Consent:Enabled`, `Analytics:GoogleAnalyticsEnabled` | bool | false | MON-6, HOST-7 |
| `Consent:Provider` | string | `None` | `None`, `GooglePrivacyAndMessaging`, `CookieYes`, `NetworkProvided` (MON-6; monetisation plan section 4.1) |
| `Consent:RegulatedRegions` | list | country codes of the European Economic Area, United Kingdom, Switzerland | Regions where every signal defaults to denied |
| `Billing:Provider` | string | `Polar` | `Polar` or `Paddle`; selects the `IBillingProvider` implementation (MON-3) |
| `Billing:Environment` | string | `Sandbox` | `Sandbox` or `Production` |
| `Billing:WebhookSecret`, `Billing:<ProviderName>:AccessToken` | string | none (secret) | Webhook signature and provider interface |
| `Billing:WebhookToleranceSeconds`, `Billing:PastDueGraceDays` | int | 300, 7 | Webhook timestamp window; entitlement grace after a failed payment |
| `Billing:Plans:<PlanName>:<Interval>:<CurrencyCode>` | string | none | Provider price identifier; `Interval` is `Monthly` or `Yearly`, currency `EUR` or `USD` |
| `Email:Provider` | string | `Log` (`Resend` in production) | `Resend`, `AmazonSimpleEmailService`, `Log` (PROD-9) |
| `Email:FromAddress`, `FromName`, `ReplyToAddress`, `MarketingFromAddress` | string | `notifications@virtualeconomyindex.com`, `Virtual Economy Index`, `support@…`, `weekly@…` | Sender identities; the sending domain needs its sender-authentication DNS records (the provider lists them) |
| `Email:Resend:ApiKey`; `Email:AmazonSimpleEmailService:Region`, `AccessKeyIdentifier`, `SecretAccessKey` | string | none (secret) | Credentials of the chosen provider |
| `Newsletter:ConfirmationExpiryHours`, `ReEngagementAfterDays`, `AutomaticUnsubscribeAfterDays`, `ConsentTextVersion` | int, string | 72, 60, 90, `2027-01` | Double opt-in and re-engagement (growth playbook section 4.2) |
| `Newsletter:UnsubscribeTokenSecret` | string | none (secret) | Key of the HMAC-SHA-256 that derives the unsubscribe token from `{normalized_email}:{list_name}`; only its SHA-256 is stored (`newsletter_subscriptions.unsubscribe_token_hash`) |
| `Alerts:DefaultCooldownMinutes`, `RearmPercent`, `ChannelFailureLimit` | int, decimal, int | 1440, 2, 3 | Alert throttling (product specification section 6.3) |
| `Inventory:CacheMinutes`, `ManualRefreshMinutes`, `AnonymousResultHours`, `MaximumHoldings` | int | 60, 60, 24, 5000 | Inventory imports (product specification sections 5.5, 6.4) |
| `Accounts:InactiveAfterMonths`, `InactivityWarningDays` | int | 24, 30 | `InactiveAccountDeletionJob` |
| `Distribution:Enabled` | bool | false | Master switch for automated posts (growth playbook section 5.1) |
| `Distribution:Channels:<ChannelName>:Enabled`, `Mode` (`Automatic`, `ManualQueue`), credentials | bool, string, secret | false, `Automatic` | Channels `X`, `Bluesky`, `Telegram`, `Discord` |
| `Distribution:PostTypes:<PostTypeName>:Enabled`, `RequiresApproval` | bool | false, false | Post types `DailyIndexClose`, `TopMovers`, `AllTimeExtreme`, `NewReleasePage`, `WeeklyRecap`, `EventChart` |
| `Distribution:MaximumPostsPerChannelPerDay`, `MinimumMinutesBetweenPosts`, `MaximumDelayMinutes`, `MaximumAttempts` | int | 6, 60, 120, 3 | Rate rules |
| `Distribution:QualityGate:MinimumPricedConstituentPercent`, `MinimumLiveMarketplaces`, `MaximumAbsoluteDailyChangePercent`, `ConfirmingCloses` | int | 90, 3, 8, 2 | Gate for the daily close and its posts (growth playbook section 3.1) |
| `Distribution:ControlBot:OwnerChatIdentifier` | string | none (secret) | The only chat allowed to send `/pause` and `/resume` |
| `Images:Mode` | string | `SteamHotLink` | `SteamHotLink`, `SelfHosted`, `Placeholder`; the kill switch for item images (data sources document section 2.2) |
| `Images:SteamBaseUrl`, `Images:Sizes` | string, list | Verify against one catalogue record | Host and size suffixes used by `IItemImageUrlProvider` |
| `ShareCards:MaximumConcurrentRenders`, `ShareCards:FontDirectory` | int, string | 2, `fonts` | Rasteriser (section 3.9) |
| `StyleGuide:Enabled` | bool | false; true in Development | Maps `/style-guide/` (design system section 10.1) |
| `Features:<FeatureName>` | bool | false until released | Flags: `Accounts`, `Alerts`, `Portfolios`, `InventoryValue`, `Billing`, `PublicApi`, `Embeds`, `CurrencySelector`, `InteractiveChart`, `Watchlists`, `Newsletter`, `ShareCards`, `Distribution` |
| `Notifications:Channels:<ChannelName>:Enabled` and credentials | bool, secret | false | Senders |
| `Authentication:Steam:ApplicationKey`, `Authentication:Google:ClientId`, `ClientSecret` | string | secret | Sign-in |
| `Security:ImageSources`, `Security:ContentSecurityPolicy:Additional*Sources` | list | Steam image hosts | Content security policy |
| `Owner:Key` | string | none (secret; from `OWNER_KEY`; `development-only` in `appsettings.Development.json`) | The key that opens `/owner/status/` (HOST-7, section 9.7) and authorises `/jobs/run` (section 4.1). With no key configured both return 404 |
| `Storage:GeneratedImagesDirectory`, `Storage:CatalogueDataDirectory`, `Storage:ConnectorDataDirectory` | string | `App_Data/generated-images`, `App_Data/catalogue-data`, `App_Data/connector-data` (relative to the content root) | Folders the application writes in the web space (section 9.2) |
| `DataProtection:KeysDirectory` | string | `App_Data/data-protection-keys` | Data protection keys, kept across publishes (section 9.2) |
| `Logging:Database:MinimumLevel`, `Logging:Database:QueueCapacity` | string, int | `Warning`, 1000 | The `application_log` logger provider (section 9.7) |
| `Content:Directory` | string | `content` (relative to the content root) | Markdown files read by `ContentMetadataImportJob` |
| `Analytics:PageViewCounter:Enabled` | bool | true | The first-party page-view counter (HOST-7, section 9.7) |
| `Analytics:PageViewCounter:FlushIntervalSeconds` | int | 60 | How often counted views are added to `visit_counters` |

## 9. Environments and delivery

There are two places the site runs: a developer's machine and production on the simply.com suite (MIN-3). There is no staging environment; unfinished features are hidden behind `Features:*` and `Jobs:*` switches, and a bad publish is fixed by reverting the commit. Staging is an upgrade (section 13).

### 9.1 Local development

```bash
docker compose -f infrastructure/compose.development.yaml up -d mysql      # MySQL 8.4 on localhost:3307 (TECH-9)
dotnet run --project site/src/VirtualEconomyIndex.Web -- --seed-sample-data   # applies migrations, loads the sample data, exits
dotnet run --project site/src/VirtualEconomyIndex.Web                      # http://localhost:5080: pages, /api/, /embed/; /jobs/run switched off
dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job ReferencePriceJob   # one run of one job, step after step until complete, then exit
Jobs__Enabled=true dotnet run --project site/src/VirtualEconomyIndex.Web   # then, in a second terminal:
curl "http://localhost:5080/jobs/run?key=development-only"               # one call of the job runner, exactly as the URL cron makes it
```

`appsettings.Development.json` holds the local connection string (`Server=localhost;Port=3307;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only`), `Jobs:Enabled: false`, `Owner:Key: development-only`, every connector disabled and `StyleGuide:Enabled: true`. Logs go to the console in Development. The application applies pending migrations at start (`DatabaseMigrator.RunAsync` from Data, under `GET_LOCK('<database>:migrations', 120)`), in every environment (HOST-5). `--migrate` applies migrations and exits; `--seed-sample-data` and `--run-job <Name>` are flags of the same Web host. `--run-job` takes the same lock as `/jobs/run`, ignores the schedule and `Jobs:Enabled`, and exits 0 (completed), 1 (failed), 2 (skipped because the lock is held) or 3 (unknown name). The Web project build runs the Tailwind standalone binary (TECH-5).

Docker is used only here and in continuous integration (Testcontainers), never in production (TECH-9).

### 9.2 Hosting at simply.com (HOST-1)

| Item | At launch |
|---|---|
| Host | simply.com Standard Suite, ASP variant: Windows Server, IIS 10, 2 cores, 1 GB memory shared by every site of the suite, 20 GB web space, one application pool |
| Application | `VirtualEconomyIndex.Web`, published self-contained for `win-x86` with the default in-process hosting model (`<AspNetCoreHostingModel>InProcess</AspNetCoreHostingModel>`, written explicitly; the arbitrage application is the suite's out-of-process one, HOST-1): the site runs inside the IIS worker process of the suite's one application pool; the CS Arbitrage application runs out of process beside it |
| Site root | the suite's web space for `virtualeconomyindex.com` (verify the folder name in the control panel); `www` is redirected by a rewrite rule in `web.config` (HOST-4) |
| `web.config` | generated by the publish, then completed by the publish workflow: `hostingModel="inprocess"`, the `www` rewrite rule, and the environment variables `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__VirtualEconomyIndex`, `Owner__Key` (section 9.5). IIS never serves `web.config` |
| Database | `virtualeconomyindex_com_db` on `mysql46.unoeuro.com` (TECH-3, HOST-8) |
| HTTPS | the control panel's Let's Encrypt certificate; IIS terminates TLS (HOST-2) |
| Scheduled call | the control panel's URL cron: `https://virtualeconomyindex.com/jobs/run?key=<Owner:Key>` every 5 minutes (section 4.1) |
| Process life | IIS starts the process at the first request, stops it after its idle timeout and recycles it when it chooses; the URL cron's call every 5 minutes usually keeps it warm. Nothing may depend on the process staying alive (section 4.1) |

**Folders the application writes.** Publishing replaces the application's files, so data the application writes lives under `App_Data/` in the site root, which the publish workflow never deletes and IIS never serves: `App_Data/data-protection-keys/` (`DataProtection:KeysDirectory`, so sign-in cookies survive publishes and recycles), `App_Data/catalogue-data/` (`Storage:CatalogueDataDirectory`, the last good catalogue copy), `App_Data/connector-data/` (`Storage:ConnectorDataDirectory`, one folder per connector for snapshots prepared in steps, section 5.1; the Scryfall files need about 1 GB of the 20 GB web space) and `App_Data/generated-images/` (`Storage:GeneratedImagesDirectory`, served under `/images/posts/`). Verify that the application pool's identity can write there.

**Memory.** The whole suite has 1 GB. The site keeps its in-process caches small (output cache 64 MB, section 3.3), jobs stream rows instead of loading tables (section 4.1), and share-card renders are limited to 2 at a time (section 3.9). `/owner/status/` shows the process's working set.

### 9.3 IIS configuration

Nothing of our own sits in front of the application; IIS and the control panel cover what a reverse proxy would:

| Need | Where |
|---|---|
| TLS certificate | simply.com control panel (Let's Encrypt) |
| `www` → apex, status 301 | rewrite rule in `web.config` (HOST-4) |
| Compression | IIS dynamic and static compression where the suite enables it, otherwise ASP.NET Core response compression for text types; verify on the first publish which is active, and never both |
| Client address | IIS gives it directly to the in-process application (`HttpContext.Connection.RemoteIpAddress`); forwarded headers are not trusted (section 3.8) |
| Access logs | the suite's IIS logs, which only the owner can view or download, in the simply.com control panel; the application cannot read them (decision SEO-8). Crawler statistics come from the crawler hit recorder (section 9.7) |

`/api/` and `/embed/` need no configuration of their own: they are routes of the one application (HOST-4). The CS Arbitrage application runs on its own subdomain of the same suite and is configured by its own plan (REPO-1).

### 9.4 GitHub Actions and publishing (HOST-5)

| Workflow | Trigger | Steps |
|---|---|---|
| `.github/workflows/build-and-test.yml` | every pull request and every push to `main` (always runs, so it can be the required check) | restore, `dotnet build -warnaserror`, unit and integration tests (Testcontainers MySQL on the runner's Docker), the Playwright smoke tests (section 12) |
| `.github/workflows/deploy.yml` | push to `main` and manual start (`workflow_dispatch`) | `concurrency: deploy`; the publish below |

The publish:

1. `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained` (the Tailwind build runs as part of it), and copy the repository's `content/` folder into the output.
2. Complete `web.config` in the output: the `www` rewrite rule and the environment variables of section 9.5, taken from GitHub secrets. The secrets never appear in the log.
3. Upload `app_offline.htm` to the site root by FTP over TLS. IIS then stops the application, so its files are no longer locked, and shows that page to visitors for the few seconds of the upload.
4. Upload the changed files. Never touch `App_Data/` (section 9.2).
5. Delete `app_offline.htm`. The next request starts the application, which applies pending migrations at start.
6. Call `GET https://virtualeconomyindex.com/health` until it answers 200, for at most two minutes. If it does not, the workflow fails and GitHub emails the owner.

A failed publish turns the workflow red. The fix is to revert the commit on `main`, which publishes the previous code the same way. While `app_offline.htm` is present the site answers 503 with that page; this short gap is accepted at launch. The FTP host, user and password are GitHub secrets (section 9.5). If GitHub Actions is down, the owner can publish the same way by hand from Visual Studio (FTP or Web Deploy, self-contained, `win-x86`).

**Migrations at start.** Migrations are expand-only: add tables, nullable columns and indexes; never rename or drop something the previous commit reads. Removal happens in a later pull request. Therefore a revert never needs a migration reverted, and migrations are never reverted. A migration must finish well within the ASP.NET Core Module's start-up time limit (`startupTimeLimit`, 120 seconds by default); a long data change belongs in a chunked job (section 4.1), not in a migration.

### 9.5 Secrets (names only)

At launch (MIN-5), all six are GitHub repository secrets; nothing secret is committed or kept anywhere else:

| Name | Purpose |
|---|---|
| `FTP_HOST`, `FTP_USER`, `FTP_PASSWORD` | The FTP over TLS upload of `deploy.yml` |
| `DATABASE_USER`, `DATABASE_PASSWORD` | Combined by `deploy.yml` with the server and database name into `ConnectionStrings__VirtualEconomyIndex` in the published `web.config` (TECH-3) |
| `OWNER_KEY` | Written as `Owner__Key` into the published `web.config`; opens `/owner/status/` and authorises `/jobs/run` (sections 4.1 and 9.7). The same value goes into the URL of the simply.com URL cron |

Added in the phase whose feature needs them (MIN-1), each as a GitHub secret that `deploy.yml` writes into `web.config` as an environment variable. Rule: every GitHub secret whose name contains a double underscore is written; the name is the configuration key in upper case (GitHub stores secret names in upper case, and .NET configuration keys ignore case), so `Connectors__CsFloat__ApiKey` is stored as the secret `CONNECTORS__CSFLOAT__APIKEY`. Adding a key therefore needs no change to the workflow (OPS-001). The keys: `Connectors__<Name>__ApiKey` and `Connectors__DMarket__ApiSecret` (phase 2 sources), `SearchConsole__ServiceAccountJson` (when `SearchConsoleInspectionJob` is switched on), `IndexNow__Key`, `Email__Resend__ApiKey` (or `Email__AmazonSimpleEmailService__…`), `Newsletter__UnsubscribeTokenSecret`, `Authentication__Steam__ApplicationKey`, `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `Notifications__Channels__<ChannelName>__…`, `Distribution__Channels__<ChannelName>__…`, `Distribution__ControlBot__OwnerChatIdentifier`, `Billing__<ProviderName>__…`, `Billing__WebhookSecret`. Removed: every Cloudflare, R2, Sentry, OpenTelemetry, staging, SSH and backup-encryption secret.

### 9.6 Backups and restore (HOST-6)

simply.com backs up the suite's web space and databases. Verify, in the first operations task, how often and for how long, and how a restore is requested (control panel or support), and write the answer into this section. Price history is the asset; the code is in GitHub. There is no backup script, no cron line and no dump folder of our own at launch. A weekly export of the price history to GitHub or another store is an upgrade (section 13).

Restore: restore the database from simply.com's backup into a new database of the suite (the suite has 5), point `ConnectionStrings__VirtualEconomyIndex` at it with a publish, let migrations run at start, then delete again every user listed in the `account_deletions` table of the database being replaced, when it is still readable (identifiers only; data sources document section 8.1). The operations task that verifies the backups restores one copy into a scratch database once, if simply.com allows it, and records the result in its completion note.

### 9.7 Monitoring and logs (HOST-7)

At launch there are three things to look at, and no outside service:

- **Logs.** There is no console to read on shared hosting. In Production, `Warning` and above (`Logging:Database:MinimumLevel`) are written to the `application_log` table by a small logger provider (`ApplicationLogLoggerProvider`, `Data/Composition/Hosting/`): each entry goes into a bounded in-memory queue (`Logging:Database:QueueCapacity`, 1,000; when full, the oldest entries are dropped and counted) and is written with a short parameterised `INSERT` outside the request that logged it; the queue is flushed when the application stops. The provider never logs its own failures to itself, and a failure to write (for example before the table exists) is swallowed and counted, never thrown. In Development the console is used instead. If the application cannot even start, the owner switches on the ASP.NET Core Module's `stdoutLogEnabled` in `web.config` for the diagnosis and off again afterwards. Rows are kept `Retention:ApplicationLogDays` (14) and deleted by `DataRetentionJob`. Logs never contain email addresses, tokens, keys or full client addresses.

  | Column of `application_log` | Type |
  |---|---|
  | `identifier` | `BIGINT`, auto-increment primary key |
  | `logged_at_utc` | `DATETIME(6)`, indexed |
  | `level` | `VARCHAR(16)` (`Warning`, `Error`, `Critical`) |
  | `category` | `VARCHAR(200)` |
  | `message` | `TEXT` |
  | `exception_text` | `TEXT` null |
  | `trace_identifier`, `job_name`, `connector_name` | `VARCHAR(100)` null |
  | `job_run_identifier` | `BIGINT` null |

  The migration belongs to workstream DAT; the table is not yet in `docs/07-data-model.md` and is added there with these columns.
- **`/health`** (section 3.8), called by the publish workflow after every upload.
- **`/owner/status/`** (`Web/Pages/Owner/Status/`). Without a valid owner cookie it shows one password field; a POST compares the value with `Owner:Key` in constant time, and on a match sets the cookie `owner-key` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/owner`, 30 days, holding an HMAC of the key, not the key) and redirects back. A wrong key counts against the `SignIn` limiter. The page is `noindex`, `private, no-store`, and shows, without JavaScript:

| Section of the page | Source | Shown as a warning | Shown as an error |
|---|---|---|---|
| Last `/jobs/run` call: time, duration, summary | `job_state` row `JobRunEndpoint` | no call for 2 call intervals (`Jobs:CallIntervalSeconds`) | no call for 3 call intervals |
| Every job: last step (start, duration, status, counts, summary), last completed run, pending work and backlog (`remaining_count`) | `job_runs`, `job_state` | 2 consecutive failures, or pending work for more than 1 hour | 3 consecutive failures, or not completed for 3 intervals |
| Connector health per connector | `connector_health` | no success for 3 intervals | no success for 12 intervals |
| Share of fresh summaries (seen within 6 hours) | `marketplace_listing_summaries` | under 80 percent | under 50 percent |
| Latest 20 warnings and errors | `application_log`, `job_runs.error_text` | — | — |
| Page views per day, last 14 days | `visit_counters` key `AllPageViews` | — | — |
| Database size per table | `information_schema.tables` | 70 percent of the plan's limit | 85 percent |
| Database facts: version, `@@local_infile`, connection limits, round-trip time of `SELECT 1` (section 2.4) | the database | — | — |
| Process: start time, working set | the process | working set over 400 MB | over 600 MB |
| Orphan report counts, Googlebot 5xx and 429 share (once those jobs run) | `link_graph_reports`, `crawler_hits_daily` | any orphan; 0.5 percent | 2 percent |

The owner looks at the page; nothing pages the owner at launch, except that a failed publish emails the owner through GitHub. Uptime monitoring and alerting are upgrades (section 13).

**Page-view counter.** `PageViewCounterMiddleware` (`Web/Features/Analytics/`), switched by `Analytics:PageViewCounter:Enabled`, counts every GET that returns HTML with status 200 on a public page, before the output cache so cache hits count too. Requests whose user agent contains a token of `CrawlerLogs:Crawlers:*:UserAgentToken` are not counted. Counts are held in memory per day and added every `Analytics:PageViewCounter:FlushIntervalSeconds` (60), and when the application stops, to `visit_counters` under the source key `AllPageViews` through `IVisitCounterWriter`; counts held at the moment of a crash or forced recycle are lost, which is accepted. No cookie, no address, no identifier, no third-party script. Google Search Console is the only outside measurement at launch.

**Crawler hit recorder (decision SEO-8).** simply.com shows the suite's IIS access log files to the owner in its control panel, for viewing or download, and never in the web space (support article https://www.simply.com/en/support/faq/php/333-php-error-messages-logs-and-log-files/, verified 2026-12-19), so the application records crawler requests itself. `CrawlerHitRecorderMiddleware` (`Web/Seo/CrawlerHits/`, task SEO-038), switched by `CrawlerLogs:Recorder:Enabled`, is an SEO middleware with order 55: inside the crawler request log (50) and outside the forced `X-Robots-Tag`, redirect, canonical path and entity-tag middleware, so 301, 304, 404 and 410 answers are recorded, and before the output cache, so cache hits are recorded too.

1. **On the request.** The user agent is classified against the one crawler list `CrawlerLogs:Crawlers:<CrawlerName>:UserAgentToken` (the first name in ordinal order whose token occurs in the user agent, compared ordinally and ignoring case; the rule of SEO-036). Any other request passes through untouched. For a crawler request the middleware measures the time around the rest of the pipeline, counts the bytes the application writes to the response body (before IIS compression), and puts one entry (time, crawler name, client address, path without query string, status code, milliseconds, bytes) into a bounded in-memory queue of `CrawlerLogs:Recorder:QueueCapacity` (10,000) entries; when the queue is full the entry is dropped and counted. The request never waits on the database or on a name lookup, and its response is unchanged.
2. **Flush.** As for the page-view counter there is no timer (TECH-4): the first crawler request after `CrawlerLogs:Recorder:FlushIntervalSeconds` (60) since the last flush starts one flush without awaiting it (only one runs at a time), and `IHostApplicationLifetime.ApplicationStopping` starts a last one and waits for it at most `ShutdownFlushSeconds` (5). A flush (a) takes the queued entries; (b) verifies each crawler and address pair by the crawler's `VerificationMethod`: `ReverseDns` (reverse lookup, the host name ends with one of `HostNameSuffixes`, and the forward lookup of that host name returns the address), `AddressRanges` (the address lies in a prefix of the JSON list at `AddressRangesUrl`, downloaded at most every `AddressRangesRefreshHours` (24), with a timeout of `AddressRangesDownloadTimeoutSeconds` (30), and kept in memory, the last good list staying in use when a download fails) or `None` (accepted as named). Results are cached in memory for `VerificationCacheMinutes` (1440), for at most `MaximumCachedAddresses` (10,000) pairs, keyed by a hash of the address with a salt chosen at process start. A lookup that fails or takes longer than `DnsTimeoutSeconds` (5) is not cached, and the hit is recorded as unverified. A hit that fails verification is recorded under the crawler name `Unverified`. The last flush at application stop makes no lookups: entries without a cached result are dropped and counted; (c) finds the page type of each distinct path by exact match on `page_index_states.url_path` (at most `MaximumPathsPerFlush` (5,000) paths per flush; any further path and any unknown path is `Other`); (d) aggregates per `(hit_date, crawler_name, page_type, status_code)`, with `hit_date` the Coordinated Universal Time date of the request: request count, bytes, and the median and 95th percentile (nearest rank) of the flush's response times; (e) adds the aggregates to `crawler_hits_daily` and moves `page_index_states.last_crawled_at_utc` forward to the newest verified `Googlebot` request per page, both through `ICrawlerHitWriter` (`Data/Writers/CrawlerHitWriter/`, task DAT-087) with multi-row `INSERT ... ON DUPLICATE KEY UPDATE` and set-based `UPDATE` statements of at most 1,000 rows (TECH-3). A failed write is logged at `Warning` and its aggregates are kept in memory for the next flush.
3. **Daily response times.** `crawler_hits_daily` keeps one row per day and key, so the daily median and 95th percentile are merged flush by flush: the stored median becomes the request-weighted mean of the stored and the new median, and the stored 95th percentile becomes the larger of the two. Both are approximations, accepted: for the usual right-skewed response times the merged median lies at or above the true median, so the weekly check of `IndexationWeeklyCheckJob` errs on the side of holding a cohort.
4. **Loss and privacy.** Entries held at a crash or a forced recycle are lost, which is accepted as for the page-view counter. The client address stays in process memory only until its entry is flushed (and, hashed, as a verification cache key); it is never logged, written to disk or stored, and neither is the user-agent string. Each flush logs the entries recorded per crawler, the unverified and dropped counts, and the number of paths resolved.

## 10. Performance and capacity

| Budget | Value |
|---|---|
| Output-cache hit, at the server | at most 20 ms |
| Output-cache miss, 95th percentile | item page 500 ms; list page 800 ms |
| SQL statements per uncached page | at most 8 |
| HTML, compressed | at most 60 KB |
| CSS / first-party script, compressed (TECH-6) | 30 KB / 100 KB (30 KB on every page plus the lazy chart) |
| Largest contentful paint / interaction to next paint / layout shift (build targets) | 1.8 s / 150 ms / 0.05 |

Load, assuming peak = 10 × average and crawler traffic equal to human traffic:

| Page views per month | Average per second | Requests per second at peak | Hosting |
|---|---|---|---|
| up to 100 thousand | 0.04 | under 1 | the simply.com suite: shared 2 cores, 1 GB (HOST-1) |
| 1 million | 0.4 | 4 to 8 | the suite with Cloudflare in front (section 13); measure memory and response times |
| 10 million | 4 | 40 to 80 | content delivery network in front, a server of our own and the database on its own server (section 13) |

**Why the shared database is acceptable at launch.** Most page views are output-cache hits and never touch the database. A miss runs at most 8 statements, each a primary-key read of `reference_prices`, `marketplace_listing_summaries` or rollups, and each read model is also cached in memory (section 3.2). The database is inside simply.com, close to the web server; its round-trip time is measured after the first publish (section 2.4). The jobs are batch work in bounded steps, where a few milliseconds per statement do not matter.

**Why steps are acceptable at launch.** At the launch catalogue size (DATA-2) one call of up to 240 seconds every 5 minutes is up to 48 minutes of work an hour. The jobs of section 4.2 need far less than that on a normal hour; the first catalogue import and backfills take several calls, which is accepted (TECH-4). `/owner/status/` shows when that stops being true (pending work for more than an hour, jobs not completed for 3 intervals).

**Trigger to move the database** to a larger database (section 13): any one of, measured for a week: the miss budget above is exceeded at the 95th percentile; the database reaches 70 percent of the plan's size limit; or the catalogue grows towards the full scale of DATA-2 (about 40 GB). **Trigger to move background work** to a small server of its own (section 13): jobs no longer fit in the steps, that is `ReferencePriceJob` or `HourlyRollupJob` have pending work at most calls for a week, or the budget is used up at most calls.

## 11. Security and privacy

| Threat | Mitigation |
|---|---|
| Direct attack on the host | The host, its firewall and its patches are simply.com's (shared hosting); there is no SSH and no server of our own. Publishing is FTP over TLS with credentials held only in GitHub secrets. The database is reached with the site's own user, from inside simply.com, with TLS where simply.com offers it (section 2.4). `/jobs/run` and `/owner/status/` need `Owner:Key` and answer 404 without it. An attack that the rate limits cannot absorb is the trigger for Cloudflare (section 13) |
| SQL injection | Entity Framework Core or parameterised SQL only; an analyser forbids string-built SQL |
| Cross-site scripting | Razor encoding; no `Html.Raw` except sanitised Markdown; strict content security policy |
| Cross-site request forgery | Anti-forgery on every POST; `SameSite=Lax` |
| Account takeover | No passwords; single-use hashed tokens; rate limits; security stamp |
| Cache poisoning or personal data in cache | No cookies or `Set-Cookie` on public routes; cache key ignores unknown query parameters only where canonical; test in section 12 |
| Abuse and scraping | Rate limits of section 3.8, API keys; Cloudflare's firewall is an upgrade (section 13) |
| Server-side request forgery | Outbound hosts come from configuration only; user-supplied webhook URLs must be HTTPS, resolve to public addresses, and are called with a 5-second timeout and no redirects |
| Leaked secrets | Secrets live only in GitHub secrets and in the published `web.config`, which IIS never serves; `gitleaks` in continuous integration; keys stored hashed. The owner key also appears in the URL cron's address and in the suite's IIS logs, which only the owner can read; it is changed if either leaks |
| Malicious webhook | Signature check, idempotency table |
| Supply chain | Central package versions, lock files, Dependabot weekly for NuGet and Actions; actions pinned to commit hashes; the self-contained publish carries its own .NET runtime, so a runtime security update arrives with the next publish after the SDK version in `global.json` is raised |

Personal data:

| Data | Table | Retention |
|---|---|---|
| Email, display name, Steam identifier, Google subject | `users`, `user_external_logins` | until account deletion |
| Notification targets (chat identifiers, push subscriptions, webhook URLs) | `notification_channels` | until removed or account deletion |
| Watchlists, alerts, portfolios | their tables | until account deletion |
| Subscription and provider customer identifier | `subscriptions` | kept with the user reference removed after deletion, for bookkeeping |
| Client address | the suite's IIS logs, which only the owner can read in the simply.com control panel (kept as long as simply.com keeps them; verify); the crawler hit recorder holds the address of a crawler request in process memory until its flush and a salted hash of it as a verification cache key, and never stores or logs it (section 9.7); `affiliate_clicks` and `inventory_imports` store a daily-salted hash; `affiliate_clicks` also stores a country code and a device class, never the address or the user agent | logs as long as simply.com keeps them; clicks 24 months (data sources document section 8.1) |
| Inventory contents | `inventory_imports`, `portfolio_holdings` | anonymous results 24 hours; otherwise until the inventory is disconnected or the account deleted |
| Public value card | `portfolios.share_token`, `share_card_snapshot` | until revoked or account deletion; the page then answers 404 at once |
| Newsletter address and proof of consent | `newsletter_subscriptions` | until unsubscribed, then 2 years as proof |
| Deleted account identifiers | `account_deletions` | 400 days (identifiers only) |
| API usage | `api_usage_counters` | 24 months |

`/account/export/` returns one JSON file with every row that references the user. `/account/delete/` (confirmed by re-authentication) deletes the user and all dependent rows in one transaction, inserts an `account_deletions` row, anonymises `subscriptions`, and enqueues a confirmation email. Accounts unused for 24 months are deleted the same way by `InactiveAccountDeletionJob` after a warning email 30 days before. The first-party page-view counter (section 9.7) sets no cookie and stores no address; no consent banner is needed until advertising or Google Analytics is enabled (MON-6).

## 12. Testing strategy

| Level | What | Where |
|---|---|---|
| Unit (xUnit) | Fee and index mathematics, slug generation, calculators, reference-price rule, change detection, connector parsing from fixtures, rate-limit handler, page model logic with fake queries, options validation, architecture rules | `tests/<Project>.Tests`, no database, no network |
| Integration (xUnit + Testcontainers, `mysql:8.4`) | Migrations apply to an empty database; every query against seeded data; bulk writer and write-on-change; rollup jobs and the batched retention delete of `DataRetentionJob`; `/health`, the owner-key check of `/owner/status/` and of `/jobs/run`; the job runner's due rules, budget, lock and abandoned-step handling; `WebApplicationFactory` tests per page: status code, canonical, robots, no `Set-Cookie`, cache headers, required content; API envelope and limits | trait `Category=Integration` |
| End-to-end smoke (Playwright) | A short smoke suite, not a full end-to-end suite (TECH-8): at launch the home page, one item page and one tool, each loaded with JavaScript on and off, checking status, title, one price with its source and no console error. A page task adds one smoke test for its page; a feature with a browser flow (sign-in, alerts, currency selector) adds one test for that flow in its own task | `tests/VirtualEconomyIndex.EndToEnd`, trait `Category=EndToEnd`, run against `dotnet run` of Web with the sample data |

Fixtures: `DatabaseFixture` starts one MySQL container per test assembly, applies migrations once and loads the sample data set (data model section 5); `ResetAsync` truncates non-reference tables between test classes. Time is injected with `TimeProvider`; tests use `FakeTimeProvider`. Connector fixtures are described in section 5.3.

Commands every task runs before opening its pull request (TECH-8):

```bash
dotnet build site/VirtualEconomyIndex.slnx -warnaserror
dotnet test  site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"
dotnet test  site/tests/VirtualEconomyIndex.EndToEnd        # only for tasks that change pages
```

Continuous integration budget for a pull request: 10 minutes in total (build 2, unit 1, integration 4, end-to-end smoke 3). A test slower than 5 seconds needs a comment saying why.

## 13. Upgrade paths, switched on only by a measured problem (MIN-6)

None of these is set up before its signal is measured and written down in the pull request that switches it on (MIN-1). Each is a task of its own when needed. Names that were removed from this document come back with their upgrade.

| Upgrade | Signal that switches it on | Steps |
|---|---|---|
| Cloudflare in front (free plan) | An attack or abusive traffic the rate limits cannot absorb; or the output cache can no longer keep the 95th percentile inside the budget of section 10; or traffic towards 1 million page views a month; or recycles of the 1 GB suite make cold pages common | Move the domain's name servers to Cloudflare (or proxy the existing records at simply.com). Add one cache rule: GET or HEAD, path not under `/account/`, `/owner/`, `/search/`, `/health`, `/jobs/`, `/go/`, `/share/`, `/webhooks/`, `/api/` → cache, respect origin headers, ignore cookies. Bring back `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken`, `CacheInvalidationJob` (sends tags with `purges_edge = 1`, batches of 30) and a purge after each publish. Read the client address from `CF-Connecting-IP` (trusted only from Cloudflare's published ranges) and `country_code` from `CF-IPCountry`. Verify tag purge on the free plan and that the URL cron still reaches `/jobs/run` |
| A small separate server for background work | Jobs no longer fit in the steps: for a week, `ReferencePriceJob` or `HourlyRollupJob` has pending work at most calls, or the call budget is used up at most calls, or a job needs a process that stays alive (for example a long-polling bot) | One small Linux server running the same application with `Jobs:Enabled=true` and a loop or timer that calls the job runner directly (the step interface stays; steps just come back to back), against the same database; set `Jobs:Enabled=false` on the suite and remove the URL cron. No job code changes, because jobs are already bounded steps with saved state and a lock. Bring back the deployment for that server (Docker Compose or a service unit) as its own task |
| Larger database | The trigger of section 10 | First a larger simply.com database plan if one exists; then MySQL on a server of our own. Export, import, change the database secrets, publish. Table partitioning needs a database of our own (next row) |
| Table partitioning | `DataRetentionJob` needs more than 30 minutes of steps a day, or its deletes slow page queries, or the price tables pass about 20 GB | Partition `price_observations` by day and the rollup tables by month (`PARTITION BY RANGE COLUMNS`), drop foreign keys on them, bring back `PartitionMaintenanceJob` and `Partitioning:DaysCreatedAhead`, `Partitioning:MonthsCreatedAhead`; retention becomes a partition drop. Needs a database server of our own (data model section 3) |
| Staging | A second developer, or two bad publishes in a month that a pull-request check could not have caught | A second site in the suite (or a subdomain) with its own database, every connector disabled, behind basic authentication at a `staging` host name with `noindex`; `deploy.yml` publishes there first and checks `/health` before publishing to production |
| Error tracking (Sentry) | Errors happen that the owner finds only by reading `application_log` on `/owner/status/`, more than once a week; or the logger provider drops entries | Add the package (`packages: yes`), `Sentry:Dsn` from a secret, scrub email addresses, Steam identifiers and addresses; add Sentry to the processors list (data sources document section 8.5). `application_log` stays as the fallback |
| Uptime monitoring | An outage the owner learned about from a visitor, a URL cron that stopped without anyone noticing, or paid subscribers exist | An external checker of `/health`, the home page and one item page every 60 seconds, alerting by email; optionally a heartbeat check that the newest `/jobs/run` call is recent |
| External backups | Paid subscribers exist, or the price archive is older than 3 months, or simply.com has an incident, or its backup retention (section 9.6) turns out too short | A weekly chunked export job that writes the price history and the daily closes, compressed, to a private GitHub repository or object storage in the European Union; keep 12 weekly and 12 monthly copies; add the provider to the processors list |
