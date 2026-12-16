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

Only `worker` calls marketplaces. Only `web` handles accounts. `web`, `api` and `worker` share one database and no other state; they never call each other over HTTP. The one exception is `LinkGraphJob` (section 4.2), which reads rendered public pages from `web` the way a crawler would.

**Page view, cache hit.** Browser → Cloudflare. The cache rule (section 3.5) finds a fresh copy and answers. The origin is not contacted.

**Page view, cache miss.** Cloudflare → Caddy → `web`. Middleware order: forwarded headers, trailing-slash and lowercase redirect, redirect table lookup, rate limiter, security headers, output cache, routing, page. On an output-cache hit the stored response is returned (budget 20 ms). Otherwise the page model calls one or more read-model queries (each cached in memory), renders, and the response is stored in the output cache with its tags and returned with `Cache-Control` and `Cache-Tag` headers, which Cloudflare stores.

**Marketplace to rendered page.**

1. `ConnectorPollingJob` calls the marketplace through the connector's rate-limited `HttpClient`.
2. The connector yields `MarketplaceObservation` records.
3. The pipeline matches each record to an `item_variants` row by market hash name, converts the price to United States dollars, rejects an observation more than 10 times away from the last reference price (PROD-4), and compares with `marketplace_listing_summaries`.
4. Changed rows are bulk-inserted into `price_observations` with `MySqlBulkCopy`; summaries are upserted (DATA-2).
5. `ReferencePriceJob` recomputes `reference_prices` for changed variants and writes `cache_invalidation_events`.
6. `HourlyRollupJob` and `DailyRollupJob` build the history tables; index (hourly, PROD-3), movers and capitalisation jobs read reference prices.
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
| `Owner/Indexation/` | `/account/owner/indexation/`, `/account/owner/indexation/{cohortNumber:int}/{checkDate}/` (the owner's indexation dashboard; role `Owner`; the folder is outside `Account/` because workstream SEO owns it, and the URL stays under `/account/` because the session cookie is scoped there, HOST-2) |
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
| `ShareCard` | `/images/share-cards/…` (section 3.9) | 86400 | `public, max-age=86400, s-maxage=86400` | `item:{itemIdentifier}` or `index:{indexIdentifier}`; never evicted by price changes |
| none | `/account/`, `/search/`, `/health/`, `/go/`, `/share/` | not cached | `private, no-store` | |

A 404 is sent with `public, s-maxage=60`; a 5xx with `no-store`. Responses carry `ETag` (hash of body) and answer conditional requests with 304. Maintenance returns 503 with `Retry-After`.

### 3.4 Invalidation

- Producers (worker jobs) insert rows into `cache_invalidation_events` (`tag`, `purges_edge`).
- `ReferencePriceJob` writes one `item:{itemIdentifier}` row per changed item when at most `Caching:MaximumItemTagsPerRun` (500) items changed, otherwise one `prices:{gameIdentifier}` row. Price changes never set `purges_edge`.
- `web` and `api` run `CacheInvalidationListener` (hosted service): every 15 seconds it reads events with an identifier above the last seen one and calls `IOutputCacheStore.EvictByTagAsync` and `HybridCache.RemoveByTagAsync`.
- Structural events (new item or case released, index daily close, index-state change, content import, marketplace display switch) set `purges_edge = 1`. `CacheInvalidationJob` in the worker sends those tags to the Cloudflare purge API in batches of 30. Verify that purge by cache tag is available on the free plan and its rate limit; if not, purge by URL from the entity's known paths.
- Every deploy of `web` ends with one "purge everything" call.

### 3.5 Cloudflare rule and headers

One cache rule: host `virtualeconomyindex.com`, method GET or HEAD, path does not start with `/account/`, `/search/`, `/health/`, `/go/`, `/share/` or `/webhooks/` → eligible for cache, edge time to live "respect origin", cache key ignores cookies. A second rule does the same for `api.virtualeconomyindex.com/embed/*`. Public responses never contain `Set-Cookie`; an integration test asserts this for every public route. Verify how Cloudflare treats `stale-while-revalidate` on the free plan.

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

Client address comes from `CF-Connecting-IP`, trusted only when the connection arrives from Caddy.

| Limiter (`RateLimiting:<Name>`) | Scope | Default |
|---|---|---|
| `Pages` | per address, all origin page requests | 120 per minute |
| `Search` | per address | 30 per minute |
| `SignIn` | per address, sign-in starts | 10 per 15 minutes |
| `MagicLink` | per email address | 3 per hour |
| `AccountWrite` | per user, POST under `/account/` | 60 per minute |
| `InventoryLookup` | per address, profiles submitted to the inventory value tool | 5 per hour |
| `NewsletterSignUp` | per address | 5 per hour |
| `ShareCard` | per address, share-card images not served from cache | 30 per minute |

Rejections return 429 with `Retry-After`.

Security headers on every response: `Strict-Transport-Security: max-age=31536000; includeSubDomains`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: geolocation=(), camera=(), microphone=()`, and this content security policy (no inline style; no nonces because HTML is cached; the one inline head script of section 3.6 is static, so it is allowed by its SHA-256 hash, which the build computes and writes into the policy):

```
default-src 'self'; script-src 'self' 'sha256-<hash of the inline head script>' https://static.cloudflareinsights.com;
style-src 'self'; img-src 'self' data: <Security:ImageSources>; font-src 'self';
connect-src 'self' https://cloudflareinsights.com; frame-ancestors 'none';
base-uri 'self'; form-action 'self'
```

Additional sources for advertising and consent come from `Security:ContentSecurityPolicy:Additional*Sources` and are added only when `Advertising:Enabled` is true.

Anti-forgery: every POST under `/account/` validates the anti-forgery token (form field, or header `RequestVerificationToken` taken from `state.json`). `/webhooks/…` is exempt and validates a provider signature instead.

Health: `GET /health/live` (process up, no dependencies) and `GET /health/ready` (database reachable, migrations applied) on `web` and `api`. The worker writes `/tmp/worker-heartbeat` every 30 seconds for the container health check.

### 3.9 Share cards and the rasteriser

The share card is a PNG of 1200 by 630 pixels, always in the dark theme, with the layout of `docs/09-interface-design-system.md` section 4.11. It is the `og:image` of item, case and index pages and the image of the public inventory value card.

**Rasteriser.** The server builds the card as an SVG document from the template in `Web/Components/ShareCard/` and turns it into a PNG with **`Svg.Skia`** (MIT licence), which draws SVG with **`SkiaSharp`**; the native library for the Linux containers comes from the package `SkiaSharp.NativeAssets.Linux.NoDependencies`, so the container image needs no extra system libraries. Verify, in the task that adds the packages (`packages: yes`): the package versions that run on `net10.0` in the `mcr.microsoft.com/dotnet/aspnet:10.0` image; that the card's text renders with the bundled fonts (weight 600, tabular figures); and render time and memory against the budget below. No headless browser is used, and no system fonts: the two font files of the design system are loaded from `ShareCards:FontDirectory` into a private font collection at start.

The contract lives in `VirtualEconomyIndex.Data/Imaging/` because `web` and `worker` both draw images and Data is the one project both reference that may carry packages:

```csharp
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);
}
```

The worker's distribution jobs use the same service for the chart images of automated posts (1200 by 675, and 1080 by 1920 for the weekly recap; growth playbook section 5.1) and write them to the `generated-images` volume, which `web` serves read-only under `/images/posts/`.

| Route (all on `web`) | Returns |
|---|---|
| `GET /images/share-cards/{gameSlug}/items/{itemSlug}.png` | card of an item (reference price of the default variant) |
| `GET /images/share-cards/{gameSlug}/cases/{containerSlug}.png` | card of a case |
| `GET /images/share-cards/indexes/{indexSlug}.png` | card of an index, value with two decimals |
| `GET /share/{shareToken}/card.png` | inventory value card from `portfolios.share_card_snapshot`; 404 when `is_share_enabled` is 0; `no-store` |

Rules: the three public card routes use the output-cache policy `ShareCard` (86400 seconds, the "cached for 24 hours" of the search playbook section 3.7) and are cached at the edge; a card is rendered at most once a day per page and is not evicted by price changes. They return 404 for a `Hidden` page. At most `ShareCards:MaximumConcurrentRenders` (2) renders run at once; further requests wait up to 5 seconds and then receive the static card. Budget per render: 150 ms and 40 MB. Cards carry no item art (data sources document section 2.2). While `Features:ShareCards` is false, `PageMetadata` points `og:image` at the static `/images/social-default.png` and the card routes return 404.

`/share/{shareToken}/` is a Razor Page with the card image, the figures as text and a "Value your own inventory" button. It is `noindex, nofollow`, never cached, and returns 404 the moment the owner revokes the card or deletes the account.

## 4. Worker

### 4.1 Job runner rules

- Schedule per job from `Jobs:<Name>`: `Enabled`, `IntervalSeconds` or `DailyAtUtc` (`HH:mm`), `TimeoutSeconds`, `StartupDelaySeconds`. A job with `DailyAtUtc` may also set `DaysOfWeek` (list of day names; weekly jobs) or `DayOfMonth` (1 to 28; monthly jobs); without them it runs every day. A run never overlaps itself: the next tick waits.
- Before each run the runner takes the MySQL lock `GET_LOCK('job:<Name>', 0)`; if it is held the run is skipped.
- The runner inserts a `job_runs` row at start and updates it at the end with status, counts, summary and error text. Exceptions are caught, logged, sent to Sentry, and the loop continues.
- Every job logs at start (name, run identifier), at end (duration, processed, failed) and the job-specific counts below. After 3 consecutive failures the runner logs at `Critical`.
- Every job is idempotent: running it twice with the same input leaves the same rows.

### 4.2 Jobs

| Job (`Jobs:<Name>`) | Default schedule | Reads → writes | Idempotency rule | On failure; must log |
|---|---|---|---|---|
| `CatalogueImportJob` | 21600 (every 6 hours, data sources document section 2.1); also at start when `items` is empty | catalogue source files → `items`, `item_variants`, `containers`, `collections`, `rarities`, `slugs` | Upsert by `(game, source_key)`; never deletes; never changes a slug | Keep previous catalogue; abort if the source has over 2 percent fewer entries. Logs added, changed, unchanged |
| `ConnectorPollingJob:<ConnectorName>` | `Connectors:<ConnectorName>:PollingIntervalSeconds` | connector → `price_observations`, `marketplace_listing_summaries`, `connector_health` | Write on change; primary key `(variant, marketplace, observed_at_utc)` with duplicates ignored | Nothing written for a failed poll; health row updated. Logs fetched, matched, unmatched, changed, HTTP status counts |
| `ExchangeRateImportJob` | daily 15:30 (16:30 Central European Time, after the bank publishes; data sources document section 2.11); at first start with an empty table it loads the 90-day file | European Central Bank daily file → `exchange_rates` (DATA-7) | Upsert by `(currency, rate_date)` | Keep last rates; error when newest rate is older than 4 days. Logs rate date |
| `ExchangeRateSecondImportJob` | daily 17:30 (18:30 Central European Time; the second fetch of data sources document section 2.11, for days when the bank publishes late) | same file → `exchange_rates`; the same class as `ExchangeRateImportJob`, registered a second time under this name | Upsert by `(currency, rate_date)`; a no-operation when the first fetch already stored the day's rates | Same. Logs rate date and whether anything changed |
| `HourlyRollupJob` | 600 | `price_observations` → `price_rollups_hourly`, `reference_price_hourly` | Recompute every hour bucket from the previous success minus 1 hour; `INSERT … ON DUPLICATE KEY UPDATE` | Retry next tick. Logs buckets, rows |
| `DailyRollupJob` | 3600 | hourly rollups → `price_rollups_daily`, `reference_price_daily` | Recompute the current and previous day | Same |
| `PartitionMaintenanceJob` | daily 03:00 | `information_schema.partitions` → partitions | Create when absent, drop when expired: daily partitions for `price_observations`, monthly partitions for rollups (data model section 3) | `Critical` when fewer than 2 future partitions exist. Logs created, dropped, table sizes |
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
| `CacheInvalidationJob` | 30 | `cache_invalidation_events` with `purges_edge = 1` → Cloudflare purge API | Sets `edge_purged_at_utc` after success | Retry; events older than 1 hour are abandoned and logged |
| `MarketplaceConfigurationSyncJob` | at start | `Connectors:*`, `Marketplaces:*` → `marketplaces` rows (created when absent; switches updated); `Indexes:Definitions` → `indexes` rows | Upsert by `connector_name` and `configuration_key` | Stop the worker (configuration error) |
| `BackupSupervisionJob` | 3600 | `job_runs` row written by the backup container | Read-only | `Critical` when the newest successful backup is older than 26 hours |
| `DataRetentionJob` | daily 03:30 | deletes expired rows per `Retention:*`, including expired `inventory_imports`, unconfirmed and long-unsubscribed `newsletter_subscriptions`, old `account_deletions`, `notification_throttle_counters` and `export_usage_counters` | Deletes by age in batches of 10,000 | Retry next day |
| `DemandScoreJob` | daily 04:45 (before `IndexStateEvaluationJob`) | `price_rollups_daily`, `marketplace_listing_summaries`, `reference_price_daily`, `items.released_on` → `page_index_states.demand_score`, `demand_score_calculated_at_utc`, `release_priority` | Pure function of the data and `DemandScore:Weights:*`; upsert by page | Keep previous scores. Logs pages scored, pages without volume data, the score at the 50th and 90th percentile |
| `LinkGraphJob` | daily 01:30 | requests every `Indexable` and `NoIndex` page of `page_index_states` and every sitemap URL from `LinkGraph:BaseAddress` (default `http://web:8080`, at most `LinkGraph:RequestsPerSecond`), parses the anchors → `internal_links` (replaced), `page_index_states.inbound_link_count`, `click_depth`, `links_checked_at_utc`, one `link_graph_reports` row | Replaces the graph in one transaction; upsert of the report by `report_date` | Keep the previous graph and write no report when more than 1 percent of requests fail. Logs pages crawled, links found, each orphan-report count; `Warning` when any count is not zero |
| `CrawlerLogAnalysisJob` | daily 01:00 | the previous day's Caddy access log file in `CrawlerLogs:Directory` (section 9.7) → `crawler_hits_daily`, `page_index_states.last_crawled_at_utc`. A crawler is verified by reverse DNS or by its published address ranges (`CrawlerLogs:Crawlers:<CrawlerName>`); the results of verification are cached per address for the run | Recomputes whole days: delete and insert by `hit_date` in one transaction; reruns for the last `CrawlerLogs:ReprocessDays` (2) days | Skip the day and retry next run while the file exists. Logs lines read, lines skipped, hits per crawler, unverified hits, share of 5xx and 429 for Googlebot |
| `IndexationWeeklyCheckJob` | daily 07:00 with `DaysOfWeek` Monday (after `SearchConsoleInspectionJob`) | `page_index_states.search_engine_*`, a spot check of `IndexationGate:SpotCheckPageCount` (200) pages through the URL Inspection API, page impressions and clicks from the Search Console Search Analytics API, `crawler_hits_daily`, `link_graph_reports` → one `indexation_checks` row per open or closed cohort, `page_index_states.search_impressions_*`, `search_clicks_last_180_days`, `release_cohorts.indexed_share`. Verify that both interfaces and their quotas cover this; the Page indexing report itself has no interface, so its two "not indexed" shares are derived from inspection results and can be corrected by hand (`source_name = ManualEntry`) | Upsert by `(cohort, check_date)`; never overwrites a `ManualEntry` row or a hand-entered column | Skip the week; `Warning`. Logs the measurements and the decision per cohort. The job never opens a cohort itself: `IndexStateEvaluationJob` opens the next cohort when the newest row says `OpenNextCohort` and `IndexationGate:Paused` is false |
| `PagePruningJob` | daily 04:30 with `DayOfMonth` 1 | `page_index_states` (`data_quality_failed_since_date`, `released_at_utc`, `search_engine_*`, `search_impressions_*`, `search_clicks_last_180_days`) → `pruned_at_utc`, `prune_reason`, `state = NoIndex`, `content_changed_at_utc`; one `cache_invalidation_events` row per page with `purges_edge = 1` (the sitemap and IndexNow jobs then pick the page up) | The three rules of the search playbook section 2.7 with thresholds from `Pruning:*`; a page already pruned is skipped; hubs (`ItemList`, `Collection`, `Index`, `Marketplace`) are exempt from the two traffic rules | Prune nothing. Stops without pruning and logs `Critical` when more than `Pruning:MaximumPagesPerRun` (500) pages qualify. Logs pages pruned per reason |
| `GameUpdateMonitorJob` | 300 | the public Steam news feed of each game in `GameUpdates:Sources:<GameSlug>:NewsFeedUrl` (through a rate-limited client of the Ingestion project) and the newest hourly `index_values` → `game_updates` (new official posts), event mode start and end, one `notification_outbox` row to the owner per new update or index move | Upsert by `(game, source_name, source_key)`; event mode starts once per update, or once per index move above `GameUpdates:EventMode:IndexMovePercent` (4) within `WindowHours` (6), and ends after `DurationHours` (24) | Retry next tick; error after 12 consecutive failures. Logs posts seen, new updates, event mode changes |
| `SubscriptionReconciliationJob` | daily 01:45 | every `subscriptions` row not `Expired` → `IBillingProvider.GetSubscriptionAsync` → `subscriptions`, `entitlements` (monetisation plan section 7.2). Skipped while `Features:Billing` is false | Writes the provider's state only when it is newer than `updated_at_utc`; the same transaction as the webhook handler uses | Retry next day; rows that could not be fetched are left untouched. Each difference found is logged at `Warning` and sent to Sentry. Logs checked, corrected, failed |
| `InactiveAccountDeletionJob` | daily 04:00 | `users.last_signed_in_at_utc` older than `Accounts:InactiveAfterMonths` (24) minus `Accounts:InactivityWarningDays` (30) and no active subscription → warning email through `notification_outbox`, `users.inactivity_warning_sent_at_utc`; 30 days after the warning without a sign-in → the same deletion as `/account/delete/`, with an `account_deletions` row of reason `Inactivity` (data sources document section 8.1) | Outbox deduplication key `inactivity-warning:<user>:<date of the warning>`; deletion is one transaction per user; a sign-in clears the warning | Retry next day. Never deletes a user without a sent warning that is at least 30 days old. Logs warned, deleted, skipped for subscription |
| `InventoryImportJob` | 5 | `inventory_imports` rows in `Queued` → the public Steam inventory endpoint (Ingestion project; `Inventory:*` limits; DATA-4: no logged-in endpoints) → the row's result and status; for a linked portfolio also `portfolio_holdings`. Skipped while `Features:InventoryValue` is false | Claims rows with `SELECT … FOR UPDATE SKIP LOCKED`; a finished row is never fetched again | Status `SourceUnavailable` after 3 attempts; the previous good import stays in use. Logs fetched, private, failed |
| `PortfolioInventoryRefreshJob` | daily 03:00 | `portfolios` with a `steam_identifier` → one `Queued` `inventory_imports` row each | At most one queued row per portfolio per day | Retry next day |

