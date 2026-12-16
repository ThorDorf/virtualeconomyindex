# Architecture

Date: 2026-12-16. This document agrees with `docs/01-decisions.md`; decision identifiers are cited in brackets. The schema and the named read models are in `docs/07-data-model.md`. Payment provider details are in `docs/05-monetisation-plan.md`.

Conventions used here:

- "Verify" marks a fact not confirmed on a primary source. The first task that depends on it confirms it and records the result in its completion note.
- All times are Coordinated Universal Time (suffix `Utc` in identifiers). All intervals are seconds unless stated.
- Names imposed by a third party (`Id` on ASP.NET Core Identity classes, `Sentry:Dsn`, `OTEL_EXPORTER_OTLP_ENDPOINT`) are exempt from TECH-14. Everything we name ourselves is written in full.

## 1. System overview

```
        Visitors, crawlers, API clients
                     |
        +------------v-------------+
        | Cloudflare (free plan)   |  DNS, TLS, content delivery network,
        | HOST-2                   |  HTML cache rule, firewall, Web Analytics
        +------------+-------------+
                     | origin firewall: Cloudflare address ranges only, ports 80/443
+--------------------v----------------------------------------------------------+
| One Linux server, Docker Compose (HOST-1)                                      |
|                                                                                |
|  caddy ----> web        VirtualEconomyIndex.Web   Razor Pages      port 8080   |
|        ----> api        VirtualEconomyIndex.Api   Minimal APIs     port 8080   |
|        ----> arbitrage  reserved; added by the CS Arbitrage plan (REPO-1)      |
|        ----> staging-web, staging-api   (staging.virtualeconomyindex.com)      |
|                                                                                |
|  worker                 VirtualEconomyIndex.Worker   no inbound port           |
|  mysql                  MySQL 8.4, databases virtualeconomyindex and           |
|                         virtualeconomyindex_staging; arbitrage has its own     |
|  backup                 mysql client + rclone, scheduled dump                  |
|  uptime-kuma            monitoring, reachable only through an SSH tunnel       |
+-------+-------------------------+---------------------------+-----------------+
        | outbound HTTPS          | nightly dump              | OpenTelemetry protocol
        v                         v                           v
  Marketplace APIs,          Cloudflare R2             Grafana Cloud, Sentry
  European Central Bank,
  email / Telegram / Discord, payment provider, Google Search Console, IndexNow
```

Only `worker` calls marketplaces. Only `web` handles accounts. `web`, `api` and `worker` share one database and no other state; they never call each other over HTTP.

**Page view, cache hit.** Browser → Cloudflare. The cache rule (section 3.5) finds a fresh copy and answers. The origin is not contacted.

**Page view, cache miss.** Cloudflare → Caddy → `web`. Middleware order: forwarded headers, trailing-slash and lowercase redirect, redirect table lookup, rate limiter, security headers, output cache, routing, page. On an output-cache hit the stored response is returned (budget 20 ms). Otherwise the page model calls one or more read-model queries (each cached in memory), renders, and the response is stored in the output cache with its tags and returned with `Cache-Control` and `Cache-Tag` headers, which Cloudflare stores.

**Marketplace to rendered page.**

1. `ConnectorPollingJob` calls the marketplace through the connector's rate-limited `HttpClient`.
2. The connector yields `MarketplaceObservation` records.
3. The pipeline matches each record to an `item_variants` row by market hash name, converts the price to United States dollars, and compares with `marketplace_listing_summaries`.
4. Changed rows are bulk-inserted into `price_observations` with `MySqlBulkCopy`; summaries are upserted (DATA-2).
5. `ReferencePriceJob` recomputes `reference_prices` for changed variants and writes `cache_invalidation_events`.
6. `HourlyRollupJob` and `DailyRollupJob` build the history tables; index, movers and capitalisation jobs read reference prices.
7. `web` polls `cache_invalidation_events` every 15 seconds and evicts matching tags. The next request re-renders. Cloudflare serves the new HTML after its time to live expires (at most 300 seconds on price pages).

Worst-case delay from marketplace change to visitor: polling interval + 300 (reference price) + 15 (eviction) + 300 (edge).

## 2. Solution structure

### 2.1 Projects and dependency rules

All projects are under `site/src/`. A reference not in this table is forbidden; `VirtualEconomyIndex.Domain.Tests` contains an architecture test that fails the build on a forbidden reference.

