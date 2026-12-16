# Architecture

Date: 2026-12-16. This document agrees with `docs/01-decisions.md`; decision identifiers are cited in brackets. The schema and the named read models are in `docs/07-data-model.md`. Payment provider details are in `docs/05-monetisation-plan.md`.

Conventions used here:

- "Verify" marks a fact not confirmed on a primary source. The first task that depends on it confirms it and records the result in its completion note.
- All times are Coordinated Universal Time (suffix `Utc` in identifiers). All intervals are seconds unless stated.
- Names imposed by a third party (`Id` on ASP.NET Core Identity classes, the environment variable names of section 9.5) are exempt from TECH-14. Everything we name ourselves is written in full.
- Minimal first (MIN-1 to MIN-6). This document describes what runs at launch. Anything heavier (a content delivery network, a separate database server, staging, error tracking, uptime monitoring, off-server backups, a separate worker process) is in section 13 with the measured problem that switches it on. Nothing in section 13 is built before its trigger.

## 1. System overview

```
        Visitors, crawlers, API clients
                     |
                     |  DNS at simply.com: A records @ and www -> the server (HOST-3)
                     v
+--------------------------------------------------------------------------------+
| One small Linux server, Docker Compose, infrastructure/compose.yaml (HOST-1)   |
|                                                                                |
|  caddy  (ports 80/443, automatic TLS, access log)                              |
|    |                                                                           |
|    +--> site       VirtualEconomyIndex.Web, port 8080, one process:            |
|    |                 Razor Pages                                               |
|    |                 /api/v1/... and /embed/... (Api class library)            |
|    |                 hosted background jobs (Worker class library, TECH-4)     |
|    |                 in-process output cache                                   |
|    |                                                                           |
|    +--> arbitrage  owned by the CS Arbitrage plan (REPO-1)                     |
|                                                                                |
|  cron: nightly mysqldump to the server's disk, 14 copies (HOST-6)              |
+-------+------------------------------------+-----------------------------------+
        | MySQL protocol                     | outbound HTTPS
        v                                    v
  MySQL 8.4 at simply.com              Marketplace APIs, ByMykel catalogue files,
  database virtualeconomyindex         Google Search Console, IndexNow; later:
  (TECH-3, HOST-8; fallback: a         European Central Bank, email provider,
  mysql service in the same            Telegram, Discord, payment provider
  Compose file)
```

There is one application process. Pages, API endpoints and jobs share the process and the database; they never call each other over HTTP. The one exception is `LinkGraphJob` (section 4.2), which reads rendered public pages over the loopback address the way a crawler would. Only jobs call marketplaces. Only page handlers under `/account/` and `/owner/` handle accounts and owner access. Exactly one `site` container runs at a time, so every job runs in one instance only (section 4.1).

**Page view, output-cache hit.** Browser → Caddy → `site`. Middleware order: forwarded headers, trailing-slash and lowercase redirect, redirect table lookup, rate limiter, security headers, page-view counter (section 9.7), output cache. The stored response is returned (budget 20 ms). The database is not contacted.

**Page view, output-cache miss.** As above, then routing and the page. The page model calls one or more read-model queries (each cached in memory), renders, and the response is stored in the output cache with its tags and returned with normal `Cache-Control` and `ETag` headers (section 3.3), which browsers use and a future content delivery network would use (section 13).

**Marketplace to rendered page.**

1. `ConnectorPollingJob` calls the marketplace through the connector's rate-limited `HttpClient`.
2. The connector yields `MarketplaceObservation` records.
3. The pipeline matches each record to an `item_variants` row by market hash name, converts the price to United States dollars when needed, rejects an observation more than 10 times away from the last reference price (PROD-4), and compares with `marketplace_listing_summaries`.
4. Changed rows are bulk-inserted into `price_observations` with `MySqlBulkCopy`; summaries are upserted (DATA-2).
5. `ReferencePriceJob` recomputes `reference_prices` for changed variants and writes `cache_invalidation_events`.
6. `HourlyRollupJob` and `DailyRollupJob` build the history tables; index (hourly, PROD-3), movers and capitalisation jobs read reference prices.
7. `CacheInvalidationListener` reads `cache_invalidation_events` every 15 seconds and evicts matching tags from the in-process output cache. The next request re-renders.

Worst-case delay from marketplace change to visitor: polling interval + 300 (reference price) + 15 (eviction) + the browser's `max-age` (at most 60 on price pages).

## 2. Solution structure

### 2.1 Projects and dependency rules

All projects are under `site/src/`. A reference not in this table is forbidden; `VirtualEconomyIndex.Domain.Tests` contains an architecture test that fails the build on a forbidden reference.

| Project | Responsibility | May reference |
|---|---|---|
| `VirtualEconomyIndex.Domain` | Entities, value objects, enumerations, fee mathematics, index mathematics, slug generation, calculators. Pure C#; no packages | nothing |
| `VirtualEconomyIndex.Data` | `VirtualEconomyIndexDbContext`, entity configurations, migrations, read-model queries, bulk writers, the migrator, the composition contracts of section 2.3 | Domain |
| `VirtualEconomyIndex.Ingestion` | Marketplace connectors, catalogue and exchange-rate source clients. Fetch and normalise only; never touches the database context | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Notifications` | Senders for email, Telegram, Discord and web push; message templates | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Worker` | Class library, no `Program.cs`: the job scheduler (a hosted service) and all jobs. Loaded by Web through module scanning (TECH-4) | Domain, Data, Ingestion, Notifications |
| `VirtualEconomyIndex.Api` | Class library, no `Program.cs`: public data endpoints under `/api/` and embeds under `/embed/`, mapped by Web through `IEndpointModule` (HOST-4) | Domain, Data |
| `VirtualEconomyIndex.Web` | The one deployable application and the only `Program.cs`: Razor Pages, accounts, owner pages, billing webhook; hosts the Api endpoints and the Worker jobs | Domain, Data, Api, Worker. The references to Api and Worker exist only so their assemblies ship with Web and are found by module scanning (section 2.3); Web code never names an Api or Worker type |
| `tests/<Project>.Tests` | Tests for one project | that project and what it references |
| `tests/VirtualEconomyIndex.EndToEnd` | Playwright tests against a running site | none (drives HTTP) |

### 2.2 Folder convention

One feature is one folder. A task creates or edits files only inside its own feature folder.

| Project | Folders |
|---|---|
| Domain | `Catalogue/`, `Pricing/`, `Fees/`, `Indexes/`, `Slugs/`, `Accounts/`, `Calculators/<CalculatorName>/` |
| Data | `Composition/`, `Context/`, `Configurations/<Area>/` (one `IEntityTypeConfiguration` class per entity), `Migrations/`, `Queries/<Area>/` (one query interface, one implementation and its read-model records per file set), `Writers/`, `Seeding/`, `Imaging/` (the rasteriser of section 3.9) |
| Ingestion | `Shared/` (HTTP client helper, rate limiter handler, recorded-response handler), `Connectors/<ConnectorName>/`, `Catalogue/<GameName>/`, `ExchangeRates/` |
| Notifications | `Shared/`, `Channels/<ChannelName>/`, `Templates/<TemplateName>/` |
| Worker | `Scheduling/` (scheduler, job runner), `Jobs/<JobName>/`, `Distribution/` (GRO workstream) |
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

**Background job** — `VirtualEconomyIndex.Worker/Scheduling/IBackgroundJob.cs`.

```csharp
public interface IBackgroundJob
{
    string Name { get; }   // configuration section Jobs:<Name>
    Task<JobResult> ExecuteAsync(JobContext context, CancellationToken cancellationToken);
}
public sealed record JobContext(long JobRunIdentifier, DateTime StartedAtUtc, DateTime? PreviousSuccessStartedAtUtc);
public sealed record JobResult(int ProcessedCount, int FailedCount, string Summary);

public interface IBackgroundJobSource   // for jobs created from data, for example one per connector
{
    IEnumerable<IBackgroundJob> CreateJobs();
}
```

A job class is registered by its feature module with `services.AddBackgroundJob<TJob>()` (scoped). The scheduler (`Worker/Scheduling/`) is a `BackgroundService` that the Worker module registers only when `Jobs:Enabled` is true (TECH-4). It resolves all `IBackgroundJob` and `IBackgroundJobSource` services, and starts one `PeriodicTimer` loop per job inside the web process. The schedule is read from `Jobs:<Name>` (section 8); a job with no configuration section stops the application at start with a clear error.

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