The dump itself is started by the `backup` container (section 9.6), not by the .NET worker, which has no database client binary and no Docker socket.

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

1. Skip when `Connectors:<ConnectorName>:Enabled` is false (the kill switch, read with `IOptionsMonitor` at every run). Operator action: set `Connectors__<ConnectorName>__Enabled=false` in the environment file and run `docker compose up -d worker`.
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

| Connector | Endpoint | Authentication | Published limit | Default interval | Status |
|---|---|---|---|---|---|
| `Skinport` | `GET api.skinport.com/v1/items?app_id=730&currency=USD` | none; `Accept-Encoding: br` required | 8 requests per 5 minutes; cached 5 minutes | 300 | Verified in research |
| `Waxpeer` | `GET api.waxpeer.com/v1/prices?game=csgo` | optional key | unknown | 600 | Verify |
| `BitSkins` | `GET api.bitskins.com/market/insell/730` | none | unknown | 600 | Verify |
| `MarketCsgo` | `GET market.csgo.com/api/v2/prices/USD.json` | none | about 5 per second with key | 600 | Verify; check sanctions exposure before display |
| `WhiteMarket` | public price export per application | none | not applicable | 900 | Verify URL |
| `DMarket` | aggregated-prices endpoint, batched by title | key pair, signed requests | per endpoint group | 1800 | Verify |
| `CsFloat` | `GET csfloat.com/api/v1/listings?market_hash_name=…` | key in `Authorization` | in response headers | 1 request per 3 seconds; 7200 per cycle for the top 2,000 variants (`RequiresItemList`), the rest every 48 hours as budget allows | Verify; ask permission |
| `SteamCommunityMarket` | `GET steamcommunity.com/market/search/render/?appid=730&norender=1&start=…&count=100` | none | unpublished; about 20 per minute observed | 1 request per 15 seconds, one pass every 21600; **disabled by default** | Grey area (DATA-4); counts as one marketplace in reference prices whenever it is enabled for display (PROD-2; product specification section 4), and no page, index or calculator may depend on it |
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
| `GET /v1/indexes/{indexSlug}/history.csv` | every final daily close of the index as CSV; no key needed (below) |
| `GET /v1/games/{gameSlug}/exports/daily-aggregates.csv?year=` | bulk export: one row per variant per day (reference close, lowest ask, marketplace count, listed quantity); needs a key whose owner has `CanBulkExport` (Pro and metered plans); counted in `export_usage_counters.bulk_export_count`; derived data only (DATA-5) |
| `GET /v1/marketplaces` | marketplaces and fees |
| `GET /v1/search?query=&gameSlug=&limit=` | items, variants and indexes matching a name (`query` 2 to 100 characters; `limit` default 10, at most 50); an empty result is 200 with an empty list |
| `GET /v1/exchange-rates` | latest rates |
| `GET /openapi/v1.json` | OpenAPI document (`Microsoft.AspNetCore.OpenApi`), public, cached 3600 |
| `GET /docs/` | API documentation page (below) |
| `GET /robots.txt` | disallows everything except `/docs/` (search playbook section 4.5) |
| `GET /v1/webhooks`, `POST /v1/webhooks` (body `{ "url": "https://…" }`), `DELETE /v1/webhooks/{webhookIdentifier}` | webhook addresses of the key's user (`notification_channels` rows of type `Webhook`); needs a key whose owner has `CanUseWebhooks` (Pro and metered plans); the address is verified with a signed request before it is stored as verified; at most `Api:Webhooks:MaximumEndpointsPerUser` (5) |
| `GET /extension/v1/status` | `{ "isEnabled": true, "minimumVersion": "1.0.0" }` from `Api:ExtensionStatus:*`, without the envelope; no key; `Cache-Control: public, max-age=300`; the remote switch of the browser extension; not in the OpenAPI document |
| `GET /internal/v1/users/{userIdentifier}/api-keys`, `POST` on the same path (body `{ "name": "…" }`), `DELETE /internal/v1/users/{userIdentifier}/api-keys/{apiKeyIdentifier}`, `GET /internal/v1/users/{userIdentifier}/api-keys/{apiKeyIdentifier}/usage?days=` | key management for the `/account/api-keys/` page: list, create (the plain key is returned once), revoke, and usage per day. Internal network only: a bare 404 unless the header `X-Internal-Secret` equals `Api:InternalAccess:SharedSecret` and the `Host` is in `Api:InternalAccess:AllowedHosts`; `Cache-Control: private, no-store`; not in the OpenAPI document |
| `GET /embed/v1/items/{gameSlug}/{itemSlug}/card` | HTML card for an inline frame |
| `GET /embed/v1/indexes/{indexSlug}/chart`, `/embed/v1/indexes/{indexSlug}/badge.svg` | HTML chart, SVG badge |