| Project | Responsibility | May reference |
|---|---|---|
| `VirtualEconomyIndex.Domain` | Entities, value objects, enumerations, fee mathematics, index mathematics, slug generation, calculators. Pure C#; no packages | nothing |
| `VirtualEconomyIndex.Data` | `VirtualEconomyIndexDbContext`, entity configurations, migrations, read-model queries, bulk writers, the migrator, the composition contracts of section 2.3 | Domain |
| `VirtualEconomyIndex.Ingestion` | Marketplace connectors, catalogue and exchange-rate source clients. Fetch and normalise only; never touches the database context | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Notifications` | Senders for email, Telegram, Discord and web push; message templates | Domain, Data (composition contracts only) |
| `VirtualEconomyIndex.Worker` | Host for background jobs; job scheduler; all jobs | Domain, Data, Ingestion, Notifications |
| `VirtualEconomyIndex.Web` | Razor Pages site, accounts, billing webhook | Domain, Data |
| `VirtualEconomyIndex.Api` | Public data API and embeds | Domain, Data |
| `tests/<Project>.Tests` | Tests for one project | that project and what it references |
| `tests/VirtualEconomyIndex.EndToEnd` | Playwright tests against a running site | none (drives HTTP) |

### 2.2 Folder convention

One feature is one folder. A task creates or edits files only inside its own feature folder.

| Project | Folders |
|---|---|
| Domain | `Catalogue/`, `Pricing/`, `Fees/`, `Indexes/`, `Slugs/`, `Accounts/`, `Calculators/<CalculatorName>/` |
| Data | `Composition/`, `Context/`, `Configurations/<Area>/` (one `IEntityTypeConfiguration` class per entity), `Migrations/`, `Queries/<Area>/` (one query interface, one implementation and its read-model records per file set), `Writers/`, `Seeding/` |
| Ingestion | `Shared/` (HTTP client helper, rate limiter handler, recorded-response handler), `Connectors/<ConnectorName>/`, `Catalogue/<GameName>/`, `ExchangeRates/` |
| Notifications | `Shared/`, `Channels/<ChannelName>/`, `Templates/<TemplateName>/` |
| Worker | `Scheduling/` (scheduler, job runner), `Jobs/<JobName>/`, `Distribution/` (GRO workstream) |
| Web | `Pages/<Area>/`, `Pages/Shared/`, `Components/`, `Features/<FeatureName>/`, `Seo/`, `Styles/`, `Resources/`, `wwwroot/` |
| Api | `Shared/` (envelope, key authentication, rate limiting), `Endpoints/<ResourceName>/`, `Embeds/<EmbedName>/` |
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

`AddVirtualEconomyIndexModules` (a) loads every assembly named `VirtualEconomyIndex.*` listed in `DependencyContext.Default.RuntimeLibraries` (package `Microsoft.Extensions.DependencyModel`; `Assembly.GetReferencedAssemblies` is not used because the compiler drops unused references), (b) adds every `Configuration/*.json` file from `AppContext.BaseDirectory` in ordinal file-name order, then `appsettings.json`, `appsettings.<Environment>.json`, then environment variables, (c) instantiates every non-abstract `IFeatureModule` with a public parameterless constructor, in ordinal order of full type name, and calls `Register`. Modules must not depend on registration order. Each host's `Program.cs` is written once in the foundation wave and calls only these two methods plus host-specific middleware.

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

A job class is registered by its feature module with `services.AddBackgroundJob<TJob>()` (scoped). The scheduler resolves all `IBackgroundJob` and `IBackgroundJobSource` services, and starts one `PeriodicTimer` loop per job. The schedule is read from `Jobs:<Name>` (section 8); a job with no configuration section stops the worker at start with a clear error.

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
| `Search/` | `/search/` |
| `Errors/` | `/errors/{statusCode}/` |

Rules:

1. `{gameSlug:game}` is a route constraint (`Seo/GameSlugRouteConstraint.cs`) that accepts only slugs in `games` (cached 600 seconds). Literal segments outrank parameters, so `/cs2/cases/` never reaches the category page. Category slugs may not equal a reserved word (`items`, `cases`, `collections`, `movers`, `updates`, `tools`).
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

| Policy | Pages | Origin duration | `Cache-Control` | Tags |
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
| none | `/account/`, `/search/`, `/health/`, `/go/` | not cached | `private, no-store` | |

A 404 is sent with `public, s-maxage=60`; a 5xx with `no-store`. Responses carry `ETag` (hash of body) and answer conditional requests with 304. Maintenance returns 503 with `Retry-After`.

### 3.4 Invalidation

- Producers (worker jobs) insert rows into `cache_invalidation_events` (`tag`, `purges_edge`).
- `ReferencePriceJob` writes one `item:{itemIdentifier}` row per changed item when at most `Caching:MaximumItemTagsPerRun` (500) items changed, otherwise one `prices:{gameIdentifier}` row. Price changes never set `purges_edge`.
- `web` and `api` run `CacheInvalidationListener` (hosted service): every 15 seconds it reads events with an identifier above the last seen one and calls `IOutputCacheStore.EvictByTagAsync` and `HybridCache.RemoveByTagAsync`.
- Structural events (new item or case released, index daily close, index-state change, content import, marketplace display switch) set `purges_edge = 1`. `CacheInvalidationJob` in the worker sends those tags to the Cloudflare purge API in batches of 30. Verify that purge by cache tag is available on the free plan and its rate limit; if not, purge by URL from the entity's known paths.
- Every deploy of `web` ends with one "purge everything" call.

### 3.5 Cloudflare rule and headers

One cache rule: host `virtualeconomyindex.com`, method GET or HEAD, path does not start with `/account/`, `/search/`, `/health/`, `/go/` or `/webhooks/` → eligible for cache, edge time to live "respect origin", cache key ignores cookies. A second rule does the same for `api.virtualeconomyindex.com/embed/*`. Public responses never contain `Set-Cookie`; an integration test asserts this for every public route. Verify how Cloudflare treats `stale-while-revalidate` on the free plan.

### 3.6 Signed-in state on cached pages

Public HTML is identical for every visitor. The session cookie is `__Secure-virtualeconomyindex-session` with `Path=/account`, `HttpOnly`, `Secure`, `SameSite=Lax`, so it is never sent with public page requests. `wwwroot/scripts/account-state.js` calls `GET /account/state.json` (`private, no-store`) which returns `{ isSignedIn, displayName, planName, showAdvertising, watchedVariantIdentifiers, antiForgeryToken }`. The script swaps the header sign-in link, marks watched items, and, when `showAdvertising` is false (Plus, Pro), removes the advertising slot containers and prevents the advertising script from loading. The server renders a slot only when it is enabled in configuration for the page type; a disabled slot takes no space and an enabled slot reserves its fixed height and shows a house promotion when no network fills it (MON-7). Entitlement-gated data (history beyond 90 days, CSV export) is served only from `/account/data/…` endpoints that check entitlements on the server (MON-1, MON-2).

### 3.7 Currency, localisation, errors

- **Currency (URL-3).** HTML and structured data are in United States dollars: `<data class="price" value="12.34">$12.34</data>`. `currency.js` reads the client-set cookie `display-currency` (ISO 4217 code, one year; the theme uses the client-set cookies `theme` and `change-palette` in the same way, `docs/09-interface-design-system.md` section 9.5), fetches `/data/exchange-rates.json` (public, 3600 seconds) and rewrites the text of `.price` elements. The server never reads this cookie.
- **Localisation (TECH-12).** `AddLocalization(ResourcesPath = "Resources")`; one `.resx` per page or component at the mirrored path (`Resources/Pages/Items/Item.resx`); no literal interface text in `.cshtml`. Supported cultures: `en`. Numbers and dates are formatted with `en-US`. `Resources/Shared.resx` is owned by the design-system workstream; page tasks do not edit it.
- **Errors.** `UseStatusCodePagesWithReExecute("/errors/{0}/")` and `UseExceptionHandler("/errors/500/")`. Error pages are `noindex`, keep the status code, and offer search and hub links.

### 3.8 Rate limiting, security, health

Client address comes from `CF-Connecting-IP`, trusted only when the connection arrives from Caddy.

| Limiter (`RateLimiting:<Name>`) | Scope | Default |
|---|---|---|
| `Pages` | per address, all origin page requests | 120 per minute |
| `Search` | per address | 30 per minute |
| `SignIn` | per address, sign-in starts | 10 per 15 minutes |
| `MagicLink` | per email address | 3 per hour |
| `AccountWrite` | per user, POST under `/account/` | 60 per minute |

Rejections return 429 with `Retry-After`.

Security headers on every response: `Strict-Transport-Security: max-age=31536000; includeSubDomains`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: geolocation=(), camera=(), microphone=()`, and this content security policy (no inline script or style, no nonces because HTML is cached):

```
default-src 'self'; script-src 'self' https://static.cloudflareinsights.com;
style-src 'self'; img-src 'self' data: <Security:ImageSources>; font-src 'self';
connect-src 'self' https://cloudflareinsights.com; frame-ancestors 'none';
base-uri 'self'; form-action 'self'
```

Additional sources for advertising and consent come from `Security:ContentSecurityPolicy:Additional*Sources` and are added only when `Advertising:Enabled` is true.

Anti-forgery: every POST under `/account/` validates the anti-forgery token (form field, or header `RequestVerificationToken` taken from `state.json`). `/webhooks/…` is exempt and validates a provider signature instead.

Health: `GET /health/live` (process up, no dependencies) and `GET /health/ready` (database reachable, migrations applied) on `web` and `api`. The worker writes `/tmp/worker-heartbeat` every 30 seconds for the container health check.

## 4. Worker

### 4.1 Job runner rules

- Schedule per job from `Jobs:<Name>`: `Enabled`, `IntervalSeconds` or `DailyAtUtc` (`HH:mm`), `TimeoutSeconds`, `StartupDelaySeconds`. A run never overlaps itself: the next tick waits.
- Before each run the runner takes the MySQL lock `GET_LOCK('job:<Name>', 0)`; if it is held the run is skipped.
- The runner inserts a `job_runs` row at start and updates it at the end with status, counts, summary and error text. Exceptions are caught, logged, sent to Sentry, and the loop continues.
- Every job logs at start (name, run identifier), at end (duration, processed, failed) and the job-specific counts below. After 3 consecutive failures the runner logs at `Critical`.
- Every job is idempotent: running it twice with the same input leaves the same rows.

### 4.2 Jobs

| Job (`Jobs:<Name>`) | Default schedule | Reads → writes | Idempotency rule | On failure; must log |
|---|---|---|---|---|
| `CatalogueImportJob` | 21600 (every 6 hours, data sources document section 2.1); also at start when `items` is empty | catalogue source files → `items`, `item_variants`, `containers`, `collections`, `rarities`, `slugs` | Upsert by `(game, source_key)`; never deletes; never changes a slug | Keep previous catalogue; abort if the source has over 2 percent fewer entries. Logs added, changed, unchanged |
| `ConnectorPollingJob:<ConnectorName>` | `Connectors:<ConnectorName>:PollingIntervalSeconds` | connector → `price_observations`, `marketplace_listing_summaries`, `connector_health` | Write on change; primary key `(variant, marketplace, observed_at_utc)` with duplicates ignored | Nothing written for a failed poll; health row updated. Logs fetched, matched, unmatched, changed, HTTP status counts |
| `ExchangeRateImportJob` | daily 15:30 (16:30 Central European Time, after the bank publishes; data sources document section 2.11) | European Central Bank daily file → `exchange_rates` (DATA-7) | Upsert by `(currency, rate_date)` | Keep last rates; error when newest rate is older than 4 days. Logs rate date |
| `HourlyRollupJob` | 600 | `price_observations` → `price_rollups_hourly`, `reference_price_hourly` | Recompute every hour bucket from the previous success minus 1 hour; `INSERT … ON DUPLICATE KEY UPDATE` | Retry next tick. Logs buckets, rows |
| `DailyRollupJob` | 3600 | hourly rollups → `price_rollups_daily`, `reference_price_daily` | Recompute the current and previous day | Same |
| `PartitionMaintenanceJob` | daily 03:00 | `information_schema.partitions` → partitions | Create when absent, drop when expired: daily partitions for `price_observations`, monthly partitions for rollups (data model section 3) | `Critical` when fewer than 2 future partitions exist. Logs created, dropped, table sizes |
| `ReferencePriceJob` | 300 | `marketplace_listing_summaries` changed since last success → `reference_prices`, `cache_invalidation_events` | Deterministic from summaries; upsert by variant | Retry next tick. Logs variants recomputed, changed |
| `ContainerValuationJob` | 900 | `reference_prices`, container contents → `container_valuation_daily` | Upsert by `(container, date)` | Retry. Logs containers valued, skipped for missing prices |
| `IndexCalculationJob` | 300 | `reference_prices`, `index_constituents` → `index_values` (intraday), `indexes.current_value` | Upsert by `(index, granularity, period_start_utc)` with 5-minute buckets | Retry; value is not published when under 90 percent of weight has a fresh price. Logs value, coverage |
| `IndexDailyCloseJob` | daily 00:10 | as above → `index_values` (daily), rebalances `index_constituents` on `RebalanceDayOfMonth` | Upsert by date; rebalance keyed by effective date | `Critical`; rerun manually. Logs close, change |
| `MoversJob` | 3600 (product specification section 3.9) | `reference_prices`, `reference_price_daily` → `movers_snapshots` | Replace the snapshot per `(game, window, direction)` in one transaction | Keep previous snapshot |
| `MarketCapitalisationJob` | 3600; the first run after 00:00 also writes the daily close | `reference_prices`, summaries → `market_capitalisation_snapshots` | Upsert by `(scope, snapshot_at_utc)` | Retry |
| `IndexStateEvaluationJob` | daily 05:00 | catalogue, summaries, history → `page_index_states`, `release_cohorts` | State is a pure function of data, rules and cohort state; a released page is never reverted to `Hidden` | Keep states. Logs counts per state and type, cohort fill |
| `SearchConsoleInspectionJob` | daily 06:00 | Search Console URL Inspection API → `page_index_states.search_engine_*`, `release_cohorts.indexed_share` | Upsert by page | Skip the day. Verify quota (believed 2,000 per day). Logs inspected, indexed share |
| `SitemapAssignmentJob` | daily 05:30 | `page_index_states` → `sitemap_file_name`, `content_changed_at_utc` | A page keeps its file once assigned; a file holds at most 10,000 (SEO-5) | Keep assignment |
| `IndexNowSubmissionJob` | 900 | pages with `content_changed_at_utc` after `index_now_submitted_at_utc`, at most once per page per day → IndexNow | Marks submitted only after HTTP 200 or 202 | Retry next tick. Logs submitted count |
| `SearchDocumentRefreshJob` | daily 04:30 | catalogue, content → `search_documents` | Upsert by `(document_type, entity_identifier)` | Keep previous |
| `ContentMetadataImportJob` | at start, then 3600 | `/app/content/**/*.md` front matter → `content_pages` | Upsert by path; hash comparison | Keep previous. Logs files read, changed, invalid |
| `AlertEvaluationJob` | 300 | `alerts`, `reference_prices`, summaries → `alert_events`, `notification_outbox` | Unique `(alert, trigger_bucket_utc)`; outbox deduplication key | Retry. Logs alerts evaluated, triggered |
| `NotificationDispatchJob` | 15 | `notification_outbox` → senders | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a row is sent at most once per attempt | Backoff 60, 300, 1800, 7200 seconds; `Failed` after 5 attempts |
| `PortfolioValuationJob` | daily 00:30 | `portfolio_holdings`, `reference_price_daily` → `portfolio_valuation_daily` | Upsert by `(portfolio, date)` | Retry next day covers gaps of up to 7 days |
| `CacheInvalidationJob` | 30 | `cache_invalidation_events` with `purges_edge = 1` → Cloudflare purge API | Sets `edge_purged_at_utc` after success | Retry; events older than 1 hour are abandoned and logged |
| `MarketplaceConfigurationSyncJob` | at start | `Connectors:*`, `Marketplaces:*` → `marketplaces` rows (created when absent; switches updated); `Indexes:Definitions` → `indexes` rows | Upsert by `connector_name` and `configuration_key` | Stop the worker (configuration error) |
| `BackupSupervisionJob` | 3600 | `job_runs` row written by the backup container | Read-only | `Critical` when the newest successful backup is older than 26 hours |
| `DataRetentionJob` | daily 03:30 | deletes expired rows per `Retention:*` | Deletes by age in batches of 10,000 | Retry next day |

The dump itself is started by the `backup` container (section 9.6), not by the .NET worker, which has no database client binary and no Docker socket.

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

1. Skip when `Connectors:<ConnectorName>:Enabled` is false (the kill switch, read with `IOptionsMonitor` at every run). Operator action: set `Connectors__<ConnectorName>__Enabled=false` in the environment file and run `docker compose up -d worker`.
2. Load the marketplace's summaries into a dictionary keyed by variant.
3. For each observation: match `MarketHashName` exactly (ordinal) to `item_variants.market_hash_name` within the game, then through `marketplace_variant_mappings`. Unmatched names are counted and the first 20 are logged; they are never auto-created.
4. Convert to United States dollars with the latest `exchange_rates` row when `CurrencyCode` is not `USD`.
5. A row is "changed" when price or quantity differs from the summary. Changed rows go to `price_observations` by `MySqlBulkCopy` (duplicates ignored); all seen rows get `last_seen_at_utc`.
6. When `ReturnsCompleteSnapshot` is true and the enumeration ended without error, variants in the summary but absent from the poll get one observation with `price = NULL, quantity = 0`.
7. Update `connector_health`.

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

| Connector | Endpoint | Authentication | Published limit | Default interval | Status |
|---|---|---|---|---|---|
| `Skinport` | `GET api.skinport.com/v1/items?app_id=730&currency=USD` | none; `Accept-Encoding: br` required | 8 requests per 5 minutes; cached 5 minutes | 300 | Verified in research |
| `Waxpeer` | `GET api.waxpeer.com/v1/prices?game=csgo` | optional key | unknown | 600 | Verify |
| `BitSkins` | `GET api.bitskins.com/market/insell/730` | none | unknown | 600 | Verify |
| `MarketCsgo` | `GET market.csgo.com/api/v2/prices/USD.json` | none | about 5 per second with key | 600 | Verify; check sanctions exposure before display |
| `WhiteMarket` | public price export per application | none | not applicable | 900 | Verify URL |
| `DMarket` | aggregated-prices endpoint, batched by title | key pair, signed requests | per endpoint group | 1800 | Verify |
| `CsFloat` | `GET csfloat.com/api/v1/listings?market_hash_name=…` | key in `Authorization` | in response headers | 1 request per 3 seconds; 7200 per cycle for the top 2,000 variants (`RequiresItemList`), the rest every 48 hours as budget allows | Verify; ask permission |
| `SteamCommunityMarket` | `GET steamcommunity.com/market/search/render/?appid=730&norender=1&start=…&count=100` | none | unpublished; about 20 per minute observed | 1 request per 15 seconds, one pass every 21600; **disabled by default** | Grey area (DATA-4); counts as one marketplace in reference prices when displayed (product specification section 4), and no page, index or calculator may depend on it |
| `EuropeanCentralBank` (not a marketplace) | `ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` | none | none | daily 15:30 | Verify URL |

Catalogue source: the ByMykel CSGO-API JSON files fetched every 6 hours from a configured Git reference, validated, with the last good copy kept on the `catalogue-data` volume. Verify file paths and licence.

## 6. Public API

Host `api.virtualeconomyindex.com`, project `VirtualEconomyIndex.Api`. The version is the first path segment; a breaking change creates `/v2/` and `/v1/` stays for 12 months.

| Route | Returns |
|---|---|
| `GET /v1/games` | games |
| `GET /v1/games/{gameSlug}/items?page=&pageSize=` | items with reference price (page size at most 500) |
| `GET /v1/games/{gameSlug}/items/{itemSlug}` | item, variants, reference prices |
| `GET /v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/prices` | current price per marketplace (only marketplaces with `allows_api_redistribution = 1`, DATA-5) |
| `GET /v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/history?interval=&from=&to=` (`interval` is `hourly` or `daily`) | reference price history; range limited by tier |
| `GET /v1/games/{gameSlug}/movers?window=&direction=` | movers snapshot |
| `GET /v1/indexes`, `/v1/indexes/{indexSlug}`, `/v1/indexes/{indexSlug}/values?from=&to=`, `/v1/indexes/{indexSlug}/constituents` | indexes |
| `GET /v1/marketplaces` | marketplaces and fees |
| `GET /v1/exchange-rates` | latest rates |
| `GET /openapi/v1.json` | OpenAPI document (`Microsoft.AspNetCore.OpenApi`), public, cached 3600 |
| `GET /embed/v1/items/{gameSlug}/{itemSlug}/card` | HTML card for an inline frame |
| `GET /embed/v1/indexes/{indexSlug}/chart`, `/embed/v1/indexes/{indexSlug}/badge.svg` | HTML chart, SVG badge |

**Authentication.** Header `Authorization: Bearer <key>`. A key is `vei_` + 40 random base-62 characters, shown once, stored as a SHA-256 hash with its first 8 characters as a visible prefix (`api_keys`). Keys are created under `/account/api-keys/`. Embeds need no key.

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

**Arbitrage export (REPO-1).** The arbitrage application may call this API over the internal Docker network (`http://api:8080`) with a key of the internal tier `Internal` (no limits). It gets no database access.