- Oracle's provider uses the `MySql.Data` driver. Bulk writes still use `MySqlBulkCopy` from **`MySqlConnector`** (TECH-3). Both drivers are in the process: Entity Framework Core through `MySql.Data`; everything in `Data/Writers/` and raw-SQL jobs through `MySqlConnector`. Both read `ConnectionStrings:VirtualEconomyIndex`; use only connection-string keys both drivers accept. `MySqlBulkCopy` needs `AllowLoadLocalInfile=true` and the server setting `local_infile=ON`.
- The production database is a MySQL database at simply.com reached over the network (TECH-3, HOST-8). Verify in the first foundation task, from the server: that remote access is allowed, the MySQL version (8.4 expected), that `local_infile` is on, that the connection can use TLS, the round-trip time of a simple query, and the size limit of the plan. If remote access, `local_infile` or the round-trip time (budget: 95th percentile under 20 ms) fails, the site uses the container fallback of TECH-3 (section 9.2) and records why in the completion note. Server-level settings (buffer pool, `ngram_token_size`, time zone) cannot be changed on the shared database; the application therefore sets the session time zone to `+00:00` on every connection and relies on the default `ngram_token_size` of 2.
- The first foundation task verifies, against a MySQL 8.4 container: (a) migrations apply, including the migration lock introduced in Entity Framework Core 9; (b) ASP.NET Core Identity stores work with `long` keys; (c) the `snake_case` naming convention of the data model works; (d) `MySqlBulkCopy` ignores duplicate keys (`ConflictOption.Ignore`); (e) both drivers accept the one connection string. If (a) to (c) fail, the fallback is `Microting.EntityFrameworkCore.MySql` 10.x, a maintained fork of Pomelo on `MySqlConnector` (one driver only); that switch is a change to TECH-3.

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

Policies are named constants in `Seo/OutputCachePolicyNames.cs`, configured from `Caching:Policies:<Name>`, and applied with `[OutputCache(PolicyName = …)]`. The output cache is in-memory, size limit 256 MB, maximum body 1 MB.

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
| none | `/account/`, `/owner/`, `/search/`, `/health`, `/go/`, `/share/` | not cached | `private, no-store` | |

A 404 is sent with `public, s-maxage=60`; a 5xx with `no-store`. Responses carry `ETag` (hash of body) and answer conditional requests with 304. Maintenance returns 503 with `Retry-After`.

The output cache in the process is the only server cache at launch (HOST-2). The `Cache-Control` values above are still sent exactly as listed: `max-age` lets browsers reuse a page, and `s-maxage` and `stale-while-revalidate` cost nothing today and make the content delivery network of section 13 a configuration change. Because the output cache lives in the process, it is empty after every deploy; the first request per page re-renders.

### 3.4 Invalidation

- Producers (jobs) insert rows into `cache_invalidation_events` (`tag`, `purges_edge`).
- `ReferencePriceJob` writes one `item:{itemIdentifier}` row per changed item when at most `Caching:MaximumItemTagsPerRun` (500) items changed, otherwise one `prices:{gameIdentifier}` row.
- `CacheInvalidationListener` (hosted service in the web process): every 15 seconds it reads events with an identifier above the last seen one and calls `IOutputCacheStore.EvictByTagAsync` and `HybridCache.RemoveByTagAsync`. The table is kept, rather than evicting directly, so that producers stay independent of the cache and the same events can drive an edge purge later.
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

The cookie grants nothing: it only hides advertising, and the server never reads it. A visitor who sets it by hand sees no advertising, which is accepted. Entitlement-gated data (history beyond 90 days, CSV export) is served only from `/account/data/…` endpoints that check entitlements on the server (MON-1, MON-2).

### 3.7 Currency, localisation, errors

- **Currency (URL-3).** HTML and structured data are in United States dollars: `<data class="price" value="12.34">$12.34</data>`. `currency.js` reads the client-set cookie `display-currency` (ISO 4217 code, one year; the theme uses the client-set cookies `theme` and `change-palette` in the same way, `docs/09-interface-design-system.md` section 9.5), fetches `/data/exchange-rates.json` (public, 3600 seconds) and rewrites the text of `.price` elements. The server never reads this cookie.
- **Localisation (TECH-12).** `AddLocalization(ResourcesPath = "Resources")`; one `.resx` per page or component at the mirrored path (`Resources/Pages/Items/Item.resx`); no literal interface text in `.cshtml`. Supported cultures: `en`. Numbers and dates are formatted with `en-US`. `Resources/Shared.resx` is owned by the design-system workstream; page tasks do not edit it.
- **Errors.** `UseStatusCodePagesWithReExecute("/errors/{0}/")` and `UseExceptionHandler("/errors/500/")`. Error pages are `noindex`, keep the status code, and offer search and hub links.

### 3.8 Rate limiting, security, health

Client address comes from `X-Forwarded-For` as set by Caddy, through `ForwardedHeadersMiddleware` with Caddy's container network as the only known proxy; the header is ignored on any other connection.

| Limiter (`RateLimiting:<Name>`) | Scope | Default |
|---|---|---|
| `Pages` | per address, all page requests | 120 per minute |
| `Search` | per address | 30 per minute |
| `SignIn` | per address, sign-in starts and owner-key attempts on `/owner/status/` | 10 per 15 minutes |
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

Additional sources for advertising and consent come from `Security:ContentSecurityPolicy:Additional*Sources` and are added only when `Advertising:Enabled` is true.

Anti-forgery: every POST under `/account/` validates the anti-forgery token (form field, or header `RequestVerificationToken` taken from `state.json`). `/webhooks/…` is exempt and validates a provider signature instead.

Health (HOST-7): `GET /health` answers 200 with `Healthy` when the process is up, the database answers within 2 seconds and migrations are applied, otherwise 503. It is exempt from the trailing-slash rule (like `/robots.txt` and `/sitemap.xml`), is not rate limited, and is used by the Compose health check and by `deploy.sh` (section 9.4).

### 3.9 Share cards and the rasteriser

The share card is a PNG of 1200 by 630 pixels, always in the dark theme, with the layout of `docs/09-interface-design-system.md` section 4.11. It is the `og:image` of item, case and index pages and the image of the public inventory value card.

**Rasteriser.** The server builds the card as an SVG document from the template in `Web/Components/ShareCard/` and turns it into a PNG with **`Svg.Skia`** (MIT licence), which draws SVG with **`SkiaSharp`**; the native library for the Linux containers comes from the package `SkiaSharp.NativeAssets.Linux.NoDependencies`, so the container image needs no extra system libraries. Verify, in the task that adds the packages (`packages: yes`): the package versions that run on `net10.0` in the `mcr.microsoft.com/dotnet/aspnet:10.0` image; that the card's text renders with the bundled fonts (weight 600, tabular figures); and render time and memory against the budget below. No headless browser is used, and no system fonts: the two font files of the design system are loaded from `ShareCards:FontDirectory` into a private font collection at start.

The contract lives in `VirtualEconomyIndex.Data/Imaging/` because pages (Web) and jobs (Worker) both draw images and Data is the one project both reference that may carry packages:

```csharp
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);
}
```

The distribution jobs use the same service for the chart images of automated posts (1200 by 675, and 1080 by 1920 for the weekly recap; growth playbook section 5.1) and write them to the `generated-images` volume of the `site` container, which the site serves under `/images/posts/`.

| Route | Returns |
|---|---|
| `GET /images/share-cards/{gameSlug}/items/{itemSlug}.png` | card of an item (reference price of the default variant) |
| `GET /images/share-cards/{gameSlug}/cases/{containerSlug}.png` | card of a case |
| `GET /images/share-cards/indexes/{indexSlug}.png` | card of an index, value with two decimals |
| `GET /share/{shareToken}/card.png` | inventory value card from `portfolios.share_card_snapshot`; 404 when `is_share_enabled` is 0; `no-store` |

Rules: the three public card routes use the output-cache policy `ShareCard` (86400 seconds, the "cached for 24 hours" of the search playbook section 3.7); a card is rendered at most once a day per page and is not evicted by price changes. They return 404 for a `Hidden` page. At most `ShareCards:MaximumConcurrentRenders` (2) renders run at once; further requests wait up to 5 seconds and then receive the static card. Budget per render: 150 ms and 40 MB. Cards carry no item art (data sources document section 2.2). While `Features:ShareCards` is false, `PageMetadata` points `og:image` at the static `/images/social-default.png` and the card routes return 404.

`/share/{shareToken}/` is a Razor Page with the card image, the figures as text and a "Value your own inventory" button. It is `noindex, nofollow`, never cached, and returns 404 the moment the owner revokes the card or deletes the account.