**Authentication.** Header `Authorization: Bearer <key>`. A key is `vei_` + 40 random base-62 characters, shown once, stored as a SHA-256 hash with its first 8 characters as a visible prefix (`api_keys`). Keys are created under `/account/api-keys/`. Embeds need no key.

**Index CSV download (PROD-6).** `GET /v1/indexes/{indexSlug}/history.csv` returns `text/csv; charset=utf-8` with the header row `date,value,open,high,low,constituent_count` and one row per final daily close since the base date, oldest first, values with two decimals. It needs no key and is free for every visitor, because index values and daily closes are free to quote with attribution; it is the `contentUrl` of the `Dataset` structured data on index pages and the target of the "daily closes" download link. Headers: `Content-Disposition: attachment; filename="<indexSlug>-daily-closes.csv"`, `Link: <https://creativecommons.org/licenses/by/4.0/>; rel="license"`, `Cache-Control: public, s-maxage=3600`, `X-Robots-Tag: noindex`. Requests without a key share the limit of 30 per hour per address. A retired index keeps its file; an unknown or `Draft` index returns 404. What is sold is depth: hourly index values and item history as CSV are served to signed-in Plus and Pro users from `GET /account/data/exports/index-values.csv?index=&granularity=`, `GET /account/data/exports/item-history.csv?variant=&granularity=` and `GET /account/data/exports/portfolio.csv?portfolio=` on `web`, each checked against `CanExportCsv` and `CsvExportsPerDay` and counted in `export_usage_counters`.