## 7. Accounts, notifications and billing

**Identity (TECH-11).** ASP.NET Core Identity with `IdentityUser<long>` subclass `ApplicationUser`, stored through the main context in tables `users`, `user_external_logins`, `user_tokens`, `user_claims`, `roles`, `user_roles`, `role_claims`. No password hash is ever set. Data protection keys persist on the `data-protection-keys` volume so sessions survive deploys.

| Flow | Steps |
|---|---|
| Steam OpenID | `/account/sign-in/steam/` → Steam → callback → find or create user by `(Steam, steamIdentifier)` → session. Package `AspNet.Security.OpenId.Steam` (verify a release for .NET 10). Steam gives no email; the account page asks for one before email alerts can be used |
| Magic link | POST email → `magic_link_tokens` row (SHA-256 of a 32-byte random token, expiry 15 minutes, single use) → outbox email → `GET /account/sign-in/confirm/?token=` shows a confirm button → POST consumes the token → session. The response to the first POST is identical whether or not the email is known |
| Google | `Microsoft.AspNetCore.Authentication.Google`; an account is linked by verified email |

Session: cookie of section 3.6, 30 days sliding, security stamp revalidated every 30 minutes. `/account/` pages are `noindex`, never cached.

**Entitlements.** `IEntitlementService.GetAsync(long userIdentifier)` (`Web/Features/Accounts/`) returns `Entitlements(PlanName, MaximumAlerts, MaximumPortfolios, HistoryDays, ShowAdvertising, CanExportCsv, ApiTierName)`, computed from the `entitlements` row and `Plans:<PlanName>` configuration, cached 60 seconds per user. Every limit is checked on the server at the write or read that it protects.