## 4. Worker

### 4.1 Job runner rules

- Jobs are hosted services inside the web process (TECH-4). There is no separate worker process, container or image. `Jobs:Enabled` (bool; `true` in production, `false` in `appsettings.Development.json`) is the master switch: when false the scheduler is not registered and no job runs, while `--run-job <Name>` (section 9.1) still runs one job once. `Jobs:<Name>:Enabled` switches one job.
- One instance only. Production runs exactly one `site` container (HOST-1), so each job runs in one place. The MySQL lock below still guards the seconds of overlap while a deploy replaces the container.
- Schedule per job from `Jobs:<Name>`: `Enabled`, `IntervalSeconds` or `DailyAtUtc` (`HH:mm`), `TimeoutSeconds`, `StartupDelaySeconds`. A job with `DailyAtUtc` may also set `DaysOfWeek` (list of day names; weekly jobs) or `DayOfMonth` (1 to 28; monthly jobs); without them it runs every day. A run never overlaps itself: the next tick waits.
- Before each run the runner takes the MySQL lock `GET_LOCK('job:<Name>', 0)`; if it is held the run is skipped.
- The runner inserts a `job_runs` row at start and updates it at the end with status, counts, summary and error text. Exceptions are caught and logged, the error text is kept in `job_runs` for `/owner/status/` (section 9.7), and the loop continues. A failing job never stops the web process.
- Every job logs at start (name, run identifier), at end (duration, processed, failed) and the job-specific counts below. After 3 consecutive failures the runner logs at `Critical`.
- Every job is idempotent: running it twice with the same input leaves the same rows.

### 4.2 Jobs