**API documentation.** `GET /docs/` on the API host (`Api/Documentation/`) is one HTML page, complete without JavaScript, built at start from the OpenAPI document (every route with parameters, response schema and an example) around hand-written sections from `Api/Documentation/Sections/*.md`: getting a key, authentication, limits per tier, the attribution requirement, commercial use (the one upgrade link to `/pricing/` that monetisation plan section 6.4 allows here), embeds, the index CSV download and the changelog. It uses the site's compiled CSS, sets no cookies, is `index, follow` with a self canonical, and is sent with `Cache-Control: public, s-maxage=3600`. It is the only indexable path on the API host. No documentation package is added; if an interactive console is wanted later, that is a `packages: yes` task.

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

**Arbitrage export (REPO-1).** The arbitrage application may call this API over the internal Docker network (`http://api:8080`) with a key of the internal tier `Internal` (no limits). It gets no database access.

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

**Owner pages.** A user in the Identity role `Owner` sees `/account/owner/` with the review pages for `distribution_posts` (approve, reject, manual queue), provisional index closes, and the weekly indexation dashboard at `/account/owner/indexation/` (page folder `Pages/Owner/Indexation/`; `indexation_checks`, `link_graph_reports`, `crawler_hits_daily`), where the hand-entered columns are filled in. They follow every rule of `/account/` pages.