**Notification outbox.** Any code that wants to notify inserts one `notification_outbox` row in the same transaction as its business change. `NotificationDispatchJob` claims due rows, resolves the template in `Notifications/Templates/`, and calls the channel's `INotificationSender`:

```csharp
public interface INotificationSender
{
    NotificationChannelType ChannelType { get; }
    Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
```

Senders are discovered through dependency injection; each has a switch `Notifications:Channels:<ChannelName>:Enabled`.

**Outbound marketplace links (MON-5).** Every link to a marketplace is `GET /go/{marketplaceSlug}/` with the query parameters `item`, `variant` and `placement` (section 5 of the decisions file; monetisation plan section 5.2) (`Web/Features/Affiliates/`), rendered with `rel="sponsored nofollow noopener"` and a visible label when `AffiliateEnabled` is true. The endpoint inserts an `affiliate_clicks` row, builds the target from `listing_url` or `AffiliateUrlTemplate`, and answers 302 with `no-store`. `/go/` is disallowed in `robots.txt`.

**Billing webhook.** `POST /webhooks/billing/{providerName}` (`Web/Features/Billing/`): verify the signature, insert the raw event into `billing_webhook_events` (unique provider event identifier; a duplicate returns 200), then apply it to `subscriptions` and `entitlements` in one transaction. The provider is hidden behind `IBillingProvider` (`CreateCheckoutUrlAsync`, `CreateCustomerPortalUrlAsync`, `ParseWebhookAsync`). The provider, products and prices are decided in `docs/05-monetisation-plan.md` (MON-3).