| Job (`Jobs:<Name>`) | Default schedule | Reads → writes | Idempotency rule | On failure; must log |
|---|---|---|---|---|
| `CatalogueImportJob` | 21600 (every 6 hours, data sources document section 2.1); also at start when `items` is empty | catalogue source files → `items`, `item_variants`, `containers`, `collections`, `rarities`, `slugs` | Upsert by `(game, source_key)`; never deletes; never changes a slug | Keep previous catalogue; abort if the source has over 2 percent fewer entries. Logs added, changed, unchanged |
| `ConnectorPollingJob:<ConnectorName>` | `Connectors:<ConnectorName>:PollingIntervalSeconds` | connector → `price_observations`, `marketplace_listing_summaries`, `connector_health` | Write on change; primary key `(variant, marketplace, observed_at_utc)` with duplicates ignored | Nothing written for a failed poll; health row updated. Logs fetched, matched, unmatched, changed, HTTP status counts |
| `ExchangeRateImportJob` | daily 15:30 (16:30 Central European Time, after the bank publishes; data sources document section 2.11); at first start with an empty table it loads the 90-day file. `Enabled: false` until the currency selector ships (DATA-7); prices are stored and shown in dollars until then | European Central Bank daily file → `exchange_rates` (DATA-7) | Upsert by `(currency, rate_date)` | Keep last rates; error when newest rate is older than 4 days. Logs rate date |
| `ExchangeRateSecondImportJob` | daily 17:30 (18:30 Central European Time; the second fetch of data sources document section 2.11, for days when the bank publishes late); switched on together with `ExchangeRateImportJob` | same file → `exchange_rates`; the same class as `ExchangeRateImportJob`, registered a second time under this name | Upsert by `(currency, rate_date)`; a no-operation when the first fetch already stored the day's rates | Same. Logs rate date and whether anything changed |
| `HourlyRollupJob` | 600 | `price_observations` → `price_rollups_hourly`, `reference_price_hourly` | Recompute every hour bucket from the previous success minus 1 hour; `INSERT … ON DUPLICATE KEY UPDATE` | Retry next tick. Logs buckets, rows |
| `DailyRollupJob` | 3600 | hourly rollups → `price_rollups_daily`, `reference_price_daily` | Recompute the current and previous day | Same |
| `ReferencePriceJob` | 300 | `marketplace_listing_summaries` changed since last success → `reference_prices`, `cache_invalidation_events` | Deterministic from summaries; upsert by variant | Retry next tick. Logs variants recomputed, changed |
| `ContainerValuationJob` | 900 | `reference_prices`, container contents → `container_valuation_daily` | Upsert by `(container, date)` | Retry. Logs containers valued, skipped for missing prices |
| `IndexCalculationJob` | 3600 (hourly, PROD-3; `GameUpdates:EventMode:IndexIntervalSeconds`, 900, while an event mode window is open) | `reference_prices`, `index_constituents` → `index_values` (granularity `Hourly`, the indicative value), `indexes.current_value`, both rounded to two decimals | Upsert by `(index, granularity, period_start_utc)` with hourly buckets; a run inside the same hour overwrites that hour's row | Retry; value is not published when under 90 percent of weight has a fresh price. Logs value, coverage |
| `IndexDailyCloseJob` | daily 00:10 | as above → `index_values` (daily; the close of the day that ended at 00:00, from the last valid price of each constituent before 00:00, to two decimals; PROD-3), rebalances `index_constituents` on `RebalanceDayOfMonth`. The close is stored with `is_final = 1` when the quality gate `Distribution:QualityGate:*` passes, otherwise as provisional until the owner approves | Upsert by date; rebalance keyed by effective date | `Critical`; rerun manually. Logs close, change, gate result |
| `MoversJob` | 3600 (product specification section 3.9) | `reference_prices`, `reference_price_daily` → `movers_snapshots` | Replace the snapshot per `(game, window, direction)` in one transaction | Keep previous snapshot |
| `MarketCapitalisationJob` | 3600; the first run after 00:00 also writes the daily close | `reference_prices`, summaries → `market_capitalisation_snapshots` | Upsert by `(scope, snapshot_at_utc)` | Retry |
| `IndexStateEvaluationJob` | daily 05:00 | catalogue, summaries, history → `page_index_states` (including `data_quality_failed_since_date`), `release_cohorts`. Fills an open cohort in `release_priority` order (from `DemandScoreJob`), admits release-day pages of a `game_updates` row up to `IndexationGate:MaximumReleaseDayPages`, leaves a page `NoIndex` while its `inbound_link_count` is below `LinkGraph:MinimumInboundLinks` or `pruned_at_utc` is set, and opens the next cohort only when the newest `indexation_checks` rows say `OpenNextCohort` | State is a pure function of data, rules and cohort state; a released page is never reverted to `Hidden` | Keep states. Logs counts per state and type, cohort fill |
| `SearchConsoleInspectionJob` | daily 06:00 | Search Console URL Inspection API → `page_index_states.search_engine_*`, `release_cohorts.indexed_share` | Upsert by page | Skip the day. Verify quota (believed 2,000 per day). Logs inspected, indexed share |
| `SitemapAssignmentJob` | daily 05:30 | `page_index_states` → `sitemap_file_name`, `content_changed_at_utc` | A page keeps its file once assigned; a file holds at most 10,000 (SEO-5) | Keep assignment |
| `IndexNowSubmissionJob` | 900 | pages with `content_changed_at_utc` after `index_now_submitted_at_utc`, at most once per page per day → IndexNow | Marks submitted only after HTTP 200 or 202 | Retry next tick. Logs submitted count |
| `SearchDocumentRefreshJob` | daily 04:30 | catalogue, content → `search_documents` | Upsert by `(document_type, entity_identifier)` | Keep previous |
| `ContentMetadataImportJob` | at start, then 3600 | `/app/content/**/*.md` front matter → `content_pages` | Upsert by path; hash comparison | Keep previous. Logs files read, changed, invalid |
| `AlertEvaluationJob` | 300 | `alerts`, `reference_prices`, summaries → `alert_events`, `notification_outbox` | Unique `(alert, trigger_bucket_utc)`; outbox deduplication key | Retry. Logs alerts evaluated, triggered |
| `NotificationDispatchJob` | 15 | `notification_outbox` → senders | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a row is sent at most once per attempt | Backoff 60, 300, 1800, 7200 seconds; `Failed` after 5 attempts |
| `PortfolioValuationJob` | daily 00:30 | `portfolio_holdings`, `reference_price_daily` → `portfolio_valuation_daily` | Upsert by `(portfolio, date)` | Retry next day covers gaps of up to 7 days |
| `MarketplaceConfigurationSyncJob` | at start | `Connectors:*`, `Marketplaces:*` → `marketplaces` rows (created when absent; switches updated); `Indexes:Definitions` → `indexes` rows | Upsert by `connector_name` and `configuration_key` | Stop the application at start (configuration error) |
| `DataRetentionJob` | daily 03:30 | deletes expired rows per `Retention:*`: the price tables of DATA-2 (`price_observations` older than `Retention:RawObservationDays`, 14; `price_rollups_hourly` and `reference_price_hourly` older than `Retention:HourlyRollupDays`, 90; data model section 3), and expired `job_runs`, `alert_events`, `affiliate_clicks`, `notification_outbox`, `billing_webhook_events`, `cache_invalidation_events`, `inventory_imports`, unconfirmed and long-unsubscribed `newsletter_subscriptions`, old `account_deletions`, `notification_throttle_counters` and `export_usage_counters` | Deletes by age through the time index, in batches of `Retention:DeleteBatchSize` (10,000) rows, each batch its own short transaction | Retry next day; a run stopped half-way leaves only fewer old rows. Logs rows deleted per table |
| `DemandScoreJob` | daily 04:45 (before `IndexStateEvaluationJob`) | `price_rollups_daily`, `marketplace_listing_summaries`, `reference_price_daily`, `items.released_on` → `page_index_states.demand_score`, `demand_score_calculated_at_utc`, `release_priority` | Pure function of the data and `DemandScore:Weights:*`; upsert by page | Keep previous scores. Logs pages scored, pages without volume data, the score at the 50th and 90th percentile |
| `LinkGraphJob` | daily 01:30 | requests every `Indexable` and `NoIndex` page of `page_index_states` and every sitemap URL from `LinkGraph:BaseAddress` (default `http://localhost:8080`, the process's own address; at most `LinkGraph:RequestsPerSecond`), parses the anchors → `internal_links` (replaced), `page_index_states.inbound_link_count`, `click_depth`, `links_checked_at_utc`, one `link_graph_reports` row | Replaces the graph in one transaction; upsert of the report by `report_date` | Keep the previous graph and write no report when more than 1 percent of requests fail. Logs pages crawled, links found, each orphan-report count; `Warning` when any count is not zero |
| `CrawlerLogAnalysisJob` | daily 01:00 | the previous day's Caddy access log file in `CrawlerLogs:Directory` (section 9.7) → `crawler_hits_daily`, `page_index_states.last_crawled_at_utc`. A crawler is verified by reverse DNS or by its published address ranges (`CrawlerLogs:Crawlers:<CrawlerName>`); the results of verification are cached per address for the run | Recomputes whole days: delete and insert by `hit_date` in one transaction; reruns for the last `CrawlerLogs:ReprocessDays` (2) days | Skip the day and retry next run while the file exists. Logs lines read, lines skipped, hits per crawler, unverified hits, share of 5xx and 429 for Googlebot |
| `IndexationWeeklyCheckJob` | daily 07:00 with `DaysOfWeek` Monday (after `SearchConsoleInspectionJob`) | `page_index_states.search_engine_*`, a spot check of `IndexationGate:SpotCheckPageCount` (200) pages through the URL Inspection API, page impressions and clicks from the Search Console Search Analytics API, `crawler_hits_daily`, `link_graph_reports` → one `indexation_checks` row per open or closed cohort, `page_index_states.search_impressions_*`, `search_clicks_last_180_days`, `release_cohorts.indexed_share`. Verify that both interfaces and their quotas cover this; the Page indexing report itself has no interface, so its two "not indexed" shares are derived from inspection results and can be corrected by hand (`source_name = ManualEntry`) | Upsert by `(cohort, check_date)`; never overwrites a `ManualEntry` row or a hand-entered column | Skip the week; `Warning`. Logs the measurements and the decision per cohort. The job never opens a cohort itself: `IndexStateEvaluationJob` opens the next cohort when the newest row says `OpenNextCohort` and `IndexationGate:Paused` is false |
| `PagePruningJob` | daily 04:30 with `DayOfMonth` 1 | `page_index_states` (`data_quality_failed_since_date`, `released_at_utc`, `search_engine_*`, `search_impressions_*`, `search_clicks_last_180_days`) → `pruned_at_utc`, `prune_reason`, `state = NoIndex`, `content_changed_at_utc`; one `cache_invalidation_events` row per page with `purges_edge = 1` (the sitemap and IndexNow jobs then pick the page up) | The three rules of the search playbook section 2.7 with thresholds from `Pruning:*`; a page already pruned is skipped; hubs (`ItemList`, `Collection`, `Index`, `Marketplace`) are exempt from the two traffic rules | Prune nothing. Stops without pruning and logs `Critical` when more than `Pruning:MaximumPagesPerRun` (500) pages qualify. Logs pages pruned per reason |
| `GameUpdateMonitorJob` | 300 | the public Steam news feed of each game in `GameUpdates:Sources:<GameSlug>:NewsFeedUrl` (through a rate-limited client of the Ingestion project) and the newest hourly `index_values` → `game_updates` (new official posts), event mode start and end, one `notification_outbox` row to the owner per new update or index move | Upsert by `(game, source_name, source_key)`; event mode starts once per update, or once per index move above `GameUpdates:EventMode:IndexMovePercent` (4) within `WindowHours` (6), and ends after `DurationHours` (24) | Retry next tick; error after 12 consecutive failures. Logs posts seen, new updates, event mode changes |
| `SubscriptionReconciliationJob` | daily 01:45 | every `subscriptions` row not `Expired` → `IBillingProvider.GetSubscriptionAsync` → `subscriptions`, `entitlements` (monetisation plan section 7.2). Skipped while `Features:Billing` is false | Writes the provider's state only when it is newer than `updated_at_utc`; the same transaction as the webhook handler uses | Retry next day; rows that could not be fetched are left untouched. Each difference found is logged at `Warning`. Logs checked, corrected, failed |
| `InactiveAccountDeletionJob` | daily 04:00 | `users.last_signed_in_at_utc` older than `Accounts:InactiveAfterMonths` (24) minus `Accounts:InactivityWarningDays` (30) and no active subscription → warning email through `notification_outbox`, `users.inactivity_warning_sent_at_utc`; 30 days after the warning without a sign-in → the same deletion as `/account/delete/`, with an `account_deletions` row of reason `Inactivity` (data sources document section 8.1) | Outbox deduplication key `inactivity-warning:<user>:<date of the warning>`; deletion is one transaction per user; a sign-in clears the warning | Retry next day. Never deletes a user without a sent warning that is at least 30 days old. Logs warned, deleted, skipped for subscription |
| `InventoryImportJob` | 5 | `inventory_imports` rows in `Queued` → the public Steam inventory endpoint (Ingestion project; `Inventory:*` limits; DATA-4: no logged-in endpoints) → the row's result and status; for a linked portfolio also `portfolio_holdings`. Skipped while `Features:InventoryValue` is false | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a finished row is never fetched again | Status `SourceUnavailable` after 3 attempts; the previous good import stays in use. Logs fetched, private, failed |
| `PortfolioInventoryRefreshJob` | daily 03:00 | `portfolios` with a `steam_identifier` → one `Queued` `inventory_imports` row each | At most one queued row per portfolio per day | Retry next day |

Removed jobs:

- `PartitionMaintenanceJob`: there is no table partitioning at launch (TECH-3). Retention of the price tables is a nightly batched delete in `DataRetentionJob`. Upgrade: section 13.
- `BackupSupervisionJob`: backups are a cron line on the server (HOST-6, section 9.6), and `/owner/status/` shows the age of the newest dump file.
- `CacheInvalidationJob`: it only purged Cloudflare (section 3.4). Upgrade: section 13.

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
```

A connector is registered in its module with `services.AddMarketplaceConnector<TConnector>(configuration)`, which creates the named `HttpClient` with: base address and headers from configuration; `User-Agent` = `Ingestion:UserAgent` (default `VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/; data@virtualeconomyindex.com)`) (DATA-4); automatic decompression including Brotli; a `TokenBucketRateLimiter` handler from `RateLimit:*`; a resilience handler: at most 3 retries with exponential jitter from 2 seconds, `Retry-After` honoured, attempt timeout 30 seconds, total timeout 120 seconds, circuit breaker opening for 300 seconds at 50 percent failures over 60 seconds with at least 5 calls. HTTP 429 or 403 opens the circuit immediately.

### 5.2 Pipeline (`Worker/Jobs/ConnectorPolling/`)

1. Skip when `Connectors:<ConnectorName>:Enabled` is false (the kill switch, read with `IOptionsMonitor` at every run). Operator action: set `Connectors__<ConnectorName>__Enabled=false` in the server's environment file and run `docker compose up -d site` (a few seconds of restart), or merge the same change to the connector's configuration file, which deploys.
2. Load the marketplace's summaries into a dictionary keyed by variant.
3. For each observation: match `MarketHashName` exactly (ordinal) to `item_variants.market_hash_name` within the game, then through `marketplace_variant_mappings`. Unmatched names are counted and the first 20 are logged; they are never auto-created.
4. Convert to United States dollars with the latest `exchange_rates` row when `CurrencyCode` is not `USD`.
5. Ingestion outlier rule (PROD-4): an observation whose price is more than `Ingestion:OutlierRejectionFactor` (10) times above, or less than one tenth of, the variant's last reference price is rejected: it is not written, the summary keeps its previous price, the count goes to `connector_health.last_rejected_count`, and the first 20 are logged with marketplace, market hash name, price and reference price. A variant with no reference price yet accepts every price. This rule is separate from the reference price rule (`ReferencePrice:OutlierFactor`).
6. A row is "changed" when price or quantity differs from the summary. Changed rows go to `price_observations` by `MySqlBulkCopy` (duplicates ignored); all seen rows get `last_seen_at_utc`.
7. When `ReturnsCompleteSnapshot` is true and the enumeration ended without error, variants in the summary but absent from the poll get one observation with `price = NULL, quantity = 0`.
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

Catalogue source (phase 0): the ByMykel CSGO-API JSON files fetched every 6 hours from a configured Git reference, validated, with the last good copy kept on the `catalogue-data` volume. Verify file paths and licence.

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

**Arbitrage export (REPO-1).** The arbitrage application may call this API over the internal Docker network (`http://site:8080/api/v1/…`) with a key of the internal tier `Internal` (no limits). It gets no access to the site's database.