**Outbound marketplace links (MON-5).** Every link to a marketplace is `GET /go/{marketplaceSlug}/` with the query parameters `item`, `variant` and `placement` (section 5 of the decisions file; monetisation plan section 5.2) (`Web/Features/Affiliates/`), rendered with `rel="sponsored nofollow noopener"` and a visible label when `AffiliateEnabled` is true. The endpoint inserts an `affiliate_clicks` row (with `country_code` from the `CF-IPCountry` header and a `device_class` derived from the request; requests from known crawlers are not logged), builds the target from `listing_url` or `AffiliateUrlTemplate`, and answers 302 with `no-store`. `/go/` is disallowed in `robots.txt`.

**Billing webhook.** `POST /webhooks/billing/{providerName}` (`Web/Features/Billing/`): verify the signature, insert the raw event into `billing_webhook_events` (unique provider event identifier; a duplicate returns 200), then apply it to `subscriptions` and `entitlements` in one transaction. The provider is hidden behind `IBillingProvider` (`CreateCheckoutUrlAsync`, `CreateCustomerPortalUrlAsync`, `ParseWebhookAsync`, `GetSubscriptionAsync`); the implementation is chosen by `Billing:Provider`. The handler accepts only a signature that validates against `Billing:WebhookSecret` with a timestamp within `Billing:WebhookToleranceSeconds`, then fetches the current subscription from the provider and writes that state. `SubscriptionReconciliationJob` (section 4.2) repeats that fetch for every live subscription each night. The provider, products and prices are decided in `docs/05-monetisation-plan.md` (MON-3).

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
| `Jobs:<Name>:DaysOfWeek` / `DayOfMonth` | list / int | none | Optional with `DailyAtUtc`: weekly or monthly jobs (section 4.1) |
| `Jobs:<Name>:TimeoutSeconds`, `StartupDelaySeconds` | int | 600, 10 | Run limits |
| `Retention:RawObservationDays` | int | 14 | DATA-2 |
| `Retention:HourlyRollupDays` | int | 90 | DATA-2 |
| `Retention:JobRunDays`, `AlertEventDays`, `AffiliateClickDays`, `NotificationOutboxDays`, `WebhookEventDays` | int | 30, 365, 730, 30, 90 | `DataRetentionJob` |
| `Retention:AccountDeletionLogDays`, `NewsletterConsentProofDays`, `ThrottleCounterDays`, `ExportUsageCounterDays` | int | 400, 730, 30, 730 | `DataRetentionJob`; the deletion log must outlive the oldest backup (HOST-6) |
| `Partitioning:MonthsCreatedAhead` | int | 3 | Future monthly partitions kept ready (rollup tables) |
| `Partitioning:DaysCreatedAhead` | int | 7 | Future daily partitions kept ready (`price_observations`, TECH-3) |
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
| `LinkGraph:BaseAddress`, `RequestsPerSecond` | string, int | `http://web:8080`, 10 | Where `LinkGraphJob` reads rendered pages |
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
| `Cloudflare:ZoneIdentifier`, `Cloudflare:ApiToken` | string | secret | Purge API |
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
| `StyleGuide:Enabled` | bool | false; true in Development and Staging | Maps `/style-guide/` (design system section 10.1) |
| `Features:<FeatureName>` | bool | false until released | Flags: `Accounts`, `Alerts`, `Portfolios`, `InventoryValue`, `Billing`, `PublicApi`, `Embeds`, `CurrencySelector`, `InteractiveChart`, `Watchlists`, `Newsletter`, `ShareCards`, `Distribution` |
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