## 8. Configuration reference

Configuration is JSON fragments, one per feature, named `Configuration/<ProjectShortName>.<FeatureName>.json`, plus `appsettings.json` for host-level keys and environment variables for overrides and secrets (TECH-13). Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`.

| Key | Type | Default | Meaning |
|---|---|---|---|
| `ConnectionStrings:VirtualEconomyIndex` | string | none (secret) | MySQL connection; must include `AllowLoadLocalInfile=true` |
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
| `Jobs:<Name>:Enabled` | bool | true | Job switch |
| `Jobs:<Name>:IntervalSeconds` / `DailyAtUtc` | int / `HH:mm` | per 4.2 | Schedule; exactly one is set |
| `Jobs:<Name>:TimeoutSeconds`, `StartupDelaySeconds` | int | 600, 10 | Run limits |
| `Retention:RawObservationDays` | int | 14 | DATA-2 |
| `Retention:HourlyRollupDays` | int | 90 | DATA-2 |
| `Retention:JobRunDays`, `AlertEventDays`, `AffiliateClickDays`, `NotificationOutboxDays`, `WebhookEventDays` | int | 30, 365, 730, 30, 90 | `DataRetentionJob` |
| `Partitioning:MonthsCreatedAhead` | int | 3 | Future monthly partitions kept ready (rollup tables) |
| `Partitioning:DaysCreatedAhead` | int | 7 | Future daily partitions kept ready (`price_observations`, TECH-3) |
| `ReferencePrice:MaximumAgeMinutes` | int | 360 | Summary older than this is stale and ignored (product specification section 2.3; equals `Freshness:StaleAfterMinutes`) |
| `Freshness:AgeingAfterMinutes`, `Freshness:StaleAfterMinutes`, `Freshness:ExpiredAfterMinutes` | int | 15, 360, 4320 | Display states of a price: ageing dot, "Stale" label, row not shown (product specification section 2.3; design system section 4.0) |
| `ReferencePrice:MinimumMarketplaces` | int | 1 | Sources needed |
| `ReferencePrice:OutlierFactor` | decimal | 2.0 | With 3 or more sources, drop prices above factor × median or below median ÷ factor |
| `Indexes:Definitions:<IndexSlug>:Name`, `GameSlug`, `SelectionRule`, `ConstituentCount`, `Weighting`, `RebalanceDayOfMonth`, `BaseValue`, `BaseDateUtc` | mixed | per index; base 1000 | Index definitions (POS-3) |
| `Indexes:MinimumCoveragePercent` | int | 90 | Below this the value is not published |
| `Movers:Windows`, `Movers:ListSize`, `Movers:MinimumPrice`, `Movers:MinimumMarketplaces` | list, int, decimal, int | `24-hours,7-days,30-days`; 50; 1.00; 3 | Movers filters (product specification section 3.9) |
| `IndexationGate:Paused` | bool | false | Freeze releases |
| `IndexationGate:CohortSizes` | list | 300, 1500, 5000, 10000, 20000 (pages added per cohort) | SEO-2 |
| `IndexationGate:RequiredIndexedPercent`, `MinimumCohortAgeDays` | int | 70, 14 | Condition to open the next cohort |
| `IndexationGate:Rules:<PageType>:MinimumMarketplaces`, `MinimumHistoryDays` | int | Item 3, 30; Variant 3, 30; Container 3, 30 | Data-quality rule (SEO-1; product specification section 3) |
| `Sitemaps:MaximumUrlsPerFile` | int | 10000 | SEO-5 |
| `IndexNow:Enabled`, `IndexNow:Key` | bool, string | false, secret | IndexNow |
| `Caching:Policies:<Name>:DurationSeconds`, `SharedMaximumAgeSeconds` | int | per 3.3 | Cache durations |
| `Caching:MaximumItemTagsPerRun` | int | 500 | See 3.4 |
| `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken` | string | secret | Purge API |
| `RateLimiting:<Name>:PermitLimit`, `WindowSeconds` | int | per 3.8 | Site limits |
| `Api:Tiers:<TierName>:RequestsPerMinute`, `RequestsPerDay`, `HistoryDays` | int | per 6 | API tiers |
| `Plans:<PlanName>:MaximumAlerts`, `MaximumPortfolios`, `HistoryDays`, `ShowAdvertising`, `CanExportCsv`, `ApiTierName` | mixed | Free 5, 1, 90, true, false, Free; Plus 50, unlimited, all, false, true, Free; Pro 500, unlimited, all, false, true, Pro | MON-1, MON-2 |
| `Advertising:Enabled`, `Advertising:Network`, `Advertising:Slots:<SlotName>:Enabled` | bool, string, bool | false, `None`, false | MON-4, MON-7. Slot names: `Leaderboard`, `Rail`, `InContent`, `AfterContent`, `Anchor` (design system section 3.5) |
| `Consent:Enabled`, `Analytics:GoogleAnalyticsEnabled` | bool | false | MON-6, HOST-7 |
| `Features:<FeatureName>` | bool | false until released | Flags: `Accounts`, `Alerts`, `Portfolios`, `InventoryValue`, `Billing`, `PublicApi`, `Embeds`, `CurrencySelector`, `InteractiveChart` |
| `Notifications:Channels:<ChannelName>:Enabled` and credentials | bool, secret | false | Senders |
| `Authentication:Steam:ApplicationKey`, `Authentication:Google:ClientId`, `ClientSecret` | string | secret | Sign-in |
| `Security:ImageSources`, `Security:ContentSecurityPolicy:Additional*Sources` | list | Steam image hosts | Content security policy |
| `Sentry:Dsn`, `OpenTelemetry:Endpoint`, `OpenTelemetry:Headers` | string | secret | Monitoring |

## 9. Environments and delivery

### 9.1 Local development

```bash
cp infrastructure/development.env.example infrastructure/development.env
docker compose -f infrastructure/compose.development.yaml up -d mysql      # MySQL 8.4 on localhost:3307
dotnet run --project site/src/VirtualEconomyIndex.Worker -- --migrate      # apply migrations, create partitions
dotnet run --project site/src/VirtualEconomyIndex.Worker -- --seed-sample-data
dotnet run --project site/src/VirtualEconomyIndex.Web                      # http://localhost:5080
dotnet run --project site/src/VirtualEconomyIndex.Api                      # http://localhost:5081
dotnet run --project site/src/VirtualEconomyIndex.Worker                   # jobs; all connectors disabled
```

`appsettings.Development.json` holds the local connection string (`Server=localhost;Port=3307;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only;AllowLoadLocalInfile=true`). Every host accepts `--migrate` (runs `DatabaseMigrator.RunAsync` from Data and exits); the worker also accepts `--seed-sample-data` and `--run-job <Name>` (one run, then exit). The Web project build runs the Tailwind standalone binary (TECH-5).

### 9.2 Compose files

| File | Services |
|---|---|
| `infrastructure/compose.development.yaml` | `mysql` |
| `infrastructure/compose.production.yaml` | `caddy`, `web`, `api`, `worker`, `mysql`, `backup`, `uptime-kuma`; a marked placeholder where the arbitrage plan adds `arbitrage` |
| `infrastructure/compose.staging.yaml` | `staging-web`, `staging-api`, `staging-worker` on the production network, using database `virtualeconomyindex_staging` on the same MySQL container |

Image tags come from `WEB_IMAGE_TAG`, `API_IMAGE_TAG`, `WORKER_IMAGE_TAG` in the environment file. Staging runs with every connector disabled (so source limits are not consumed twice); `infrastructure/scripts/refresh-staging-database.sh` copies the catalogue and the last 7 days of rollups from production. MySQL listens only on the internal network. Memory limits: `web` 512 MB, `api` 256 MB, `worker` 768 MB, staging containers 256 MB each, `arbitrage` 1 GB reserved.

MySQL settings (`infrastructure/mysql/conf.d/virtualeconomyindex.cnf`): image `mysql:8.4.<patch>` pinned; `innodb_buffer_pool_size=3G`; `innodb_redo_log_capacity=1G`; `innodb_flush_log_at_trx_commit=2`; `innodb_flush_method=O_DIRECT`; `local_infile=ON`; `max_connections=150`; `default-time-zone='+00:00'`; `character-set-server=utf8mb4`; `collation-server=utf8mb4_0900_ai_ci`; `skip-log-bin`; `ngram_token_size=2`.

### 9.3 Caddyfile layout

`infrastructure/caddy/Caddyfile` (image built with the Cloudflare DNS module so certificates are issued by DNS challenge behind the proxy; fallback: a Cloudflare origin certificate mounted as files):

```
{
    email {$ACME_EMAIL}
    servers { trusted_proxies static {$CLOUDFLARE_ADDRESS_RANGES} }
}
(common) {
    tls { dns cloudflare {$CLOUDFLARE_DNS_API_TOKEN} }
    encode zstd gzip
    log { output stdout
          format json }
}
virtualeconomyindex.com        { import common
                                 reverse_proxy web:8080 }