## 7. Accounts, notifications and billing

**Identity (TECH-11).** ASP.NET Core Identity with `IdentityUser<long>` subclass `ApplicationUser`, stored through the main context in tables `users`, `user_external_logins`, `user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims`. No password hash is ever set. Data protection keys persist on the `data-protection-keys` volume so sessions survive deploys.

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

**Outbound marketplace links (MON-5).** Every link to a marketplace is `GET /go/{marketplaceSlug}/` with the query parameters `item`, `variant` and `placement` (section 5 of the decisions file; monetisation plan section 5.2) (`Web/Features/Affiliates/`), rendered with `rel="sponsored nofollow noopener"` and a visible label when `AffiliateEnabled` is true. The endpoint inserts an `affiliate_clicks` row (with `country_code` null at launch, because without Cloudflare no country header exists; it is filled from `CF-IPCountry` once the content delivery network upgrade of section 13 is on; and a `device_class` derived from the request; requests from known crawlers are not logged), builds the target from `listing_url` or `AffiliateUrlTemplate`, and answers 302 with `no-store`. `/go/` is disallowed in `robots.txt`.

**Billing webhook.** `POST /webhooks/billing/{providerName}` (`Web/Features/Billing/`): verify the signature, insert the raw event into `billing_webhook_events` (unique provider event identifier; a duplicate returns 200), then apply it to `subscriptions` and `entitlements` in one transaction. The provider is hidden behind `IBillingProvider` (`CreateCheckoutUrlAsync`, `CreateCustomerPortalUrlAsync`, `ParseWebhookAsync`, `GetSubscriptionAsync`); the implementation is chosen by `Billing:Provider`. The handler accepts only a signature that validates against `Billing:WebhookSecret` with a timestamp within `Billing:WebhookToleranceSeconds`, then fetches the current subscription from the provider and writes that state. `SubscriptionReconciliationJob` (section 4.2) repeats that fetch for every live subscription each night. The provider, products and prices are decided in `docs/05-monetisation-plan.md` (MON-3).

## 8. Configuration reference