Image tags come from `WEB_IMAGE_TAG`, `API_IMAGE_TAG`, `WORKER_IMAGE_TAG` in the environment file. Staging runs with every connector disabled (so source limits are not consumed twice); `infrastructure/scripts/refresh-staging-database.sh` copies the catalogue and the last 7 days of rollups from production. MySQL listens only on the internal network. Named volumes added for sections 3.9 and 4.2: `generated-images` (written by `worker`, read-only in `web`) and `caddy-logs` (written by `caddy`, read-only in `worker` and `backup`). Memory limits: `web` 512 MB, `api` 256 MB, `worker` 768 MB, staging containers 256 MB each, `arbitrage` 1 GB reserved.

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

GitHub: `DEPLOY_SSH_PRIVATE_KEY`, `DEPLOY_HOST`, `DEPLOY_USER`. Server environment files: `ConnectionStrings__VirtualEconomyIndex`, `MYSQL_ROOT_PASSWORD`, `MYSQL_APPLICATION_PASSWORD`, `MYSQL_STAGING_PASSWORD`, `CLOUDFLARE_DNS_API_TOKEN`, `Cloudflare__ApiToken`, `Cloudflare__ZoneIdentifier`, `R2_ACCESS_KEY_IDENTIFIER`, `R2_SECRET_ACCESS_KEY`, `R2_ENDPOINT`, `R2_BUCKET_NAME`, `BACKUP_ENCRYPTION_PASSPHRASE`, `STAGING_USER`, `STAGING_PASSWORD_HASH`, `ACME_EMAIL`, `Sentry__Dsn`, `OpenTelemetry__Endpoint`, `OpenTelemetry__Headers`, `Connectors__<Name>__ApiKey`, `Connectors__DMarket__ApiSecret`, `Authentication__Steam__ApplicationKey`, `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret`, `IndexNow__Key`, `Notifications__Channels__<ChannelName>__…`, `Billing__<ProviderName>__…`, `Billing__WebhookSecret`, `Email__Resend__ApiKey` (or `Email__AmazonSimpleEmailService__…`), `Distribution__Channels__<ChannelName>__…`, `Distribution__ControlBot__OwnerChatIdentifier`, `SearchConsole__ServiceAccountJson`.