www.virtualeconomyindex.com    { import common
                                 redir https://virtualeconomyindex.com{uri} 301 }
api.virtualeconomyindex.com    { import common
                                 reverse_proxy api:8080 }
staging.virtualeconomyindex.com {
    import common
    basic_auth { {$STAGING_USER} {$STAGING_PASSWORD_HASH} }
    header X-Robots-Tag "noindex, nofollow"
    handle_path /_api/* { reverse_proxy staging-api:8080 }
    reverse_proxy staging-web:8080
}
import sites/*.caddy    # reserved: the arbitrage plan adds sites/arbitrage.caddy
```

This plan creates `infrastructure/caddy/sites/` with a `.gitkeep` only.

### 9.4 GitHub Actions

| Workflow | Trigger | Steps |
|---|---|---|
| `site-pull-request.yaml` | every pull request (always runs, so it can be a required check) | restore, `dotnet build -warnaserror`, unit and integration tests, end-to-end smoke tests, `gitleaks` |
| `site-web.yaml` | push to `main` or tag `v*`, paths `site/src/VirtualEconomyIndex.Web/**`, `…Domain/**`, `…Data/**`, `site/Directory.*`, `content/**` | build, test, `dotnet publish /t:PublishContainer`, push `ghcr.io/<owner>/virtualeconomyindex-web:<commit>`, deploy |
| `site-api.yaml` | same with `…Api/**`, Domain, Data | same for `api` |
| `site-worker.yaml` | same with `…Worker/**`, `…Ingestion/**`, `…Notifications/**`, Domain, Data, `content/**` | same for `worker` |
| `infrastructure.yaml` | paths `infrastructure/**` | validate Compose files and Caddyfile; copy to the server; reload Caddy |

A push to `main` deploys staging; a tag `v<major>.<minor>.<patch>` builds all three images with that tag and deploys production (HOST-5). Deploy jobs use `concurrency: deploy-<environment>` so they run one at a time. The deploy step runs over SSH:

```bash
infrastructure/scripts/deploy.sh <environment> <service> <image-tag>
# 1. set <SERVICE>_IMAGE_TAG in /opt/virtualeconomyindex/<environment>.env
# 2. docker compose pull <service>
# 3. docker compose run --rm <service> --migrate      (takes GET_LOCK('virtualeconomyindex-migrations', 120))
# 4. docker compose up -d <service>
# 5. poll /health/ready for 60 seconds; on failure restore the previous tag, up -d, exit 1
# 6. web only: Cloudflare purge everything
```

**Migrations at deploy.** Migrations are expand-only within a release: add tables, nullable columns and indexes; never rename or drop something the previous image reads. Removal happens one release later. Therefore any service may run the migration first and the others keep working. **Rollback** is `deploy.sh production <service> <previous-tag>`; migrations are not reverted.

### 9.5 Secrets (names only)

GitHub: `DEPLOY_SSH_PRIVATE_KEY`, `DEPLOY_HOST`, `DEPLOY_USER`. Server environment files: `ConnectionStrings__VirtualEconomyIndex`, `MYSQL_ROOT_PASSWORD`, `MYSQL_APPLICATION_PASSWORD`, `MYSQL_STAGING_PASSWORD`, `CLOUDFLARE_DNS_API_TOKEN`, `Cloudflare__ApiToken`, `Cloudflare__ZoneIdentifier`, `R2_ACCESS_KEY_IDENTIFIER`, `R2_SECRET_ACCESS_KEY`, `R2_ENDPOINT`, `R2_BUCKET_NAME`, `BACKUP_ENCRYPTION_PASSPHRASE`, `STAGING_USER`, `STAGING_PASSWORD_HASH`, `ACME_EMAIL`, `Sentry__Dsn`, `OpenTelemetry__Endpoint`, `OpenTelemetry__Headers`, `Connectors__<Name>__ApiKey`, `Connectors__DMarket__ApiSecret`, `Authentication__Steam__ApplicationKey`, `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `IndexNow__Key`, `Notifications__Channels__<ChannelName>__…`, `Billing__<ProviderName>__…`, `SearchConsole__ServiceAccountJson`.

### 9.6 Backups and restore (HOST-6)

The `backup` container runs `infrastructure/scripts/backup-database.sh` daily at 02:30: `mysqldump --single-transaction --quick --routines --no-tablespaces virtualeconomyindex`, with `--ignore-table` for the data of `price_observations` (its structure is dumped separately with `--no-data`), piped through `zstd` and `age` encryption to `r2:<bucket>/daily/<date>.sql.zst.age`. The dump of the first day of each month is also copied to `monthly/`. The script deletes daily copies older than 30 days and monthly copies older than 12 months, then inserts a `job_runs` row named `DatabaseBackup` with the size. Expect to exceed the free 10 GB of R2 within months; budget a few dollars a month.

Restore (`infrastructure/scripts/restore-database.sh <object> <target-database>`): download, decrypt, load into the target database, run `--migrate`, run `PartitionMaintenanceJob` once. The monthly restore test loads the newest dump into `virtualeconomyindex_restore_test`, compares row counts of `items`, `price_rollups_daily` and `users` with production (within 1 day of growth), drops the database, and records the result in `docs/tasks/done/`.

### 9.7 Monitoring and logs (HOST-7)

| Signal | Source | Warning | Critical |
|---|---|---|---|
| Home page, an item page, `/health/ready` on site and API | Uptime Kuma, every 60 seconds | 1 failure | 3 failures |
| Certificate expiry | Uptime Kuma | 14 days | 5 days |
| Disk used | node metrics | 70 percent | 85 percent |
| Memory available | node metrics | under 15 percent for 10 minutes | under 5 percent |
| HTTP 5xx share at origin | OpenTelemetry | 1 percent over 5 minutes | 5 percent |
| Origin time to first byte, 95th percentile | OpenTelemetry | 800 ms | 2,000 ms |
| Connector without success | `connector_health` | 3 intervals | 12 intervals |
| Fresh summaries (seen within 6 hours) | SQL metric | under 80 percent | under 50 percent |
| Job consecutive failures | `job_runs` | 2 | 3 |
| Notification outbox oldest pending | SQL metric | 5 minutes | 30 minutes |
| MySQL connections | MySQL metric | 70 percent of maximum | 90 percent |
| Newest backup age | `BackupSupervisionJob` | — | 26 hours |

Alerts go to the owner by Telegram and email. Logs are JSON lines on standard output (`AddJsonConsole`, timestamps in Coordinated Universal Time) with fields `timestamp`, `level`, `category`, `message`, `traceId`, `jobName`, `jobRunIdentifier`, `connectorName`. Docker keeps 5 files of 50 MB per container. Logs never contain email addresses, tokens, keys or full client addresses.

## 10. Performance and capacity

| Budget | Value |
|---|---|
| Time to first byte from the edge cache | at most 200 ms |
| Origin, output-cache hit | at most 20 ms |
| Origin, output-cache miss, 95th percentile | item page 200 ms; list page 400 ms |
| SQL statements per uncached page | at most 8 |
| HTML, compressed | at most 60 KB |
| CSS / first-party script, compressed (TECH-6) | 30 KB / 100 KB (30 KB on every page plus the lazy chart) |
| Largest contentful paint / interaction to next paint / layout shift (build targets) | 1.8 s / 150 ms / 0.05 |

Load, assuming peak = 10 × average, 85 to 95 percent of HTML served at the edge, and crawler traffic equal to human traffic:

| Page views per month | Average per second | Origin HTML requests per second at peak | Server |
|---|---|---|---|
| 100 thousand | 0.04 | under 1 | 4 cores, 8 GB |
| 1 million | 0.4 | 1 to 2 | 4 cores, 8 GB |
| 10 million | 4 | 6 to 12 | 8 cores, 16 GB, or split the database |

The database, not web traffic, sets the size. On 8 GB: buffer pool 3 GB (rule: 40 percent of memory while the server is shared; 50 to 60 percent on a 16 GB server), about 0.7 GB other MySQL memory, 2.3 GB application containers, 1 GB arbitrage, 1 GB operating system and file cache. Page queries read only `reference_prices`, `marketplace_listing_summaries` and rollups by primary key, so the hot set fits in memory.

Upgrade path: (1) resize to 16 GB and set the buffer pool to 8 GB; (2) move MySQL to a second server on a private network; (3) add Redis as a shared output cache and a second `web` container; (4) add a read replica for `web` and `api`; (5) Meilisearch for search (TECH-10).

## 11. Security and privacy

| Threat | Mitigation |
|---|---|
| Direct attack on the origin | Firewall admits only Cloudflare ranges on 80 and 443, SSH by key from the owner's addresses; MySQL not published |
| SQL injection | Entity Framework Core or parameterised SQL only; an analyser forbids string-built SQL |
| Cross-site scripting | Razor encoding; no `Html.Raw` except sanitised Markdown; strict content security policy |
| Cross-site request forgery | Anti-forgery on every POST; `SameSite=Lax` |
| Account takeover | No passwords; single-use hashed tokens; rate limits; security stamp |
| Cache poisoning or personal data in cache | No cookies or `Set-Cookie` on public routes; cache key ignores unknown query parameters only where canonical; test in section 12 |
| Abuse and scraping | Cloudflare firewall, origin rate limits, API keys |
| Server-side request forgery | Outbound hosts come from configuration only; user-supplied webhook URLs must be HTTPS, resolve to public addresses, and are called with a 5-second timeout and no redirects |
| Leaked secrets | Environment files readable by root only; `gitleaks` in continuous integration; keys stored hashed |
| Malicious webhook | Signature check, idempotency table |
| Supply chain | Central package versions, lock files, Dependabot weekly for NuGet, Docker and Actions; base images pinned by digest |

Personal data:

| Data | Table | Retention |
|---|---|---|
| Email, display name, Steam identifier, Google subject | `users`, `user_external_logins` | until account deletion |
| Notification targets (chat identifiers, push subscriptions, webhook URLs) | `notification_channels` | until removed or account deletion |
| Watchlists, alerts, portfolios | their tables | until account deletion |
| Subscription and provider customer identifier | `subscriptions` | kept with the user reference removed after deletion, for bookkeeping |
| Client address | Caddy logs only; `affiliate_clicks` stores a daily-salted hash | logs 30 days; clicks 24 months (data sources document section 8.1) |
| API usage | `api_usage_counters` | 24 months |

`/account/export/` returns one JSON file with every row that references the user. `/account/delete/` (confirmed by re-authentication) deletes the user and all dependent rows in one transaction, anonymises `subscriptions`, and enqueues a confirmation email. Cloudflare Web Analytics sets no cookie; no consent banner is needed until advertising or Google Analytics is enabled (MON-6).

## 12. Testing strategy

| Level | What | Where |
|---|---|---|
| Unit (xUnit) | Fee and index mathematics, slug generation, calculators, reference-price rule, change detection, connector parsing from fixtures, rate-limit handler, page model logic with fake queries, options validation, architecture rules | `tests/<Project>.Tests`, no database, no network |
| Integration (xUnit + Testcontainers, `mysql:8.4`) | Migrations apply to an empty database; every query against seeded data; bulk writer and write-on-change; rollup and partition jobs; `WebApplicationFactory` tests per page: status code, canonical, robots, no `Set-Cookie`, cache headers, required content; API envelope and limits | trait `Category=Integration` |
| End-to-end (Playwright) | One smoke test per page type with JavaScript on and off, sign-in by magic link, create an alert, currency selector, accessibility scan | `tests/VirtualEconomyIndex.EndToEnd`, trait `Category=EndToEnd` |

Fixtures: `DatabaseFixture` starts one MySQL container per test assembly, applies migrations once and loads the sample data set (data model section 5); `ResetAsync` truncates non-reference tables between test classes. Time is injected with `TimeProvider`; tests use `FakeTimeProvider`. Connector fixtures are described in section 5.3.

Commands every task runs before opening its pull request (TECH-8):

```bash
dotnet build site/VirtualEconomyIndex.slnx -warnaserror
dotnet test  site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"
dotnet test  site/tests/VirtualEconomyIndex.EndToEnd        # only for tasks that change pages
```

Continuous integration budget for a pull request: 10 minutes in total (build 2, unit 1, integration 4, end-to-end smoke 3). A test slower than 5 seconds needs a comment saying why.