Configuration is JSON fragments, one per feature, named `Configuration/<ProjectShortName>.<FeatureName>.json`, plus `appsettings.json` for host-level keys and environment variables for overrides and secrets (TECH-13). Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`.

Removed with the services they configured (MIN-2, HOST-2, HOST-7): `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken`, `Partitioning:MonthsCreatedAhead`, `Partitioning:DaysCreatedAhead`, `Sentry:Dsn`, `OpenTelemetry:Endpoint`, `OpenTelemetry:Headers`, `Api:InternalAccess:SharedSecret`, `Api:InternalAccess:AllowedHosts`. Each comes back with its upgrade in section 13.

| Key | Type | Default | Meaning |
|---|---|---|---|
| `ConnectionStrings:VirtualEconomyIndex` | string | none (secret) | MySQL connection; must include `AllowLoadLocalInfile=true`. In production it comes from the secret `DATABASE_CONNECTION_STRING`, which `compose.yaml` passes to the container as `ConnectionStrings__VirtualEconomyIndex` (section 9.5) |
| `Database:CommandTimeoutSeconds` | int | 30 | Default command timeout |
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
| `Marketplaces:<Name>:Name`, `Slug`, `WebsiteUrl`, `MarketplaceType`, `QuoteCurrencyCode` | string | per marketplace; `USD` | Source of the `marketplaces` row |
| `Marketplaces:<Name>:Fees:FeeModel` (`Percentage` or `SteamExact`), `SellerFeePercent`, `BuyerFeePercent`, `DepositFeePercent`, `WithdrawalFeePercent`, `MinimumFeeAmount` | string, decimal | Verify per marketplace (Steam seller fee 15) | Fee mathematics inputs |
| `Marketplaces:<Name>:Fees:VerifiedOnDate`, `SourceUrl` | string | none | Shown beside fees |
| `Marketplaces:<Name>:AffiliateUrlTemplate`, `AffiliateEnabled` | string, bool | empty, false | Outbound link (MON-5) |
| `Jobs:Enabled` | bool | true; false in `appsettings.Development.json` | Master switch: registers the job scheduler in the web process (TECH-4, section 4.1) |
| `Jobs:<Name>:Enabled` | bool | true | Job switch |
| `Jobs:<Name>:IntervalSeconds` / `DailyAtUtc` | int / `HH:mm` | per 4.2 | Schedule; exactly one is set |
| `Jobs:<Name>:DaysOfWeek` / `DayOfMonth` | list / int | none | Optional with `DailyAtUtc`: weekly or monthly jobs (section 4.1) |
| `Jobs:<Name>:TimeoutSeconds`, `StartupDelaySeconds` | int | 600, 10 | Run limits |
| `Retention:RawObservationDays` | int | 14 | DATA-2 |
| `Retention:HourlyRollupDays` | int | 90 | DATA-2 |
| `Retention:JobRunDays`, `AlertEventDays`, `AffiliateClickDays`, `NotificationOutboxDays`, `WebhookEventDays` | int | 30, 365, 730, 30, 90 | `DataRetentionJob` |
| `Retention:AccountDeletionLogDays`, `NewsletterConsentProofDays`, `ThrottleCounterDays`, `ExportUsageCounterDays` | int | 400, 730, 30, 730 | `DataRetentionJob`; the deletion log must outlive the oldest backup (HOST-6) |
| `Retention:DeleteBatchSize` | int | 10000 | Rows per delete statement in `DataRetentionJob` (section 4.2) |
| `ReferencePrice:MaximumAgeMinutes` | int | 360 | Summary older than this is stale and ignored (product specification section 2.3; equals `Freshness:StaleAfterMinutes`) |
| `Freshness:AgeingAfterMinutes`, `Freshness:StaleAfterMinutes`, `Freshness:ExpiredAfterMinutes` | int | 15, 360, 4320 | Display states of a price: ageing dot, "Stale" label, row not shown (product specification section 2.3; design system section 4.0) |
| `ReferencePrice:MinimumMarketplaces` | int | 1 | Sources needed for a reference price to exist (a page needs 3 to be eligible for the index, PROD-5: `IndexationGate:Rules`) |
| `ReferencePrice:OutlierFactor` | decimal | 2.0 | Reference price rule of PROD-4: with 3 or more sources, exclude an ask above factor × median or below median ÷ factor |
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
| `IndexationGate:MaximumReleaseDayPages` | int | 60 | Release-day exception per game update (SEO-2) |
| `IndexationGate:MaximumCrawledNotIndexedPercent`, `StallIndexedPercent`, `SpotCheckPageCount` | int | 20, 40, 200 | Weekly check (search playbook section 2.5); Verify |
| `IndexationGate:MaximumCrawlerErrorPercent`, `MaximumMedianCrawlerResponseMilliseconds` | decimal, int | 0.5, 200 | Weekly check, from `crawler_hits_daily` |
| `DemandScore:Weights:TradingVolume`, `ListingCount`, `MedianPrice`, `Recency` | decimal | 0.40, 0.25, 0.20, 0.15 | Demand score (search playbook section 2.4); Verify |
| `DemandScore:VolumeWindowDays`, `RecencyDays` | int | 30, 90 | Same |
| `LinkGraph:BaseAddress`, `RequestsPerSecond` | string, int | `http://localhost:8080`, 10 | Where `LinkGraphJob` reads rendered pages |
| `LinkGraph:MinimumInboundLinks`, `MaximumClickDepth` | int | 5, 3 | Orphan report thresholds (search playbook section 6.6) |
| `CrawlerLogs:Directory`, `ReprocessDays` | string, int | `/var/log/caddy`, 2 | Access log files read by `CrawlerLogAnalysisJob` |
| `CrawlerLogs:Crawlers:<CrawlerName>:UserAgentToken`, `VerificationMethod` (`ReverseDns`, `AddressRanges`, `None`), `HostNameSuffixes`, `AddressRangesUrl` | string, list | one entry per crawler named in `robots.txt`; Verify each vendor's method | Crawler classification and verification |
| `Pruning:FailedDataQualityDays`, `NotIndexedDays`, `LowTrafficDays`, `LowTrafficMaximumImpressions`, `MaximumPagesPerRun` | int | 14, 90, 180, 10, 500 | `PagePruningJob` (search playbook section 2.7) |
| `SearchConsole:SiteUrl`, `SearchConsole:ServiceAccountJson`, `SearchConsole:DailyInspectionLimit` | string, secret, int | `sc-domain:virtualeconomyindex.com`, none, 2000 | Search Console interfaces; Verify the quota |
| `GameUpdates:Sources:<GameSlug>:NewsFeedUrl`, `OfficialFeedNames` | string, list | Steam news feed for application 730; Verify the URL | `GameUpdateMonitorJob` |
| `GameUpdates:EventMode:IndexMovePercent`, `WindowHours`, `DurationHours`, `IndexIntervalSeconds` | decimal, int | 4, 6, 24, 900 | Event mode (growth playbook section 3.5) |
| `Sitemaps:MaximumUrlsPerFile` | int | 10000 | SEO-5 |
| `IndexNow:Enabled`, `IndexNow:Key` | bool, string | false, secret | IndexNow |
| `Caching:Policies:<Name>:DurationSeconds`, `SharedMaximumAgeSeconds` | int | per 3.3 | Cache durations |
| `Caching:MaximumItemTagsPerRun` | int | 500 | See 3.4 |
| `RateLimiting:<Name>:PermitLimit`, `WindowSeconds` | int | per 3.8 | Site limits |
| `Api:Tiers:<TierName>:RequestsPerMinute`, `RequestsPerDay`, `HistoryDays` | int | per 6 | API tiers; limits are counted per day (PROD-8) |
| `Api:Tiers:<TierName>:HourlyHistoryDays`, `MaximumKeys` | int | Free 0, 1; Pro 90, 1; metered 90 with 2, 5, 20 keys | Monetisation plan section 8 |
| `Api:KeylessRequestsPerHour` | int | 30 | Per address, for requests without a key, including the index CSV download |
| `Plans:<PlanName>:MaximumAlerts`, `MaximumPortfolios`, `HistoryDays`, `ShowAdvertising`, `CanExportCsv`, `ApiTierName` | mixed | Free 50, 3, 90, true, false, Free; Plus 500, unlimited, all, false, true, Free; Pro 5000, unlimited, all, false, true, Pro | MON-1, MON-2 |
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
| `Distribution:QualityGate:MinimumPricedConstituentPercent`, `MinimumLiveMarketplaces`, `MaximumAbsoluteDailyChangePercent` | int | 90, 3, 8 | Gate for the daily close and its posts (growth playbook section 3.1) |
| `Distribution:ControlBot:OwnerChatIdentifier` | string | none (secret) | The only chat allowed to send `/pause` and `/resume` |
| `Images:Mode` | string | `SteamHotLink` | `SteamHotLink`, `SelfHosted`, `Placeholder`; the kill switch for item images (data sources document section 2.2) |
| `Images:SteamBaseUrl`, `Images:Sizes` | string, list | Verify against one catalogue record | Host and size suffixes used by `IItemImageUrlProvider` |
| `ShareCards:MaximumConcurrentRenders`, `ShareCards:FontDirectory` | int, string | 2, `fonts` | Rasteriser (section 3.9) |
| `StyleGuide:Enabled` | bool | false; true in Development | Maps `/style-guide/` (design system section 10.1) |
| `Features:<FeatureName>` | bool | false until released | Flags: `Accounts`, `Alerts`, `Portfolios`, `InventoryValue`, `Billing`, `PublicApi`, `Embeds`, `CurrencySelector`, `InteractiveChart`, `Watchlists`, `Newsletter`, `ShareCards`, `Distribution` |
| `Notifications:Channels:<ChannelName>:Enabled` and credentials | bool, secret | false | Senders |
| `Authentication:Steam:ApplicationKey`, `Authentication:Google:ClientId`, `ClientSecret` | string | secret | Sign-in |
| `Security:ImageSources`, `Security:ContentSecurityPolicy:Additional*Sources` | list | Steam image hosts | Content security policy |
| `Owner:Key` | string | none (secret; from `OWNER_KEY`) | The key that opens `/owner/status/` (HOST-7, section 9.7). With no key configured the page returns 404 |
| `Owner:BackupDirectory` | string | `/backups` | Read-only mount of the server's dump folder; `/owner/status/` shows the newest file's age and size (section 9.6) |
| `Analytics:PageViewCounter:Enabled` | bool | true | The first-party page-view counter (HOST-7, section 9.7) |
| `Analytics:PageViewCounter:FlushIntervalSeconds` | int | 60 | How often counted views are added to `visit_counters` |

## 9. Environments and delivery

There are two places the site runs: a developer's machine and production (MIN-3). There is no staging environment; unfinished features are hidden behind `Features:*` and `Jobs:*` switches, and a bad deploy is fixed by reverting the commit. Staging is an upgrade (section 13).

### 9.1 Local development

```bash
docker compose -f infrastructure/compose.development.yaml up -d mysql      # MySQL 8.4 on localhost:3307
dotnet run --project site/src/VirtualEconomyIndex.Web -- --seed-sample-data   # applies migrations, loads the sample data, exits
dotnet run --project site/src/VirtualEconomyIndex.Web                      # http://localhost:5080: pages, /api/, /embed/; jobs off
dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job ReferencePriceJob   # one run of one job, then exit
```

`appsettings.Development.json` holds the local connection string (`Server=localhost;Port=3307;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only;AllowLoadLocalInfile=true`), `Jobs:Enabled: false`, every connector disabled and `StyleGuide:Enabled: true`. Set `Jobs__Enabled=true` to run the scheduler locally. The application applies pending migrations at start (`DatabaseMigrator.RunAsync` from Data, under `GET_LOCK('virtualeconomyindex-migrations', 120)`), in every environment (HOST-5). `--migrate` applies migrations and exits; `--seed-sample-data` and `--run-job <Name>` are flags of the same Web host. The Web project build runs the Tailwind standalone binary (TECH-5).

### 9.2 Compose files

| File | Services |
|---|---|
| `infrastructure/compose.development.yaml` | `mysql` (TECH-9) |
| `infrastructure/compose.yaml` | production: `caddy` and `site`; a marked block where the arbitrage plan adds its `arbitrage` service (REPO-1); and `mysql` under the Compose profile `local-database`, which is not started unless the container fallback of TECH-3 is in use |

`site` is built on the server from `infrastructure/site.Dockerfile` (build context: the repository root; a .NET SDK stage that also runs the Tailwind binary, then the `mcr.microsoft.com/dotnet/aspnet:10.0` runtime image with the published Web output and the `content/` folder). There is no container registry (HOST-5). Environment of `site`: `ConnectionStrings__VirtualEconomyIndex: ${DATABASE_CONNECTION_STRING}`, `Owner__Key: ${OWNER_KEY}`, `ASPNETCORE_ENVIRONMENT: Production`, read from `infrastructure/.env` on the server (section 9.5). Health check: `GET http://localhost:8080/health` every 30 seconds. `restart: unless-stopped`.