### 9.6 Backups and restore (HOST-6)

The `backup` container runs `infrastructure/scripts/backup-database.sh` daily at 02:30: `mysqldump --single-transaction --quick --routines --no-tablespaces virtualeconomyindex`, with `--ignore-table` for the data of `price_observations` (its structure is dumped separately with `--no-data`), piped through `zstd` and `age` encryption to `r2:<bucket>/daily/<date>.sql.zst.age`. The dump of the first day of each month is also copied to `monthly/`. The script deletes daily copies older than 30 days and monthly copies older than 12 months, then inserts a `job_runs` row named `DatabaseBackup` with the size. Expect to exceed the free 10 GB of R2 within months; budget a few dollars a month.

Restore (`infrastructure/scripts/restore-database.sh <object> <target-database>`): download, decrypt, load into the target database, run `--migrate`, run `PartitionMaintenanceJob` once, then re-apply the deletion log: every user listed in the production `account_deletions` table (exported by the backup script to `deletion-log/<date>.csv`, identifiers only) is deleted from the restored data. The monthly restore test loads the newest dump into `virtualeconomyindex_restore_test`, compares row counts of `items`, `price_rollups_daily` and `users` with production (within 1 day of growth), drops the database, and records the result in `docs/tasks/done/`.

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
| Orphan report counts | `link_graph_reports` | any count above zero | — |
| Googlebot 5xx and 429 share, 7 days | `crawler_hits_daily` | 0.5 percent | 2 percent |
| Distribution posts `Failed` or `Held` longer than 2 hours | `distribution_posts` | 1 | 5 |
| Subscription differences found at reconciliation | `SubscriptionReconciliationJob` | 1 | 5 |

**Access logs for crawler analysis.** Besides standard output, Caddy writes the access log of the public site and the API as JSON to `/var/log/caddy/access-<date>.log` on the `caddy-logs` volume (a second `log` block with `output file` and daily rolling, 30 files kept; Verify the directive options in the Caddy documentation). `CrawlerLogAnalysisJob` reads the previous day's file; the `backup` container copies it to `r2:<bucket>/access-logs/` each night and R2 deletes copies after 30 days, the retention of client addresses in section 11.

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
| Client address | Caddy logs only; `affiliate_clicks` and `inventory_imports` store a daily-salted hash; `affiliate_clicks` also stores a country code and a device class, never the address or the user agent | logs 30 days; clicks 24 months (data sources document section 8.1) |
| Inventory contents | `inventory_imports`, `portfolio_holdings` | anonymous results 24 hours; otherwise until the inventory is disconnected or the account deleted |
| Public value card | `portfolios.share_token`, `share_card_snapshot` | until revoked or account deletion; the page then answers 404 at once |
| Newsletter address and proof of consent | `newsletter_subscriptions` | until unsubscribed, then 2 years as proof |
| Deleted account identifiers | `account_deletions` | 400 days (identifiers only) |
| API usage | `api_usage_counters` | 24 months |

`/account/export/` returns one JSON file with every row that references the user. `/account/delete/` (confirmed by re-authentication) deletes the user and all dependent rows in one transaction, inserts an `account_deletions` row, anonymises `subscriptions`, and enqueues a confirmation email. Accounts unused for 24 months are deleted the same way by `InactiveAccountDeletionJob` after a warning email 30 days before. Cloudflare Web Analytics sets no cookie; no consent banner is needed until advertising or Google Analytics is enabled (MON-6).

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