Volumes: `caddy-data` (certificates), `caddy-logs` (written by `caddy`, read-only in `site` for `CrawlerLogAnalysisJob`), `generated-images` and `catalogue-data` (in `site`), `data-protection-keys` (in `site`, so sessions survive deploys), and the server folder `/var/backups/virtualeconomyindex` mounted read-only in `site` at `Owner:BackupDirectory`. Docker log rotation: 5 files of 50 MB per container. Memory limits on the shared 4 GB server (HOST-1): `site` 1.5 GB, `caddy` 128 MB, the rest for the arbitrage container and the operating system.

Container fallback of TECH-3 only: the `mysql` service (image `mysql:8.4.<patch>` pinned, listening only on the Compose network, volume `mysql-data`) with `infrastructure/mysql/virtualeconomyindex.cnf`: `innodb_buffer_pool_size=1G`; `local_infile=ON`; `default-time-zone='+00:00'`; `character-set-server=utf8mb4`; `collation-server=utf8mb4_0900_ai_ci`; `skip-log-bin`; `ngram_token_size=2`. Switching to it is: start the profile, restore the newest dump into it (section 9.6), change `DATABASE_CONNECTION_STRING`, `docker compose up -d site`. Only the site's database moves (HOST-8).

### 9.3 Caddyfile layout

`infrastructure/caddy/Caddyfile` (stock `caddy:2` image; certificates by the default HTTP challenge, so DNS stays at simply.com, HOST-3):

```
virtualeconomyindex.com {
    encode zstd gzip
    log {
        output stdout
        format json
    }
    log access_file {
        output file /var/log/caddy/access.log {
            roll_interval 24h
            roll_keep 30
        }
        format json
    }
    reverse_proxy site:8080
}
www.virtualeconomyindex.com {
    redir https://virtualeconomyindex.com{uri} 301
}
import sites/*.caddy    # reserved: the arbitrage plan adds sites/arbitrage.caddy
```

`/api/` and `/embed/` need no block of their own: they are routes of `site` (HOST-4). Verify the exact names of the log-rolling options in the Caddy documentation. This plan creates `infrastructure/caddy/sites/` with a `.gitkeep` only. If the arbitrage plan already runs Caddy on the shared server, the site's two blocks go into that Caddyfile instead (REPO-1).

### 9.4 GitHub Actions and deployment (HOST-5)

| Workflow | Trigger | Steps |
|---|---|---|
| `.github/workflows/build-and-test.yml` | every pull request and every push to `main` (always runs, so it can be the required check) | restore, `dotnet build -warnaserror`, unit and integration tests, the Playwright smoke tests (section 12), `gitleaks` |
| `.github/workflows/deploy.yml` | push to `main`, after `build-and-test.yml` succeeds on that commit | `concurrency: deploy`; connects with `DEPLOY_SSH_KEY` to `DEPLOY_USER@DEPLOY_HOST` and runs `/opt/virtualeconomyindex/infrastructure/deploy.sh` |

`infrastructure/deploy.sh`, on the server:

```bash
# 1. cd /opt/virtualeconomyindex && git fetch origin main && git reset --hard origin/main
# 2. docker compose -f infrastructure/compose.yaml up -d --build site       (migrations run at application start)
# 3. docker compose -f infrastructure/compose.yaml exec caddy caddy reload --config /etc/caddy/Caddyfile
# 4. poll http://localhost:8080/health inside the container for 90 seconds; on failure print the last 100 log lines and exit 1
```

A failed deploy turns the workflow red. The fix is to revert the commit on `main`, which deploys the previous code the same way. The restart takes a few seconds, during which Caddy answers 502; this is accepted at launch.

**Migrations at start.** Migrations are expand-only: add tables, nullable columns and indexes; never rename or drop something the previous commit reads. Removal happens in a later pull request. Therefore a revert never needs a migration reverted, and migrations are never reverted.

`infrastructure/setup-server.sh` (run once by the operations task, idempotent): installs Docker and Git, clones the repository to `/opt/virtualeconomyindex`, creates `infrastructure/.env` with mode 600 and empty values for the owner to fill, opens ports 22, 80 and 443 in the firewall, adds the deploy user's public key, creates `/var/backups/virtualeconomyindex`, and installs the backup cron line of section 9.6.

### 9.5 Secrets (names only)

At launch (MIN-5):

| Name | Where | Purpose |
|---|---|---|
| `DATABASE_CONNECTION_STRING` | `infrastructure/.env` on the server | The simply.com MySQL database (TECH-3), passed to `site` as `ConnectionStrings__VirtualEconomyIndex` and read by the backup script |
| `OWNER_KEY` | `infrastructure/.env` on the server | Passed to `site` as `Owner__Key` (section 9.7) |
| `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY` | GitHub repository secrets | `deploy.yml` |

Added in the phase whose feature needs them (MIN-1), each as a line in `infrastructure/.env` and a matching `environment` entry of `site` in `compose.yaml`: `Connectors__<Name>__ApiKey` and `Connectors__DMarket__ApiSecret` (phase 2 sources), `SearchConsole__ServiceAccountJson` (when `SearchConsoleInspectionJob` is switched on), `IndexNow__Key`, `Email__Resend__ApiKey` (or `Email__AmazonSimpleEmailService__…`), `Newsletter__UnsubscribeTokenSecret`, `Authentication__Steam__ApplicationKey`, `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `Notifications__Channels__<ChannelName>__…`, `Distribution__Channels__<ChannelName>__…`, `Distribution__ControlBot__OwnerChatIdentifier`, `Billing__<ProviderName>__…`, `Billing__WebhookSecret`. Removed: every Cloudflare, R2, Sentry, OpenTelemetry, staging and backup-encryption secret.

### 9.6 Backups and restore (HOST-6)

A cron line installed by `setup-server.sh` runs `infrastructure/backup-database.sh` daily at 02:30 Coordinated Universal Time: `mysqldump --single-transaction --quick --no-tablespaces` of the site's database (run from a `mysql:8.4` container, credentials from `DATABASE_CONNECTION_STRING`), compressed with `gzip` to `/var/backups/virtualeconomyindex/virtualeconomyindex-<yyyy-MM-dd>.sql.gz`. The script keeps the 14 newest files and deletes older ones, and exits non-zero on any failure, which cron writes to the server's mail log. `/owner/status/` shows the age and size of the newest file; older than 26 hours is shown as an error. At launch volume (DATA-2) a dump is well under 1 GB compressed. Copying dumps off the server is an upgrade (section 13).

Restore (`infrastructure/restore-database.sh <dump file> <target database>`): load the dump, start `site` against it (migrations run at start), then delete again every user listed in the `account_deletions` table of the database being replaced, when it is still readable (identifiers only; data sources document section 8.1). The operations task that writes the scripts restores one dump into a scratch database once and records the result in its completion note.

### 9.7 Monitoring and logs (HOST-7)

At launch there are three things to look at, and no outside service:

- **Logs.** JSON lines on standard output (`AddJsonConsole`, timestamps in Coordinated Universal Time) with fields `timestamp`, `level`, `category`, `message`, `traceId`, `jobName`, `jobRunIdentifier`, `connectorName`; read with `docker compose logs site`. Logs never contain email addresses, tokens, keys or full client addresses.
- **`/health`** (section 3.8), used by the Compose health check and by `deploy.sh`.
- **`/owner/status/`** (`Web/Pages/Owner/Status/`). Without a valid owner cookie it shows one password field; a POST compares the value with `Owner:Key` in constant time, and on a match sets the cookie `owner-key` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/owner`, 30 days, holding an HMAC of the key, not the key) and redirects back. A wrong key counts against the `SignIn` limiter. The page is `noindex`, `private, no-store`, and shows, without JavaScript:

| Section of the page | Source | Shown as a warning | Shown as an error |
|---|---|---|---|
| Last run of every job: start, duration, status, counts, summary | `job_runs` | 2 consecutive failures | 3 consecutive failures, or no run for 3 intervals |
| Connector health per connector | `connector_health` | no success for 3 intervals | no success for 12 intervals |
| Share of fresh summaries (seen within 6 hours) | `marketplace_listing_summaries` | under 80 percent | under 50 percent |
| Latest 20 errors | `job_runs.error_text` | — | — |
| Newest backup file: age, size | `Owner:BackupDirectory` | — | older than 26 hours |
| Page views per day, last 14 days | `visit_counters` key `AllPageViews` | — | — |
| Database size per table | `information_schema.tables` | 70 percent of the plan's limit | 85 percent |
| Orphan report counts, Googlebot 5xx and 429 share (once those jobs run) | `link_graph_reports`, `crawler_hits_daily` | any orphan; 0.5 percent | 2 percent |

The owner looks at the page; nothing pages the owner at launch. Uptime monitoring and alerting are upgrades (section 13).

**Page-view counter.** `PageViewCounterMiddleware` (`Web/Features/Analytics/`), switched by `Analytics:PageViewCounter:Enabled`, counts every GET that returns HTML with status 200 on a public page, before the output cache so cache hits count too. Requests whose user agent contains a token of `CrawlerLogs:Crawlers:*:UserAgentToken` are not counted. Counts are held in memory per day and added every `Analytics:PageViewCounter:FlushIntervalSeconds` (60) to `visit_counters` under the source key `AllPageViews` through `IVisitCounterWriter`. No cookie, no address, no identifier, no third-party script. Google Search Console is the only outside measurement at launch.

**Access logs for crawler analysis.** Besides standard output, Caddy writes the access log as JSON to `/var/log/caddy/access.log` on the `caddy-logs` volume, rolled daily with 30 files kept (section 9.3), which is the retention of client addresses in section 11. `CrawlerLogAnalysisJob` reads the previous day's file.

## 10. Performance and capacity

| Budget | Value |
|---|---|
| Output-cache hit, at the server | at most 20 ms |
| Output-cache miss, 95th percentile, with the remote database | item page 500 ms; list page 800 ms |
| SQL statements per uncached page | at most 8 |
| HTML, compressed | at most 60 KB |
| CSS / first-party script, compressed (TECH-6) | 30 KB / 100 KB (30 KB on every page plus the lazy chart) |
| Largest contentful paint / interaction to next paint / layout shift (build targets) | 1.8 s / 150 ms / 0.05 |

Load, assuming peak = 10 × average and crawler traffic equal to human traffic:

| Page views per month | Average per second | Requests per second at peak | Server |
|---|---|---|---|
| up to 100 thousand | 0.04 | under 1 | the shared 2 cores, 4 GB (HOST-1) |
| 1 million | 0.4 | 4 to 8 | 4 cores, 8 GB; consider the content delivery network of section 13 |
| 10 million | 4 | 40 to 80 | content delivery network in front, database on its own server (section 13) |

**Why a remote database is acceptable at launch.** Most page views are output-cache hits and never touch the database. A miss runs at most 8 statements, each a primary-key read of `reference_prices`, `marketplace_listing_summaries` or rollups, and each read model is also cached in memory (section 3.2). With a round trip under 20 ms (section 2.4) a miss stays inside the budget above. The jobs are batch work, where a few milliseconds per statement do not matter.

**Trigger to move the database** to the container fallback of TECH-3, or to a larger database (section 13): any one of, measured for a week: the miss budget above is exceeded at the 95th percentile; `HourlyRollupJob` or `ReferencePriceJob` no longer finishes within its interval; the database reaches 70 percent of the plan's size limit; or the catalogue grows towards the full scale of DATA-2 (about 40 GB).

## 11. Security and privacy

## 11. Security and privacy

| Threat | Mitigation |
|---|---|
| Direct attack on the server | Firewall admits only 80, 443 and SSH; SSH by key only, no password sign-in; the database is reached with the site's own user and TLS where simply.com offers it (section 2.4); with the container fallback MySQL is not published. An attack that the rate limits cannot absorb is the trigger for Cloudflare (section 13) |
| SQL injection | Entity Framework Core or parameterised SQL only; an analyser forbids string-built SQL |
| Cross-site scripting | Razor encoding; no `Html.Raw` except sanitised Markdown; strict content security policy |
| Cross-site request forgery | Anti-forgery on every POST; `SameSite=Lax` |
| Account takeover | No passwords; single-use hashed tokens; rate limits; security stamp |
| Cache poisoning or personal data in cache | No cookies or `Set-Cookie` on public routes; cache key ignores unknown query parameters only where canonical; test in section 12 |
| Abuse and scraping | Rate limits of section 3.8, API keys; Cloudflare's firewall is an upgrade (section 13) |
| Server-side request forgery | Outbound hosts come from configuration only; user-supplied webhook URLs must be HTTPS, resolve to public addresses, and are called with a 5-second timeout and no redirects |
| Leaked secrets | Environment files readable by root only; `gitleaks` in continuous integration; keys stored hashed |
| Malicious webhook | Signature check, idempotency table |
| Supply chain | Central package versions, lock files, Dependabot weekly for NuGet, Docker and Actions; base images pinned by version |

Personal data:

| Data | Table | Retention |
|---|---|---|
| Email, display name, Steam identifier, Google subject | `users`, `user_external_logins` | until account deletion |
| Notification targets (chat identifiers, push subscriptions, webhook URLs) | `notification_channels` | until removed or account deletion |
| Watchlists, alerts, portfolios | their tables | until account deletion |
| Subscription and provider customer identifier | `subscriptions` | kept with the user reference removed after deletion, for bookkeeping |
| Client address | Caddy logs only; `affiliate_clicks` and `inventory_imports` store a daily-salted hash; `affiliate_clicks` also stores a country code and a device class, never the address or the user agent | logs 30 days; clicks 24 months (data sources document section 8.1) |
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
| Integration (xUnit + Testcontainers, `mysql:8.4`) | Migrations apply to an empty database; every query against seeded data; bulk writer and write-on-change; rollup jobs and the batched retention delete of `DataRetentionJob`; `/health` and the owner-key check of `/owner/status/`; `WebApplicationFactory` tests per page: status code, canonical, robots, no `Set-Cookie`, cache headers, required content; API envelope and limits | trait `Category=Integration` |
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

None of these is set up before its trigger is measured and written down in the pull request that switches it on (MIN-1). Each is a task of its own when needed. Names that were removed from this document come back with their upgrade.

| Upgrade | Trigger | Steps |
|---|---|---|
| Cloudflare in front (free plan) | An attack or abusive traffic the rate limits cannot absorb; or the output cache can no longer keep the 95th percentile inside the budget of section 10; or traffic towards 1 million page views a month | Move the domain's name servers to Cloudflare (or proxy the existing records). Add one cache rule: GET or HEAD, path not under `/account/`, `/owner/`, `/search/`, `/health`, `/go/`, `/share/`, `/webhooks/`, `/api/` → cache, respect origin headers, ignore cookies. Bring back `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken`, `CacheInvalidationJob` (sends tags with `purges_edge = 1`, batches of 30) and a purge on deploy. Read the client address from `CF-Connecting-IP` and `country_code` from `CF-IPCountry`; restrict ports 80 and 443 to Cloudflare's ranges. Verify tag purge on the free plan |
| Database container or bigger database | The trigger of section 10 | First the container fallback of TECH-3 (section 9.2); then a larger server, then MySQL on a second server on a private network. Restore the newest dump, change `DATABASE_CONNECTION_STRING`, restart `site` |
| Table partitioning | `DataRetentionJob` takes longer than 30 minutes, or its deletes slow page queries, or the price tables pass about 20 GB | Partition `price_observations` by day and the rollup tables by month (`PARTITION BY RANGE COLUMNS`), drop foreign keys on them, bring back `PartitionMaintenanceJob` and `Partitioning:DaysCreatedAhead`, `Partitioning:MonthsCreatedAhead`; retention becomes a partition drop. Needs the database container or a dedicated server (data model section 3) |
| Staging | A second developer, or two bad deploys in a month that a pull-request check could not have caught | A second Compose project with its own database, every connector disabled, behind basic authentication at a `staging` host name with `noindex`; `deploy.yml` deploys it first |
| Sentry (error tracking) | Errors happen that the owner finds only by reading logs, more than once a week | Add the package (`packages: yes`), `Sentry:Dsn` from a secret, scrub email addresses, Steam identifiers and addresses; add Sentry to the processors list (data sources document section 8.5) |
| Uptime monitoring | An outage the owner learned about from a visitor, or paid subscribers exist | An external checker of `/health`, the home page and one item page every 60 seconds, alerting by email |
| Off-server backups | Paid subscribers exist, or the price archive is older than 3 months, or the server provider has an incident | Copy each nightly dump, encrypted, to object storage in the European Union; keep 30 daily and 12 monthly copies; add the provider to the processors list |
| Separate worker process | Jobs measurably slow page responses (95th percentile of misses doubles while jobs run), or a second `site` instance is needed | Add a second Compose service from the same image with `Jobs:Enabled=true`, and set `Jobs:Enabled=false` on `site`; no code change, because jobs already take a MySQL lock per run |

