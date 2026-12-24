# API: Public API and embeds

## Purpose

This workstream builds everything served under `/api/` and `/embed/` on `virtualeconomyindex.com` (decision HOST-4; there is no `api` subdomain): the versioned JSON API, API keys and their limits, the free index CSV download, the paid bulk export, webhook registration for Pro, the OpenAPI document, the documentation and status pages, the embeddable widgets and the monthly open dataset. The specification is `docs/06-architecture.md` section 6 (called "architecture section 6" below), `docs/05-monetisation-plan.md` section 8 and `docs/04-traffic-growth-and-retention-playbook.md` section 9 (called "playbook section 9"). Binding decisions: HOST-4, DATA-5, PROD-6, PROD-8, MON-2.

There is no API host. `VirtualEconomyIndex.Api` is a class library; the one web host of FND-012 discovers its `IEndpointModule` and `IFeatureModule` classes and maps them in the same process (MIN-2, decision REPO-3). Nothing in this file edits `Program.cs` or `appsettings*.json`.

## Owned paths

- `site/src/VirtualEconomyIndex.Api/`. Folders follow architecture section 2.2: `Shared/<FeatureName>/`, `Endpoints/<ResourceName>/`, `Embeds/<EmbedName>/`, `Documentation/`, `Exports/<ExportName>/`, `Resources/`, `Configuration/Api.<FeatureName>.json`.
- `site/src/VirtualEconomyIndex.Api/VirtualEconomyIndex.Api.csproj` (API-001 and API-024 only).
- `site/tests/VirtualEconomyIndex.Api.Tests/`, in the folder that mirrors the source folder.
- `site/Directory.Packages.props` in API-024 only, under the `packages` lock.

## Conventions for every API task

1. **Module files.** A feature folder contains `<FeatureName>ServiceCollectionExtensions.cs` (one method `Add<FeatureName>`), `<FeatureName>Module.cs` (`IFeatureModule`) and, when it maps routes, `<FeatureName>Endpoints.cs` (`IEndpointModule`), as in architecture section 2.3. One public type per file. No abbreviated identifiers (TECH-14); `vei_` is the allowed exception (PROD-8).
2. **Route groups.** Routes are mapped only through `ApiRouteGroups` (API-001): `TryMapVersionOneGroup` (`/api/v1`) and `TryMapEmbedGroup` (`/embed/v1`). Never call `MapGet` on the root builder for these prefixes. Every `/api/v1` route sets `WithName`, `WithSummary`, `WithDescription` and `Produces<ApiResponse<T>>()`.
3. **Envelope.** Every `/api/v1` JSON response is built with `ApiResults` (API-002). Errors are `application/problem+json` through `ApiProblems`. No handler writes JSON by hand.
4. **Example.** Every `/api/v1` route registers one `ApiExampleDescriptor` (API-002) whose JSON is an embedded file `Examples/<OperationName>.json` in the task's folder.
5. **Data.** Handlers call the read models of `docs/07-data-model.md` section 7 through their `I<Name>Query` interface with the inputs listed there. If an interface lacks an input or a field a step names, stop and report (rule 9). A response never contains one marketplace's raw feed (DATA-5); per-marketplace prices appear only in API-011.
6. **Configuration.** Every limit, duration and switch is a key in the task's fragment `Configuration/Api.<FeatureName>.json` (TECH-13), bound with `ValidateDataAnnotations().ValidateOnStart()`. Never edit `appsettings.json`. Secrets come from environment variables.
7. **Tests.** xUnit. Endpoint tests start the host with `ApiTestHost` (API-001) and replace query interfaces with in-memory fakes kept in the task's test folder; they need no database. A task that says "integration" uses `contract:DatabaseFixture` and `[Trait("Category", "Integration")]`. Time comes from `TimeProvider`.
8. **Text.** Visible text in embeds and HTML pages goes through `IStringLocalizer` with resource files under `Resources/<source folder path>/` (TECH-12).
9. **Stop rule.** If a step cannot be done as written, change nothing outside the owned paths and report under "Follow-up needed" in the completion note. Do not redesign.
10. **Standard checks.** "Standard checks pass" in an acceptance list means `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

## Choices made where the documents disagree or are silent

| Topic | Documents | Choice used in this file |
|---|---|---|
| Entitlements in the Api project | Architecture section 7 puts `IEntitlementService` in `Web/Features/Accounts/`; section 2.1 forbids Api from referencing Web | Api reads `read-model:EntitlementsQuery` (Data) directly (API-022). `contract:IEntitlementService` is not used |
| Read-model capability names | Data model section 7 lists `ItemPage`; `docs/tasks/DAT-data-platform.md` provides `read-model:ItemPageQuery` | The provider's spelling with the `Query` suffix |
| Key management for the account area | Architecture section 6: keys are created under `/account/api-keys/` (Web) in the same process | Web references Api (FND choices), so the account page calls `IApiKeyManagementService` of API-020 directly; no internal routes, no shared secret |
| Where limits are enforced | The `Program.cs` of FND-012 runs `UseRateLimiter` before `UseAuthentication`, so the middleware cannot see the key | Key authentication and limits are endpoint filters attached through `IApiGroupConvention` (API-001, API-006, API-008) |
| Visible key prefix | Architecture section 6 says 8 characters; `api_keys.key_prefix` is `CHAR(12)` | `vei_` plus the first 8 random characters (12 characters) |
| Widget set | Architecture section 6: item card, index chart, index badge. Playbook section 9: index chart, item chart, index ticker. Search playbook section 9: price chart, price badge, index ticker | Four widgets: price badge (the item card route), item chart, index chart (with the index badge), movers |
| Routes not in architecture section 6 | Search, extension status, item chart embed, movers embed, webhooks, status page | Paths are fixed in API-015, API-019, API-032, API-034, API-026, API-029 |
| Index constituents | Monetisation plan section 8 lists "index constituents and weights" under Business; the public index page and the keyless extension show them | Current constituents and weights are served to every tier (API-013) |
| Open dataset job | Playbook section 9 schedules it monthly; architecture section 4.2 has no such job, and Api may not reference the Worker | A host command in the Api project (API-023). Production on simply.com has no command line (HOST-1), so the command runs on a development machine; how it reaches the production data each month (a remote database connection, if simply.com accepts one, or another way) is requested from OPS |
| Open dataset columns | Playbook section 9 names a "volume estimate"; no table holds sales volume | `listed_quantity` is published instead |
| Webhook signing secret | `notification_channels` has no secret column | The secret is derived from a master secret and the channel identifier (API-026) |
| Bulk export limit | `export_usage_counters.bulk_export_count` exists; no document gives a limit | `Api:BulkExport:MaximumExportsPerDay`, default 20 (API-025) |
| Documentation style sheet | Architecture section 6: "uses the site's compiled CSS"; that file is in the Web project | The page links `<site>/styles/site.css` on the public host (API-028) |
| Cache header of keyless JSON | Architecture section 6 states only the keyed header | `public, max-age=60` (API-003) |
| "Currencies" group | Game currencies are phase 5 | `feature:api-currencies` is the exchange-rate route (API-018) |
| Plan limits outside the API | MON-1 and MON-2 give 50, 500 and 5,000 alerts; architecture section 8 `Plans:*` defaults give 5, 50 and 500 | Not used here; reported for workstreams ACC and MON |

## Capabilities requested from other workstreams

| Capability | Workstream | What this file needs |
|---|---|---|
| `read-model:EntitlementsQuery` | DAT | Data model section 7 row `Entitlements`; not yet in the DAT task table |
| `page:account-api-keys` | ACC | `/account/api-keys/` calls `IApiKeyManagementService` of API-020 in process and shows a new key once |
| `feature:alerts-webhook-channel` | ACC | The `Webhook` sender in `VirtualEconomyIndex.Notifications` signs deliveries exactly as API-026 step 3 |
| `operations:open-dataset-schedule` | OPS | A monthly way, after day 1 of each month, to run `--export-open-dataset` against the production data from a machine with a command line (there is no container or shell on simply.com, HOST-1); and `Api__Webhooks__SigningMasterSecret` as a GitHub secret that the publish workflow writes into `web.config` (HOST-5) |
| "Get this chart" button | WEB | Builds the snippet of playbook section 9 with the embed paths of API-031 to API-034 |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| API-001 | Project setup: route groups, tier options, feature switches | 2 | `contract:ApiRouteGroups`, `contract:ApiTierOptions` |
| API-002 | Response envelope, paging and error format | 2 | `contract:ApiEnvelope` |
| API-003 | Caching headers, cross-origin rules and security headers | 2 | `contract:ApiResponseHeaders` |
| API-004 | Key generator and key store | 2 | `contract:IApiKeyStore` |
| API-005 | Daily usage counters | 2 | `contract:IApiUsageRecorder` |
| API-006 | Authentication by key | 2 | `contract:ApiCaller` |
| API-007 | Client address resolver | 2 | `contract:ApiClientAddressResolver` |
| API-008 | Per-tier rate limiting | 2 | `contract:ApiRateLimiting` |
| API-009 | Free attributed tier rules | 2 | `contract:IApiAccessPolicy` |
| API-010 | Endpoint group: games and items | 2 | `feature:api-items` |
| API-011 | Endpoint group: prices | 2 | `feature:api-prices` |
| API-012 | Endpoint group: history | 2 | `feature:api-history` |
| API-013 | Endpoint group: indexes | 2 | `feature:api-indexes` |
| API-014 | Index daily closes CSV download | 2 | `feature:api-index-history-csv` |
| API-015 | Endpoint group: search | 2 | `feature:api-search` |
| API-016 | Endpoint group: marketplaces | 3 | `feature:api-marketplaces` |
| API-017 | Endpoint group: movers | 3 | `feature:api-movers` |
| API-018 | Endpoint group: currencies | 3 | `feature:api-currencies` |
| API-019 | Browser extension status endpoint | 3 | `feature:api-extension-status` |
| API-020 | Key management service for the account area | 3 | `feature:api-key-management` |
| API-021 | Owner key commands and attribution enforcement procedure | 3 | `feature:api-owner-key-commands` |
| API-022 | Commercial tier rules | 3 | `feature:api-commercial-tiers` |
| API-023 | Open dataset: daily aggregate reader and CSV export command | 3 | `contract:IDailyAggregateReader`, `feature:open-dataset-export` |
| API-024 | Open dataset: Parquet files and publication procedure | 3 | `feature:open-dataset-publication` |
| API-025 | Bulk export CSV endpoint | 3 | `feature:api-bulk-export` |
| API-026 | Webhook registration for Pro | 3 | `feature:api-webhooks` |
| API-027 | OpenAPI document | 3 | `feature:api-openapi-document` |
| API-028 | Documentation page | 3 | `page:api-documentation` |
| API-029 | Status and changelog page | 3 | `page:api-status` |
| API-030 | Embed frame, line chart and attribution link rule | 3 | `contract:EmbedFrame` |
| API-031 | Widget: price badge | 3 | `feature:embed-price-badge` |
| API-032 | Widget: item chart | 3 | `feature:embed-item-chart` |
| API-033 | Widget: index chart and index badge | 3 | `feature:embed-index-chart` |
| API-034 | Widget: movers | 3 | `feature:embed-movers` |
| API-035 | Contract tests | 3 | `feature:api-contract-tests` |

## Tasks

### API-001 Project setup: route groups, tier options, feature switches

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:ApiRouteGroups, contract:ApiTierOptions
- Depends on: milestone:skeleton
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/Composition/`, `site/src/VirtualEconomyIndex.Api/Shared/Tiers/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Tiers.json`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Features.json`, `site/src/VirtualEconomyIndex.Api/VirtualEconomyIndex.Api.csproj`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Composition/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Tiers/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/TestHost/`
- Read first: `docs/06-architecture.md` sections 2.2, 2.3, 6 (rate limit table) and 8 (`Api:*`, `Features:*`); `docs/05-monetisation-plan.md` section 8; this file, "Conventions for every API task"

**Goal.** Later tasks add routes, filters and limits without touching the host or each other.

**Steps.**
1. `Shared/Composition/IApiGroupConvention.cs`: `ApiSurface Surface { get; }`, `int Order { get; }`, `void Apply(RouteGroupBuilder group)`. Enumeration `ApiSurface`: `VersionOne`, `Embed`.
2. `Shared/Composition/ApiRouteGroups.cs`: `bool TryMapVersionOneGroup(this IEndpointRouteBuilder endpoints, string tagName, out RouteGroupBuilder group)` (prefix `/api/v1`; false and nothing mapped when `Features:PublicApi` is false), `TryMapEmbedGroup` (prefix `/embed/v1`, switch `Features:Embeds`, excluded from the OpenAPI document). Each resolves every `IApiGroupConvention` of its surface from `endpoints.ServiceProvider` and applies them in `Order`, then ordinal type name.
3. `Shared/Tiers/ApiTierOptions.cs`: `RequestsPerMinute`, `RequestsPerDay`, `HistoryDays`, `HourlyHistoryDays` (nullable integers; null means unlimited) and `MaximumKeys`. `ApiTierCatalogue` binds `Api:Tiers` and `Api:KeylessRequestsPerHour`; `Get(tierName)` throws for an unknown tier. `ApiTierNames`: `Free`, `Pro`, `Metered49`, `Metered199`, `Metered499`, `Internal`.
4. `Api.Tiers.json`: the values of architecture section 6 and section 8 (`Internal`: all null, `MaximumKeys` 10; keyless 30). `Api.Features.json`: `Features:PublicApi` and `Features:Embeds` false.
5. Project file: reference `Markdig` (version already central; else stop); copy `Documentation/**/*.md` to the output; embed `**/Examples/*.json` and `Embeds/**/*.css`. The module calls `AddLocalization()` and `AddMemoryCache()`.
6. `ApiTestHost` in `site/tests/VirtualEconomyIndex.Api.Tests/Shared/TestHost/`: wraps `WebApplicationFactory<Program>` with methods to override configuration, replace services and set a `FakeTimeProvider`; both switches true by default.

**Acceptance.**
- [ ] A test convention with `Order` 1 runs before one with `Order` 2; a group is not mapped when its switch is false.
- [ ] `Api.Tiers.json` holds six tiers with the documented numbers; an unknown tier name throws.
- [ ] Standard checks pass.

**Out of scope.** Any route, filter or header (API-002 onwards). Editing `Program.cs`.

### API-002 Response envelope, paging and error format

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:ApiEnvelope
- Depends on: API-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/Envelope/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Envelope/`
- Read first: `docs/06-architecture.md` section 6 ("Envelope"); `docs/01-decisions.md` DATA-3, URL-3, PROD-8

**Goal.** One way to write a success body, a page of results and an error, exactly as architecture section 6 defines them.

**Steps.**
1. Records `ApiResponse<T>(T Data, ApiResponseMeta Meta)` and `ApiResponseMeta(DateTime GeneratedAtUtc, string CurrencyCode, string Attribution, int? Page, int? PageSize, int? TotalCount)`; null paging fields are omitted from the JSON. `CurrencyCode` is always `USD`; `Attribution` comes from `Api:Envelope:AttributionText` (default `Data: virtualeconomyindex.com`).
2. `ApiResults`: `Ok<T>(T data)` and `Page<T>(IReadOnlyList<T> items, ApiPageRequest request, int totalCount)`; both take the time from `TimeProvider`.
3. `ApiPageRequest` with `TryParse(HttpContext, out ApiPageRequest request, out IResult problem)`: `page` default 1, minimum 1; `pageSize` default 100, maximum `Api:Envelope:MaximumPageSize` (500). An invalid value is a 400 problem, not a silent default.
4. `ApiProblems`: `NotFound(detail)`, `BadRequest(detail)`, `Unauthorized(detail)`, `Forbidden(typeSlug, detail)`, `TooManyRequests(detail, retryAfterSeconds)`, `Unprocessable(typeSlug, detail)`. Each returns RFC 9457 problem details with `type` (`https://virtualeconomyindex.com/api/docs/#problem-<slug>`), `title`, `status`, `detail`, `traceId`. `TooManyRequests` sets `Retry-After`.
5. `ApiPriceResponse(decimal Amount, string CurrencyCode, string? MarketplaceSlug, string? MarketplaceName, DateTime ObservedAtUtc)` with a static `From(PriceReadModel)`; every price in every response uses it.
6. `ApiExampleDescriptor(string OperationName, string ExampleJson)` and `AddApiExample(this IServiceCollection, string operationName, Type typeInAssemblyFolder)`, which reads the embedded `Examples/<OperationName>.json`.

**Acceptance.**
- [ ] A serialised success body has exactly the properties `data` and `meta`; `generatedAtUtc` ends in `Z`; paging properties are absent for `Ok`.
- [ ] `pageSize=501` and `page=0` answer 400 as `application/problem+json` with `traceId`.
- [ ] Each `ApiProblems` method has a test for status, content type and `type`.
- [ ] Standard checks pass.

**Out of scope.** Cache headers (API-003). Attaching examples to the OpenAPI document (API-027).

### API-003 Caching headers, cross-origin rules and security headers

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:ApiResponseHeaders
- Depends on: API-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/ResponseHeaders/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.ResponseHeaders.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/ResponseHeaders/`
- Read first: `docs/06-architecture.md` sections 3.3 (last paragraph), 3.5, 3.8 (security headers) and 6 ("Caching"); `docs/01-decisions.md` HOST-2

**Goal.** Every response under `/api/` and `/embed/` carries the correct cache, cross-origin and security headers without any handler setting them.

**Steps.**
1. `VersionOneCacheHeadersConvention` (`VersionOne`, `Order` 300): an endpoint filter that sets `Cache-Control` when the handler left it unset: `private, max-age=60` when the request has an `Authorization` header, otherwise `public, max-age=60`; always `Vary: Authorization, Origin`.
2. `ApiResponseHeadersStartupFilter` (`IStartupFilter`, registered by the module) adds, in `Response.OnStarting` and only for paths under `/api/` and `/embed/`: `X-Content-Type-Options: nosniff`, `Strict-Transport-Security: max-age=31536000; includeSubDomains`, `Referrer-Policy: strict-origin-when-cross-origin`; `X-Robots-Tag: noindex` unless the path is exactly `/api/docs/`; `Cache-Control: no-store` on status 401, 403, 429 and 5xx; `public, max-age=60` on a 404 without the header; `public, max-age=3600` on `/api/openapi/`. It removes any `Set-Cookie` header.
3. Cross-origin: `services.Configure<CorsOptions>` adds the default policy: any origin, methods `GET`, `HEAD`, `OPTIONS`, request headers `Authorization` and `X-Client`, exposed headers `RateLimit-Limit`, `RateLimit-Remaining`, `RateLimit-Reset`, `Retry-After`, no credentials, preflight maximum age `Api:ResponseHeaders:PreflightMaximumAgeSeconds` (86400). A second named policy `ApiWrite` adds `POST`, `DELETE` and the header `Content-Type` (used by API-026).
4. Static helper `ApiCacheControl` with constants for the header values above and `SetPublic(HttpContext, int sharedMaximumAgeSeconds)` for the CSV and embed tasks.

**Acceptance.**
- [ ] Tests on probe routes: keyed 200 is `private, max-age=60`; keyless 200 is `public, max-age=60`; 404, 429 and 500 carry the values of step 2.
- [ ] A preflight from `https://example.org` with `Authorization` succeeds; one asking for `PUT` is refused; no response has `Access-Control-Allow-Credentials`.
- [ ] A handler that appends a cookie produces no `Set-Cookie`.
- [ ] Standard checks pass.

**Out of scope.** Embed headers (API-030). Rate limit headers (API-008).

### API-004 Key generator and key store

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IApiKeyStore
- Depends on: API-001, table:money-api-operations, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/Keys/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Keys/`
- Read first: `docs/06-architecture.md` section 6 ("Authentication", last paragraph on `MaximumKeys`); `docs/07-data-model.md` section 2.6 (`api_keys`); `docs/01-decisions.md` PROD-8

**Goal.** Keys can be issued, listed, found by hash and revoked; the plain key exists only in the return value of issuance.

**Steps.**
1. `ApiKeyGenerator.Create()` returns `GeneratedApiKey(PlainKey, KeyPrefix, KeyHash)`: `vei_` plus 40 base-62 characters from `RandomNumberGenerator` without modulo bias; `KeyPrefix` is the first 12 characters; `KeyHash` is the lowercase hexadecimal SHA-256 of the whole key. `ApiKeyGenerator.Hash(plainKey)` and `IsWellFormed(text)`.
2. `IApiTierResolver.ResolveForUserAsync(long userIdentifier, string storedTierName, CancellationToken)`: returns `Internal` unchanged; otherwise the first non-null answer of the registered `IUserTierSource` services (`Task<string?> GetTierNameAsync(long userIdentifier, CancellationToken)`), otherwise the stored name. No source is registered here, so every user resolves to the stored tier.
3. `IApiKeyStore` over `context.Set<ApiKey>()`: `CreateAsync(userIdentifier, name, tierName)` (name trimmed, 1 to 60 characters; refuses with `ApiKeyLimitReachedException` when the user's non-revoked keys already equal `MaximumKeys` of the tier; count and insert in one serialisable transaction), `ListForUserAsync`, `FindActiveByHashAsync` (null when revoked), `RevokeAsync(userIdentifier, apiKeyIdentifier)` (false when the key is not that user's), `RevokeByPrefixAsync(keyPrefix)`, `SetTierAsync(apiKeyIdentifier, tierName)`.
4. Nothing logs a plain key or a hash; log the prefix only.

**Acceptance.**
- [ ] 1,000 generated keys match `^vei_[0-9A-Za-z]{40}$`, are distinct, and each prefix has 12 characters.
- [ ] Integration tests: create then find by hash; a second key on `Free` throws the limit exception; a revoked key is not found; revoking another user's key returns false.
- [ ] The table never contains a plain key (the test reads the row back).
- [ ] Standard checks pass.

**Out of scope.** HTTP routes (API-020). Entitlement lookup (API-022).

### API-005 Daily usage counters

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:IApiUsageRecorder
- Depends on: API-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/Usage/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Usage.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Usage/`
- Read first: `docs/06-architecture.md` section 6 ("Rate limits", paragraph after the table); `docs/07-data-model.md` section 2.6 (`api_usage_counters`, `api_keys.last_used_on`); `docs/01-decisions.md` PROD-8

**Goal.** Requests per key per day are counted in memory and written to `api_usage_counters` at most every 60 seconds, and the day's total can be read without a database call per request. There is no timer: shared IIS hosting gives no process that keeps running (TECH-4), so the write is triggered by requests.

**Steps.**
1. `IApiUsageRecorder`: `void RecordAccepted(long apiKeyIdentifier)`, `void RecordRejected(long apiKeyIdentifier)`, `ValueTask<long> GetAcceptedTodayAsync(long apiKeyIdentifier, CancellationToken)`. A day is a calendar day in Coordinated Universal Time from `TimeProvider`.
2. `ApiUsageRecorder` (singleton): a concurrent dictionary keyed by `(apiKeyIdentifier, usageDate)` holding the stored count (loaded once per key per day with one query), the pending accepted count and the pending rejected count. `GetAcceptedTodayAsync` returns stored plus pending.
3. `ApiUsageFlusher` (singleton, registered by the module; not a `BackgroundService` and no timer): the first recorded request after `Api:Usage:FlushIntervalSeconds` (60) have passed since the last flush starts one flush without awaiting it in the request (a flag lets only one flush run at a time), and `IHostApplicationLifetime.ApplicationStopping` starts a last flush when IIS stops or recycles the application. A flush takes the pending counts and writes them through a scoped context with the statement of architecture section 6, extended with `rejected_count = rejected_count + VALUES(rejected_count)`. After a successful write the pending counts move to the stored count; after a failure they stay pending and the error is logged.
4. In the same flush, set `api_keys.last_used_on` to today for every key seen, in one statement, only where the stored value differs.
5. Entries of earlier days are removed after they were flushed.

**Acceptance.**
- [ ] Integration test: 5 accepted and 2 rejected calls, one flush, the row holds 5 and 2; a second flush changes nothing; two flushes of 3 then 4 give 7.
- [ ] After the fake clock passes 00:00 Coordinated Universal Time the count for the new day starts at 0 and a new row is written.
- [ ] A failed write loses no count (the test makes the first write throw).
- [ ] Standard checks pass.

**Out of scope.** Deciding whether a request is over the limit (API-008). Usage shown to the user (API-020).

### API-006 Authentication by key

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:ApiCaller
- Depends on: API-002, API-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/Authentication/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Authentication.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/Authentication/`
- Read first: `docs/06-architecture.md` section 6 ("Authentication"); this file, "Choices made" (row "Where limits are enforced")

**Goal.** Every `/api/v1` request has a resolved caller: a key with its tier, or a keyless visitor.

**Steps.**
1. `ApiCaller(long? ApiKeyIdentifier, long? UserIdentifier, string TierName, bool IsKeyless)` and `HttpContext.GetApiCaller()` (throws when the filter did not run).
2. `ApiKeyAuthenticationConvention` (`VersionOne`, `Order` 100) adds `ApiKeyAuthenticationFilter`. No `Authorization` header: caller is keyless with tier `Free`. A header that is not `Bearer <text>` with `ApiKeyGenerator.IsWellFormed(text)`, or whose hash is unknown or revoked: `ApiProblems.Unauthorized` with `WWW-Authenticate: Bearer`.
3. `ApiKeyResolver`: looks the hash up through `IApiKeyStore`, resolves the tier with `IApiTierResolver`, and caches the result, including "not found", in `IMemoryCache` for `Api:Authentication:CacheSeconds` (60) keyed by hash. A revocation therefore takes effect within that time.
4. `IApiKeyAdmissionRule` with `ValueTask<IResult?> CheckAsync(ApiCaller caller, CancellationToken)`: every registered rule runs after resolution; the first non-null result is returned. None is registered here.
5. Endpoint metadata `RequiresApiKeyAttribute`: a keyless caller on a route with it gets 401.
6. Test helper `TestApiKeys` in the test folder: an in-memory `IApiKeyStore` with one fixed key per tier, for use by later tasks through `ApiTestHost`.

**Acceptance.**
- [ ] Tests: valid key gives the caller its tier; revoked, malformed and unknown keys give 401 problem details; no header gives a keyless caller; a route with `RequiresApiKeyAttribute` refuses a keyless caller.
- [ ] Two requests with one key inside 60 seconds call the store once.
- [ ] No log line contains the key.
- [ ] Standard checks pass.

**Out of scope.** Limits (API-008). The ASP.NET Core authentication middleware is not used.

### API-007 Client address resolver

- Phase: 2
- Size: S
- Model: standard
- Provides: contract:ApiClientAddressResolver
- Depends on: API-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/ClientAddress/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/ClientAddress/`
- Read first: `docs/06-architecture.md` section 3.8 (first sentence) and section 9.3; `docs/tasks/FND-foundation.md` task FND-012 step 2

**Goal.** One place decides which address a keyless request counts against, so nobody can pick their own address with a header.

**Steps.**
1. `IApiClientAddressResolver.Resolve(HttpContext)` returns a string: `HttpContext.Connection.RemoteIpAddress`, which the forwarded headers middleware of the web host (FND-012) has already set from the `X-Forwarded-For` header that the ASP.NET Core Module of IIS adds, trusted only from the loopback address (architecture section 3.8). No other header is read (no content delivery network, HOST-2).
2. Normalise: an IPv4-mapped IPv6 address becomes IPv4; an IPv6 address is cut to its `/64` prefix (one visitor owns a whole prefix); a missing remote address returns `unknown`.
3. Register as a singleton through the module.

**Acceptance.**
- [ ] Tests: the remote address is returned; a `CF-Connecting-IP` header is ignored; two IPv6 addresses of one `/64` give the same value; IPv4-mapped form equals the IPv4 form.
- [ ] Standard checks pass.

**Out of scope.** Any limiter (API-008).

### API-008 Per-tier rate limiting

- Phase: 2
- Size: M
- Model: senior
- Provides: contract:ApiRateLimiting
- Depends on: API-005, API-006, API-007
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/RateLimiting/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/RateLimiting/`
- Read first: `docs/06-architecture.md` section 6 ("Rate limits"); `docs/05-monetisation-plan.md` section 8 (first bullet); `docs/01-decisions.md` PROD-8

**Goal.** Each key is held to its tier's per-minute and per-day limits, keyless visitors to the hourly limit per address, with the documented headers.

**Steps.**
1. `ApiRateLimitConvention` (`VersionOne`, `Order` 200) adds `ApiRateLimitFilter`, which runs after API-006.
2. Keyed caller: (a) daily check, `IApiUsageRecorder.GetAcceptedTodayAsync` against `RequestsPerDay`; at or above it, call `RecordRejected` and return `ApiProblems.TooManyRequests` with `Retry-After` equal to the seconds until the next 00:00 Coordinated Universal Time; (b) per-minute check, a `PartitionedRateLimiter<long>` of token buckets (limit and tokens per period `RequestsPerMinute`, period 60 seconds, no queue), refusal as above with the bucket's retry time; (c) otherwise `RecordAccepted`. A null limit (tier `Internal`) skips that check.
3. Keyless caller: a fixed-window limiter per address from `IApiClientAddressResolver`, `Api:KeylessRequestsPerHour` per 3600 seconds. Nothing is written to the database.
4. Every response, accepted or refused, carries `RateLimit-Limit`, `RateLimit-Remaining` and `RateLimit-Reset` (seconds): the daily values for a keyed caller, the hourly values for a keyless one.
5. Limits are read from `ApiTierCatalogue` on each request, never copied into the limiter at start, except bucket sizes, which are fixed when a partition is created.

**Acceptance.**
- [ ] Tests with `FakeTimeProvider`: request 31 inside a minute on `Free` is 429; request 501 of a day is 429 with `Retry-After` to midnight; request 31 of an hour without a key is 429; `Internal` is never limited.
- [ ] The three headers are present on 200 and on 429; a refused request raises `rejected_count`, not `request_count`.
- [ ] Standard checks pass.

**Out of scope.** Overage billing (deferred, monetisation plan section 8). The `UseRateLimiter` middleware of the host stays unconfigured.

### API-009 Free attributed tier rules

- Phase: 2
- Size: M
- Model: standard
- Provides: contract:IApiAccessPolicy
- Depends on: API-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/AccessPolicy/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/AccessPolicy/`
- Read first: `docs/05-monetisation-plan.md` section 8 (table, attribution bullet) and section 6.2 (rows `HistoryDays90`, `ApiFreeAttributed`); `docs/06-architecture.md` section 6 (rate limit table, column "History range"); `docs/01-decisions.md` PROD-6, MON-1

**Goal.** One class answers what a caller may read, so no endpoint compares tier names (monetisation plan section 6.2).

**Steps.**
1. `HistoryInterval` enumeration: `Daily`, `Hourly`. Record `HistoryWindow(DateTime FromUtc, DateTime ToUtc, bool WasShortened)`.
2. `IApiAccessPolicy.ResolveItemHistoryWindow(ApiCaller caller, HistoryInterval interval, DateOnly? from, DateOnly? to, out HistoryWindow window, out IResult problem)`. Rules: `to` defaults to today and may not be later; `from` defaults to the earliest allowed day; `from` after `to` is a 400 problem. `Daily`: the earliest allowed day is today minus the tier's `HistoryDays` (null: no limit); an earlier `from` is moved forward and `WasShortened` is true. `Hourly`: `HourlyHistoryDays` of 0 is `ApiProblems.Forbidden("hourly-history-requires-commercial-plan", …)`; otherwise clamp as for daily.
3. `ResolveIndexValuesWindow(…)`: daily index values are never clamped (PROD-6); hourly values follow the `Hourly` rule above.
4. `bool IsCommercial(ApiCaller caller)`: true for every tier except `Free`.
5. The filter `AttributionRequiredFilter` (`VersionOne`, `Order` 400) adds the response header `Link: <https://creativecommons.org/licenses/by/4.0/>; rel="license"` on routes with the metadata `OpenLicenceAttribute` (index routes, PROD-6).
6. A keyless caller is treated exactly as tier `Free`.

**Acceptance.**
- [ ] Table-driven tests for `Free`, `Pro`, `Metered49` and `Internal`: daily 400 days back on `Free` is shortened to 90; on `Pro` it is unchanged; hourly on `Free` is 403; hourly 120 days back on `Pro` is shortened to 90; daily index values are never shortened.
- [ ] `from` in the future and `from` after `to` are 400.
- [ ] Standard checks pass.

**Out of scope.** Bulk export and webhook permissions (API-022). Suspending a key for missing attribution (API-021).

### API-010 Endpoint group: games and items

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:api-items
- Depends on: API-002, API-003, API-008, read-model:GameListQuery, read-model:ItemListQuery, read-model:ItemPageQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Items/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Items/`
- Read first: `docs/06-architecture.md` section 6 (first three routes, "Envelope"); `docs/07-data-model.md` section 7 (rows `GameList`, `ItemList`, `ItemPage`) and section 2.4 (state rule of `page_index_states`)

**Goal.** The catalogue with reference prices is readable through the API with or without a key.

**Steps.**
1. `GET /api/v1/games` (operation `ListGames`): `IGameListQuery`; fields `slug`, `name`, `itemCount`.
2. `GET /api/v1/games/{gameSlug}/items?page=&pageSize=&category=` (`ListItems`): `IItemListQuery` with the category path from `category` (empty for the whole game), no filter, the default sort, and the page of `ApiPageRequest`. Fields per item: `slug`, `name`, `rarity`, `referencePrice` (`ApiPriceResponse`, null when none), `sevenDayChangePercent`, `marketplaceCount`. Returned with `ApiResults.Page`.
3. `GET /api/v1/games/{gameSlug}/items/{itemSlug}` (`GetItem`): `IItemPageQuery`. Fields: `slug`, `name`, `path` (the site path of the item page), `indexMemberships` (index slugs), and `variants`: `slug`, `name`, `referencePrice`, `lowestPrice` (`ApiPriceResponse`), `spreadPercent`, `changes`.
4. A null read model, an unknown game, or an item whose index state is `Hidden` is `ApiProblems.NotFound`. A retired item with a last known price is served (URL-5).
5. Register the three examples (convention 4).

**Acceptance.**
- [ ] Tests with fakes: each route returns the envelope with the fields above; `pageSize=500` is accepted and 501 is 400; unknown game and `Hidden` item are 404 problem details.
- [ ] A keyless call and a keyed call both succeed; the keyed response is `private, max-age=60`.
- [ ] No response contains an image address or a marketplace listing address.
- [ ] Standard checks pass.

**Out of scope.** Per-marketplace prices (API-011). History (API-012). Containers and collections (no route in architecture section 6).

### API-011 Endpoint group: prices

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:api-prices
- Depends on: API-002, API-003, API-008, read-model:VariantPageQuery, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Prices/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Prices.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Prices/`
- Read first: `docs/06-architecture.md` section 6 (route `…/prices`); `docs/07-data-model.md` section 7 (rows `VariantPage`, `MarketplaceComparison`) and section 2.2 (`marketplaces.allows_api_redistribution`); `docs/01-decisions.md` DATA-5, PROD-1, PROD-5

**Goal.** The current price of one variant per marketplace, limited to marketplaces that allow redistribution.

**Steps.**
1. `GET /api/v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/prices` (`GetVariantPrices`): `IVariantPageQuery`; null is 404.
2. `RedistributableMarketplaceProvider`: reads the slugs of marketplaces with `allows_api_redistribution = 1` through `context.Set<Marketplace>()`, cached for `Api:Prices:MarketplaceCacheSeconds` (300).
3. Response: `referencePrice` (`ApiPriceResponse`), `marketplaceCount` (all marketplaces in the reference price), and `marketplaces`: only rows whose marketplace is redistributable, in the read model's order (total buyer price ascending, PROD-1). Per row: `marketplaceSlug`, `marketplaceName`, `listedAsk`, `buyerFeeAmount`, `totalBuyerPrice`, `quantity`, `observedAtUtc`.
4. Rows the read model marks as expired (older than 72 hours, PROD-5) are left out. The listing address and affiliate fields are never returned.
5. When no marketplace is redistributable the list is empty and the reference price is still returned.

**Acceptance.**
- [ ] Test: with four fake rows and two redistributable marketplaces the response has two rows, in the fake's order; `marketplaceCount` is 4.
- [ ] Test: the provider queries once inside the cache time.
- [ ] Unknown variant is 404; the response has no property containing `url` or `address`.
- [ ] Standard checks pass.

**Out of scope.** Setting `allows_api_redistribution` (an owner decision recorded by workstream ING's marketplace configuration). History (API-012).

### API-012 Endpoint group: history

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:api-history
- Depends on: API-002, API-003, API-008, API-009, read-model:VariantPageQuery, read-model:PriceHistoryQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/History/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.History.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/History/`
- Read first: `docs/06-architecture.md` section 6 (route `…/history`, rate limit table); `docs/07-data-model.md` section 7 (row `PriceHistory`); `docs/05-monetisation-plan.md` section 8 (column "History depth")

**Goal.** Reference price history of a variant, with the range limited by the caller's tier.

**Steps.**
1. `GET /api/v1/games/{gameSlug}/items/{itemSlug}/variants/{variantSlug}/history?interval=&from=&to=` (`GetVariantHistory`). `interval` is `daily` (default) or `hourly`; `from` and `to` are dates `yyyy-MM-dd`. Any other value is a 400 problem.
2. Resolve the variant identifier with `IVariantPageQuery` (null is 404).
3. Call `IApiAccessPolicy.ResolveItemHistoryWindow`; return its problem when it gives one.
4. Call `IPriceHistoryQuery` with the variant identifier, no marketplace identifier (reference price only, DATA-5), the window and the granularity.
5. Response: `interval`, `from`, `to` (the effective window), `wasShortened`, and `points`: `time`, `open`, `high`, `low`, `close`, `quantity`.
6. A window that would hold more than `Api:History:MaximumPoints` (10,000) points is refused with a 400 problem asking for a shorter range; this is computed from the window before the query runs.

**Acceptance.**
- [ ] Tests: keyless daily request for 400 days returns `wasShortened` true and a 90-day window; a `Pro` key gets the full window; keyless `interval=hourly` is 403 with type slug `hourly-history-requires-commercial-plan`.
- [ ] `interval=weekly`, a malformed date and `from` after `to` are 400.
- [ ] The fake query never receives a marketplace identifier.
- [ ] Standard checks pass.

**Out of scope.** Per-marketplace history (not offered, DATA-5). CSV item history for signed-in users (`/account/data/exports/…` on Web, workstream ACC).

### API-013 Endpoint group: indexes

- Phase: 2
- Size: M
- Model: standard
- Provides: feature:api-indexes
- Depends on: API-002, API-003, API-008, API-009, read-model:IndexListQuery, read-model:IndexPageQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Indexes/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Indexes/`
- Read first: `docs/06-architecture.md` section 6 (index routes); `docs/07-data-model.md` section 7 (rows `IndexList`, `IndexPage`, `IndexValues`) and section 2.3 (`indexes.status`, `index_values.is_final`); `docs/01-decisions.md` PROD-3, PROD-6

**Goal.** Index values, daily closes and constituents are free to read with attribution.

**Steps.**
1. `GET /api/v1/indexes` (`ListIndexes`): `slug`, `name`, `gameSlug`, `currentValue`, `currentValueAtUtc`, `previousCloseValue`, `changePercent`, `status`.
2. `GET /api/v1/indexes/{indexSlug}` (`GetIndex`): the same plus `baseValue`, `baseDate`, statistics of the read model and `methodologyPath`.
3. `GET /api/v1/indexes/{indexSlug}/values?from=&to=&interval=` (`GetIndexValues`): `interval` `daily` (default) or `hourly`; window from `IApiAccessPolicy.ResolveIndexValuesWindow`. Daily points: `date`, `value`, `open`, `high`, `low`, `constituentCount`, `isFinal`. Hourly points: `time`, `value`.
4. `GET /api/v1/indexes/{indexSlug}/constituents` (`GetIndexConstituents`): current constituents: `position`, `gameSlug`, `itemSlug`, `variantSlug`, `name`, `weightPercent`, `referencePrice`.
5. An unknown index or one with status `Draft` is 404; a `Retired` index is served.
6. All four routes carry `OpenLicenceAttribute` (API-009 step 5). Values have two decimals (PROD-3).

**Acceptance.**
- [ ] Tests: each route returns the fields above; `Draft` is 404; `Retired` is 200.
- [ ] Keyless daily values over 3 years are not shortened; keyless hourly values are 403.
- [ ] Every response has the `Link` licence header and `meta.attribution`.
- [ ] Standard checks pass.

**Out of scope.** The CSV download (API-014). Historical constituent lists by date (not in architecture section 6).

### API-014 Index daily closes CSV download

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:api-index-history-csv
- Depends on: API-003, API-008, read-model:IndexPageQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/IndexHistoryCsv/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/IndexHistoryCsv/`
- Read first: `docs/06-architecture.md` section 6 ("Index CSV download (PROD-6)"); `docs/01-decisions.md` PROD-6

**Goal.** `GET /api/v1/indexes/{indexSlug}/history.csv` serves every final daily close, free and without a key, exactly as architecture section 6 specifies.

**Steps.**
1. Map the route in the `/api/v1` group (operation `DownloadIndexHistoryCsv`), without the JSON envelope.
2. Unknown or `Draft` index: 404. `Retired`: served.
3. Read daily values from the base date to today with `IIndexValuesQuery`; keep rows with `is_final = 1`; write the header row and rows of the cited paragraph, oldest first, invariant culture, two decimals, dates `yyyy-MM-dd`, line ending `\n`.
4. Set the five headers of the cited paragraph (`Content-Type`, `Content-Disposition`, `Link`, `Cache-Control: public, s-maxage=3600`, `X-Robots-Tag: noindex`).
5. The route is counted by API-008 like any other: a keyless request uses the hourly window per address, a keyed request its tier.

**Acceptance.**
- [ ] Test: the body's first line is `date,value,open,high,low,constituent_count`; a provisional close is absent; values read `1000.00`, never `1000` or `1000,00` (run the test under culture `da-DK`).
- [ ] Test: all five headers have the specified values; the file name is `<indexSlug>-daily-closes.csv`.
- [ ] `Draft` is 404; request 31 in an hour without a key is 429.
- [ ] Standard checks pass.

**Out of scope.** Hourly index values and item history as CSV (`/account/data/exports/…` on Web, workstream ACC). The `Dataset` structured data that links here (workstream SEO).

### API-015 Endpoint group: search

- Phase: 2
- Size: S
- Model: standard
- Provides: feature:api-search
- Depends on: API-002, API-003, API-008, read-model:SearchQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Search/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Search.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Search/`
- Read first: `docs/07-data-model.md` section 7 (row `Search`); `docs/01-decisions.md` TECH-10; `docs/tasks/GRO-growth-and-distribution.md` task GRO-038 step 2 (how the extension uses this route)

**Goal.** A caller can find an item, variant or index by name; the browser extension uses it to match a Steam market hash name.

**Steps.**
1. `GET /api/v1/search?query=&gameSlug=&limit=` (`Search`). `query` is required, trimmed, 2 to `Api:Search:MaximumQueryLength` (100) characters; `limit` defaults to `Api:Search:DefaultLimit` (10), maximum `Api:Search:MaximumLimit` (50); `gameSlug` is optional. Invalid input is a 400 problem.
2. Call `ISearchQuery` with the text, game slug and limit.
3. Response `results`, in the read model's order: `type` (document type), `name`, `gameSlug`, `slug`, `variantSlug` (null unless a variant), `path` (site path), `referencePrice` (when the read model carries one). Scores are not returned.
4. An empty result is 200 with an empty list, never 404.

**Acceptance.**
- [ ] Tests: results keep the fake's order; a one-character query, a 101-character query and `limit=51` are 400; no result is 200 with `[]`.
- [ ] A query containing `%`, `'` and `<` is passed to the query unchanged and the response body is valid JSON.
- [ ] Standard checks pass.

**Out of scope.** Site search suggestions (`/search/suggestions.json` on Web). Changing ranking (workstream DAT).

### API-016 Endpoint group: marketplaces

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:api-marketplaces
- Depends on: API-002, API-003, API-008, read-model:MarketplaceListQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Marketplaces/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Marketplaces/`
- Read first: `docs/06-architecture.md` section 6 (route `/api/v1/marketplaces`) and section 8 (`Marketplaces:<Name>:Fees:*`); `docs/07-data-model.md` section 7 (row `MarketplaceList`); `docs/01-decisions.md` MON-5

**Goal.** The list of displayed marketplaces and their fees.

**Steps.**
1. `GET /api/v1/marketplaces` (`ListMarketplaces`): `IMarketplaceListQuery`.
2. Fields per marketplace: `slug`, `name`, `websiteUrl`, `marketplaceType`, `fees` (`sellerFeePercent`, `buyerFeePercent`, `depositFeePercent`, `withdrawalFeePercent`, `verifiedOnDate`, `sourceUrl`), `itemCoverageCount`, `cheapestSharePercent`.
3. Order by `name`, ordinal, ignoring case. Affiliate status and affiliate addresses are never returned and never affect order (MON-5).
4. Register the example.

**Acceptance.**
- [ ] Test: fields above are present; the order is alphabetical whatever order the fake returns.
- [ ] The response has no property whose name contains `affiliate`.
- [ ] Standard checks pass.

**Out of scope.** Marketplace profile and comparison data (site pages only).

### API-017 Endpoint group: movers

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:api-movers
- Depends on: API-002, API-003, API-008, read-model:MoversQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Movers/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Movers/`
- Read first: `docs/06-architecture.md` section 6 (route `…/movers`) and section 8 (`Movers:*`); `docs/07-data-model.md` section 7 (row `Movers`); `docs/01-decisions.md` PROD-8

**Goal.** The movers snapshot of a game for one window and direction.

**Steps.**
1. `GET /api/v1/games/{gameSlug}/movers?window=&direction=` (`ListMovers`). `window` must be one of `Movers:Windows` (default the first, `24-hours`); `direction` is `gainers` (default) or `losers`. Other values are a 400 problem naming the allowed values.
2. Call `IMoversQuery`; null (unknown game) is 404.
3. Response: `window`, `direction`, `snapshotAtUtc`, and `rows`: `rank`, `itemSlug`, `variantSlug`, `name`, `referencePrice`, `previousPrice`, `changePercent`.
4. Register the example.

**Acceptance.**
- [ ] Tests: default parameters give `24-hours` and `gainers`; `window=1-day` is 400; unknown game is 404; rows keep the fake's rank order.
- [ ] Standard checks pass.

**Out of scope.** The movers widget (API-034).

### API-018 Endpoint group: currencies

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:api-currencies
- Depends on: API-002, API-003, API-008, read-model:ExchangeRatesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Currencies/`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Currencies/`
- Read first: `docs/06-architecture.md` section 6 (route `/api/v1/exchange-rates`); `docs/07-data-model.md` section 7 (row `ExchangeRates`); `docs/01-decisions.md` DATA-7, URL-3

**Goal.** Callers can convert the United States dollar prices of the API with the same rates the site uses.

**Steps.**
1. `GET /api/v1/exchange-rates` (`ListExchangeRates`): `IExchangeRatesQuery`.
2. Response: `baseCurrencyCode` (`USD`), `source` (`European Central Bank daily reference rates`), and `rates`: `currencyCode`, `rate` (units of that currency for one dollar), `rateDate`.
3. Order by `currencyCode`. When the read model is empty return 200 with an empty list.
4. Register the example.

**Acceptance.**
- [ ] Test: fields above; order by code; `rateDate` is a date without a time.
- [ ] Standard checks pass.

**Out of scope.** Game currencies in real money (phase 5, workstream EXP). Converting prices inside other routes: every price stays in dollars (URL-3).

### API-019 Browser extension status endpoint

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:api-extension-status
- Depends on: API-001, API-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/ExtensionStatus/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.ExtensionStatus.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/ExtensionStatus/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 8 ("Policy risks"); `docs/tasks/GRO-growth-and-distribution.md` section "Capabilities requested from other workstreams" (row `feature:api-extension-status`); `docs/01-decisions.md` DATA-4

**Goal.** The owner can switch the browser extension off, or force an update, by changing configuration.

**Steps.**
1. Map `GET /api/extension/v1/status` directly on the root builder (the one exception to convention 2), excluded from the OpenAPI document, mapped whatever `Features:PublicApi` says.
2. Body, without the envelope: `{ "isEnabled": <Api:ExtensionStatus:IsEnabled, default true>, "minimumVersion": "<Api:ExtensionStatus:MinimumVersion, default 1.0.0>" }`. Read through `IOptionsMonitor` so an environment change with a restart, or a changed file, takes effect.
3. `MinimumVersion` is validated at start as three dot-separated integers.
4. Header `Cache-Control: public, max-age=300`. No key, no rate limit filter, no cookies.

**Acceptance.**
- [ ] Test: default body equals `{"isEnabled":true,"minimumVersion":"1.0.0"}`; with `IsEnabled` false the body says false.
- [ ] Test: `MinimumVersion` `1.0` fails validation at start.
- [ ] The route answers 200 when `Features:PublicApi` is false.
- [ ] Standard checks pass.

**Out of scope.** The extension itself (workstream GRO).

### API-020 Key management service for the account area

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:api-key-management
- Depends on: API-002, API-004, API-005, milestone:accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/KeyManagement/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/KeyManagement/`
- Read first: `docs/06-architecture.md` section 6 ("Authentication", `MaximumKeys`, the paragraph "Removed"); this file, "Choices made" (row "Key management for the account area")

**Goal.** The `/account/api-keys/` page of workstream ACC lists, creates and revokes a user's keys by calling one service in the same process (MIN-2). There are no internal routes.

**Steps.**
1. `IApiKeyManagementService` (public, registered scoped by the module): `ListAsync(userIdentifier)` returning `identifier`, `name`, `keyPrefix`, `tierName`, `lastUsedOn`, `revokedAtUtc`, `requestsToday`, `requestsPerDay` and `maximumKeys` for the user's tier; `CreateAsync(userIdentifier, name)` (tier from `IApiTierResolver` with stored tier `Free`; returns the list fields plus the plain key, this once; throws `ApiKeyLimitReachedException` at the limit and `ArgumentException` for an invalid name); `RevokeAsync(userIdentifier, apiKeyIdentifier)` (false when it is not that user's key); `GetUsageAsync(userIdentifier, apiKeyIdentifier, days)` (default 30, maximum 90; `usageDate`, `requestCount`, `rejectedCount` per day).
2. The service checks that the key belongs to the user on every call; it never returns the hash.

**Acceptance.**
- [ ] Integration tests: a created key authenticates on a `/api/v1` probe route; the list never contains the plain key or the hash; a second `Free` key throws `ApiKeyLimitReachedException`; after revoking, the key is refused within the cache time; another user's key cannot be revoked.
- [ ] Standard checks pass.

**Out of scope.** The account page (workstream ACC).

### API-021 Owner key commands and attribution enforcement procedure

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:api-owner-key-commands
- Depends on: API-004, contract:IHostCommand, milestone:accounts
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/KeyCommands/`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/KeyCommands/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Free API tier"); `docs/06-architecture.md` section 6 ("Internal export (REPO-1)"); `docs/tasks/FND-foundation.md` task FND-009 step 4 (`IHostCommand`)

**Goal.** The owner can issue the internal key for the suite's other application and suspend a key that is used publicly without attribution. Production on simply.com has no command line (HOST-1): the commands run on a development machine with the production connection string, which works only if simply.com accepts remote connections to the production database. Verify that first and record it; if it does not, build and test the commands anyway and report that the owner needs another way to run them in production (a decision for the architecture document).

**Steps.**
1. `CreateInternalApiKeyHostCommand` (`Name` `create-internal-api-key`): arguments user identifier and key name; creates a key with tier `Internal` through `IApiKeyStore`; prints the plain key once to standard output; exit code 0, or 1 with a message for a missing user or the key limit.
2. `SuspendApiKeyHostCommand` (`suspend-api-key`): argument the 12-character prefix; calls `RevokeByPrefixAsync`; prints the key name and user identifier; exit code 3 when no active key has that prefix.
3. `ListApiKeysHostCommand` (`list-api-keys`): prints prefix, user identifier, tier, last used date and today's request count for every active key, one tab-separated line each.
4. `attribution-enforcement-procedure.md` in the same folder, for the owner: how to find the key behind a public use, the one warning email (text included, sent from the support mailbox), the 14-day wait, the suspend command, and how a researcher gets the extended tier (a `Manual` entitlement row, data model section 2.6).

**Acceptance.**
- [ ] Integration tests: the internal key authenticates and is never rate limited; suspend makes `FindActiveByHashAsync` return null; an unknown prefix gives exit code 3.
- [ ] No command writes a plain key to the log (only standard output, only at creation).
- [ ] Standard checks pass.

**Out of scope.** Sending the warning email automatically. Granting the `Manual` entitlement (workstream MON).

### API-022 Commercial tier rules

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:api-commercial-tiers
- Depends on: API-006, API-008, API-009, read-model:EntitlementsQuery, milestone:billing
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Shared/CommercialTiers/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.CommercialTiers.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Shared/CommercialTiers/`
- Read first: `docs/05-monetisation-plan.md` sections 6.2 and 8; `docs/06-architecture.md` section 7 ("Entitlements") and section 8 (`Plans:*`, `Api:Tiers:*`); `docs/07-data-model.md` section 2.6 (`entitlements`); `docs/01-decisions.md` MON-2, DATA-5

**Goal.** A subscriber's keys get the limits of the plan they pay for within a minute of a change, and paid-only features can ask one service whether the caller has them.

**Steps.**
1. `EntitlementUserTierSource` (`IUserTierSource`): returns `ApiTierName` from `IEntitlementsQuery.GetAsync(userIdentifier)`; cached per user for `Api:CommercialTiers:CacheSeconds` (60). An expired entitlement (`valid_until_utc` in the past) resolves to `Free`.
2. `TierSynchronisationRule` (`IApiKeyAdmissionRule`): when the resolved tier differs from `api_keys.tier_name`, call `SetTierAsync` so the account page shows the truth.
3. `KeyOverPlanLimitRule` (`IApiKeyAdmissionRule`): when the user has more active keys than `MaximumKeys` of the resolved tier, only the keys with the lowest identifiers up to that number are admitted; the others get `ApiProblems.Forbidden("key-over-plan-limit", …)`. Nothing is deleted on a downgrade (monetisation plan section 6.2).
4. `IApiCommercialAccess.GetAsync(ApiCaller caller)` returns `CommercialAccess(string PlanName, bool CanBulkExport, bool CanUseWebhooks)` from the same read model; a keyless caller gets all false; tier `Internal` gets all true.
5. Tests cover every tier of `Api.Tiers.json` against the table of monetisation plan section 8.

**Acceptance.**
- [ ] Tests with a fake entitlement query: a `Pro` user's key is limited at 5,000 per day and gets full daily history; after the fake changes to `Free` and 60 seconds pass, the same key is limited at 500 and `tier_name` is updated.
- [ ] A user with three keys who drops from `Metered199` to `Pro` keeps one working key; the other two answer 403.
- [ ] `CanBulkExport` and `CanUseWebhooks` are false for `Free` and Plus, true for `Pro` and the metered plans.
- [ ] Standard checks pass.

**Out of scope.** Checkout, subscriptions and the `entitlements` row (workstream MON). Enterprise contracts and overage billing (not built).

### API-023 Open dataset: daily aggregate reader and CSV export command

- Phase: 3
- Size: M
- Model: standard
- Provides: contract:IDailyAggregateReader, feature:open-dataset-export
- Depends on: API-001, contract:IHostCommand, contract:DatabaseFixture, table:marketplaces-and-prices, table:indexes-movers-capitalisation, table:catalogue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Exports/DailyAggregates/`, `site/src/VirtualEconomyIndex.Api/Exports/OpenDataset/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.OpenDataset.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Exports/DailyAggregates/`, `site/tests/VirtualEconomyIndex.Api.Tests/Exports/OpenDataset/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Open dataset"); `docs/07-data-model.md` section 2.2 (`reference_price_daily`, `price_rollups_daily`) and section 2.3 (`index_values`); `docs/01-decisions.md` PROD-6, DATA-5; this file, "Choices made" (rows "Open dataset job" and "Open dataset columns")

**Goal.** One command writes the monthly open dataset as CSV files; the same reader later feeds the paid bulk export.

**Steps.**
1. `IDailyAggregateReader.ReadAsync(string gameSlug, DateOnly from, DateOnly to, CancellationToken)` returns `IAsyncEnumerable<DailyAggregateRow>`: `Date`, `ItemSlug`, `VariantSlug`, `ReferenceClose`, `LowestAsk`, `MarketplaceCount`, `ListedQuantity`. Source: `reference_price_daily` joined to the catalogue, ordered by date then variant; `LowestAsk` is the minimum `low_price` of that variant and day in `price_rollups_daily` (null when no row). One streamed statement through the context, command timeout `Api:OpenDataset:CommandTimeoutSeconds` (600); rows with a null close are skipped.
2. `DailyAggregateCsvWriter.WriteAsync(Stream, IAsyncEnumerable<DailyAggregateRow>, bool includeLowestAsk)`: header `date,item_slug,variant_slug,reference_close,lowest_ask,marketplace_count,listed_quantity` (without `lowest_ask` when the flag is false); invariant culture; four decimals at most; `\n` line endings.
3. `ExportOpenDatasetHostCommand` (`Name` `export-open-dataset`): arguments month `yyyy-MM` (default: the previous month) and output folder (default `Api:OpenDataset:OutputDirectory`). It writes `<gameSlug>-daily-aggregates-<yyyy-MM>.csv` per released game with `includeLowestAsk` false (the open dataset holds the cross-market reference price only), `index-daily-closes.csv` (every final daily close of every `Live` or `Retired` index since its base date: `index_slug,date,value,open,high,low,constituent_count`), `LICENSE.txt` (Creative Commons Attribution 4.0 notice and the attribution line), `README.md` (column descriptions, methodology link) and `checksums.sha256`.
4. Files are written to a temporary name and renamed; running twice gives byte-identical files.

**Acceptance.**
- [ ] Integration test on the sample data: the files exist, the pinned variant `ak-47-redline` / `field-tested` has one row per day of the month, and a provisional index close is absent.
- [ ] Two runs produce equal checksums; exit code 1 and no partial file for a malformed month.
- [ ] No file contains a marketplace name or slug (DATA-5).
- [ ] Standard checks pass.

**Out of scope.** Parquet and publication (API-024). The monthly schedule (`operations:open-dataset-schedule`, workstream OPS).

### API-024 Open dataset: Parquet files and publication procedure

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:open-dataset-publication
- Depends on: API-023
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Api/VirtualEconomyIndex.Api.csproj`, `site/src/VirtualEconomyIndex.Api/Exports/OpenDatasetPublication/`, `site/tests/VirtualEconomyIndex.Api.Tests/Exports/OpenDatasetPublication/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Open dataset" and the targets paragraph); `docs/01-decisions.md` PROD-6, REPO-5; `docs/tasks/OWN-owner-actions.md` (the row "GitHub organisation")

**Goal.** Each CSV file of the open dataset has a Parquet twin, and the owner has an exact monthly procedure for publishing to GitHub, Kaggle, Hugging Face and Zenodo.

**Steps.**
1. Add the package `Parquet.Net` (newest stable release that supports `net10.0`; Verify the licence is MIT and write the version in the completion note) to `Directory.Packages.props` and reference it from the Api project. If no release supports `net10.0`, stop and report.
2. `CsvToParquetConverter.ConvertAsync(string csvPath)` writes `<same name>.parquet` with the same columns (date columns as date, prices as decimal with scale 4, counts as 32-bit integers, slugs as text). `ExportOpenDatasetHostCommand` (API-023) is not edited: `ExportOpenDatasetParquetHostCommand` (`IHostCommand`, `Name` `export-open-dataset-parquet`, argument the output folder) converts every CSV file of the folder and rewrites `checksums.sha256` to list every file once.
3. The same command writes `dataset-metadata.json` (Kaggle format: title, licence `CC-BY-4.0`, description) and `CITATION.cff`.
4. `publication-procedure.md` in the source folder, for the owner: one-time creation of the public repository `open-dataset` in the GitHub organisation, the Kaggle dataset, the Hugging Face dataset and the Zenodo link to the GitHub repository (a release mints the digital object identifier); then the monthly steps: run both commands, check row counts against the previous month, commit, tag `<yyyy-MM>`, upload to Kaggle and Hugging Face, record the identifier on `/press/`. Mark every third-party screen step "Verify".

**Acceptance.**
- [ ] Test: a CSV file of three rows converts to a Parquet file that reads back as the same three rows with the stated types.
- [ ] `checksums.sha256` lists every CSV and Parquet file once.
- [ ] The procedure names every command with its arguments and contains no credential.
- [ ] Standard checks pass.

**Out of scope.** Automated upload to any third party. Creating the accounts (owner; no fixed `owner:` capability exists for Kaggle, Hugging Face or Zenodo, so the procedure lists them as first-run steps).

### API-025 Bulk export CSV endpoint

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:api-bulk-export
- Depends on: API-008, API-022, API-023, table:money-api-operations, milestone:billing
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/BulkExport/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.BulkExport.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/BulkExport/`
- Read first: `docs/06-architecture.md` section 6 (route `…/exports/daily-aggregates.csv`); `docs/05-monetisation-plan.md` sections 6.2 (row `BulkExport`) and 8; `docs/07-data-model.md` section 2.6 (`export_usage_counters`); `docs/01-decisions.md` DATA-5, MON-2

**Goal.** Pro and metered customers download one year of daily aggregates per game as CSV.

**Steps.**
1. `GET /api/v1/games/{gameSlug}/exports/daily-aggregates.csv?year=` (`DownloadDailyAggregates`), with `RequiresApiKeyAttribute`. `year` is required, from 2026 to the current year; otherwise 400. Unknown game: 404.
2. `IApiCommercialAccess`: without `CanBulkExport` return `ApiProblems.Forbidden("bulk-export-requires-commercial-plan", …)`.
3. Before streaming, in one statement, insert or increment today's `export_usage_counters.bulk_export_count` for the user; when the count before the increment is already `Api:BulkExport:MaximumExportsPerDay` (20), do not increment and return 429 with `Retry-After` to the next 00:00 Coordinated Universal Time.
4. Stream `IDailyAggregateReader` rows for the year through `DailyAggregateCsvWriter` (all seven columns) straight to the response body; never buffer the file in memory.
5. Headers: `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename="<gameSlug>-daily-aggregates-<year>.csv"`, `Cache-Control: private, no-store`, `X-Robots-Tag: noindex`.
6. The request counts once against the key's daily limit (API-008).

**Acceptance.**
- [ ] Tests: keyless is 401; a `Free` key is 403; a `Pro` key gets the header row and the fake reader's rows.
- [ ] Integration test: the counter row increments once per download and the 21st download of a day is 429 without an increment.
- [ ] A fake reader of 200,000 rows completes with the process's managed memory growing by less than 50 MB.
- [ ] Standard checks pass.

**Out of scope.** Parquet over the API. The per-user CSV exports under `/account/data/exports/` (workstream ACC).

### API-026 Webhook registration for Pro

- Phase: 3
- Size: L
- Model: senior
- Provides: feature:api-webhooks
- Depends on: API-003, API-008, API-022, table:accounts-and-retention-features, milestone:billing
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Endpoints/Webhooks/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Webhooks.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Endpoints/Webhooks/`
- Read first: `docs/05-monetisation-plan.md` section 6.2 (row `Webhooks`); `docs/02-product-specification.md` section 6.3 (alert channels); `docs/06-architecture.md` section 11 (rows on server-side request forgery and notification targets); `docs/07-data-model.md` section 2.5 (`notification_channels`); this file, "Choices made" (row "Webhook signing secret")

**Goal.** A Pro or metered customer registers an HTTPS address that receives alert events; the address is proven reachable and safe before it is stored as verified.

**Steps.**
1. Routes, all with `RequiresApiKeyAttribute` and the `ApiWrite` cross-origin policy, refused with `ApiProblems.Forbidden("webhooks-require-commercial-plan", …)` without `CanUseWebhooks`: `GET /api/v1/webhooks`, `POST /api/v1/webhooks` (body `{ "url": "https://…" }`), `DELETE /api/v1/webhooks/{webhookIdentifier}`. They read and write `notification_channels` rows of type `Webhook` belonging to the key's user.
2. `WebhookAddressValidator`: scheme `https`, no user information, port 443 or absent, at most 1,000 characters; every resolved address must be public (reject loopback, private, link-local, carrier-grade, multicast and unique-local ranges). The named `HttpClient` has no automatic redirects, a 5-second timeout and a `ConnectCallback` that connects only to the address that was validated.
3. Signing: secret = Base64 URL of HMAC-SHA256(`Api:Webhooks:SigningMasterSecret`, `webhook:<identifier>`); each delivery carries `X-VirtualEconomyIndex-Signature: t=<unix seconds>,v1=<hexadecimal HMAC-SHA256 of "<t>.<body>" with the secret>`. `WebhookSigner` implements both.
4. `POST`: at most `Api:Webhooks:MaximumEndpointsPerUser` (5), else 409. Insert the row unverified, send a signed `{ "type": "webhook.verification", "webhookIdentifier": …, "sentAtUtc": … }`; a 2xx answer sets `is_verified` and `verified_at_utc` and returns 201 with `identifier`, `url`, `signingSecret` (this once); anything else deletes the row and returns `ApiProblems.Unprocessable("webhook-verification-failed", …)`.
5. With an empty master secret the three routes are not mapped. Responses are `no-store`.

**Acceptance.**
- [ ] Validator tests: `http://`, `https://127.0.0.1`, `https://10.0.0.5`, `https://[::1]`, a port other than 443 and a host resolving to a private address are refused.
- [ ] Tests with a stub handler: 200 verifies and returns the secret; 500, a redirect and a timeout give 422 and leave no row; the signature validates with the returned secret.
- [ ] A `Free` key is 403; another user's webhook cannot be listed or deleted.
- [ ] Standard checks pass.

**Out of scope.** Delivering alert events (`feature:alerts-webhook-channel`, workstream ACC, which signs as in step 3). Discord webhooks (an alert channel of ACC).

### API-027 OpenAPI document

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:api-openapi-document
- Depends on: API-010, API-011, API-012, API-013, API-014, API-015, API-016, API-017, API-018
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Documentation/OpenApi/`, `site/tests/VirtualEconomyIndex.Api.Tests/Documentation/OpenApi/`
- Read first: `docs/06-architecture.md` section 6 (route `/api/openapi/v1.json`, "Authentication", "Rate limits", "Envelope"); `docs/tasks/FND-foundation.md` task FND-005 (`IEndpointModule`)

**Goal.** `/api/openapi/v1.json` is served by this module (the web host of FND-012 registers no OpenAPI document) and describes every public route completely enough to generate the documentation page and a client.

**Steps.**
1. The module calls `services.AddOpenApi("v1")` and an `IEndpointModule` maps it with `MapOpenApi("/api/openapi/{documentName}.json")`, only when `Features:PublicApi` is true.
2. Document transformer: title `Virtual Economy Index API`, version `v1`, description with the attribution requirement, licence Creative Commons Attribution 4.0 for index data, terms address `<Api:Documentation:SiteBaseAddress>/legal/terms/`, one server `https://virtualeconomyindex.com`, security scheme `bearer` (HTTP bearer, format `vei_` key), tags sorted by name.
3. Operation transformer: adds the optional bearer requirement (required on routes with `RequiresApiKeyAttribute`); responses 400, 401, 404 and 429 as `application/problem+json`; the response headers `RateLimit-Limit`, `RateLimit-Remaining`, `RateLimit-Reset`; and the example from the `ApiExampleDescriptor` with the same operation name.
4. Schema transformer: names without the `Response` suffix; `decimal` as `number`; dates as `string` with format `date` or `date-time`.
5. Test helper `OpenApiDocumentReader` that loads the document from the test host.

**Acceptance.**
- [ ] Test: every route under `/api/v1` in the endpoint data source appears in the document; no path starts with `/embed`, `/api/extension`, `/api/docs` or `/health`.
- [ ] Test: every operation has `operationId`, `summary`, a 200 response with an example that deserialises into the declared schema, and the three rate limit headers.
- [ ] Test: an operation without a registered example fails the test with the operation name in the message.
- [ ] Standard checks pass.

**Out of scope.** The HTML page (API-028). An interactive console (a later `packages` task, architecture section 6).

### API-028 Documentation page

- Phase: 3
- Size: L
- Model: standard
- Provides: page:api-documentation
- Depends on: API-027
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Documentation/Page/`, `site/src/VirtualEconomyIndex.Api/Documentation/Sections/`, `site/src/VirtualEconomyIndex.Api/Resources/Documentation/Page/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Documentation.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Documentation/Page/`
- Read first: `docs/06-architecture.md` section 6 ("API documentation", row "no separate `robots.txt`"); `docs/05-monetisation-plan.md` sections 6.4 and 8; `docs/04-traffic-growth-and-retention-playbook.md` section 9; `docs/01-decisions.md` PROD-7, POS-5

**Goal.** `GET /api/docs/` is the one indexable page under `/api/`: complete without JavaScript, generated from the OpenAPI document around hand-written sections.

**Steps.**
1. `Sections/`: `getting-a-key.md`, `authentication.md`, `limits.md`, `attribution.md`, `commercial-use.md`, `embeds.md`, `index-csv-download.md`, `changelog.md`, each starting with one `##` heading. `limits.md` contains the token `{{tier-table}}`, replaced by a table built from `ApiTierCatalogue`. `commercial-use.md` holds the only upgrade link, to `<site>/pricing/`. `embeds.md` shows the snippet of playbook section 9 for each widget. `changelog.md` starts with one dated entry for version 1. Numbers in the text come only from the cited sections.
2. `DocumentationPageBuilder`: at first request builds the page once (Verify that `IOpenApiDocumentProvider` of `Microsoft.AspNetCore.OpenApi` 10 returns the document in process; if not, stop and report): sections in the order above rendered with Markdig (raw HTML disabled), then one block per operation grouped by tag: method, path, parameters table, response schema as a property table, example, problem types.
3. Page shell (public class `DocumentationPageShell`, reused by API-029): `lang="en"`, title, meta description, `<link rel="canonical" href="https://virtualeconomyindex.com/api/docs/">`, `<meta name="robots" content="index, follow">`, the style sheet `<Api:Documentation:SiteBaseAddress>/styles/site.css` (default `https://virtualeconomyindex.com`), a table of contents with fragment links, no script, no cookies.
4. Routes on the root builder: `GET /api/docs/` (`Cache-Control: public, s-maxage=3600`), `GET /api/docs` (301 to `/api/docs/`). No `robots.txt` here: the site's `robots.txt` (workstream SEO) disallows `/api/` except `/api/docs/`.

**Acceptance.**
- [ ] Test: the page contains each section heading once, every operation of the document, the tier numbers of `Api.Tiers.json`, exactly one link to `/pricing/`, no `<script`, and no `Set-Cookie`.
- [ ] Test: headers and canonical as specified; `/api/docs` redirects with 301.
- [ ] The owner approves the section text by merging (PROD-7).
- [ ] Standard checks pass.

**Out of scope.** API terms on `/legal/terms/` (workstream CNT). The status page (API-029).

### API-029 Status and changelog page

- Phase: 3
- Size: M
- Model: standard
- Provides: page:api-status
- Depends on: API-028, table:marketplaces-and-prices, table:indexes-movers-capitalisation, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Documentation/Status/`, `site/src/VirtualEconomyIndex.Api/Resources/Documentation/Status/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Status.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Documentation/Status/`
- Read first: `docs/06-architecture.md` section 6 (first paragraph on versions) and section 4.2 (rows `ReferencePriceJob`, `IndexDailyCloseJob`, `ExchangeRateImportJob`); `docs/07-data-model.md` sections 2.2 (`reference_prices`, `exchange_rates`) and 2.3 (`index_values`)

**Goal.** A developer can see whether the data behind the API is fresh, which versions exist and what changed.

**Steps.**
1. `ApiStatusReader`: three statements through the context, result cached `Api:Status:CacheSeconds` (60): newest `reference_prices.calculated_at_utc`; newest final daily close date per `Live` index; newest `exchange_rates` rate date.
2. State per row: `Operational`, or `Delayed` when older than `Api:Status:ReferencePriceDelayedAfterMinutes` (30), `IndexCloseDelayedAfterHours` (30, counted from 00:00 of the expected close) or `ExchangeRateDelayedAfterDays` (4).
3. `GET /api/v1/status` (`GetStatus`, envelope, with an example): `version` (`v1`), `data` rows (`name`, `state`, `lastUpdatedAtUtc`), and `versions` from `Api:Status:Versions` (`name`, `state` `Current` or `Deprecated`, `sunsetDate`; architecture section 6: `/api/v1/` stays 12 months after `/v2/` appears). It needs no key and is counted like any other route.
4. `GET /api/docs/status/` on the root builder: an HTML page in the shell of API-028 (reuse `DocumentationPageShell`; do not edit it) with the status table, the versions table and the rendered `Documentation/Sections/changelog.md` (read only). `<meta name="robots" content="noindex, follow">`, `Cache-Control: public, max-age=60`.
5. A database failure renders state `Unknown` for every row with status 200; it never returns 500.

**Acceptance.**
- [ ] Integration test on the sample data: all rows `Operational` at the sample clock; `Delayed` after the fake clock moves 31 minutes.
- [ ] Test: the page contains the first changelog entry and no `<script`; with a failing reader the page still renders.
- [ ] Standard checks pass.

**Out of scope.** Uptime monitoring and incident history (an upgrade, MIN-6). Editing the changelog text (each later API change adds its own entry in the task that makes it).

### API-030 Embed frame, line chart and attribution link rule

- Phase: 3
- Size: L
- Model: standard
- Provides: contract:EmbedFrame
- Depends on: API-001, API-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Embeds/Shared/`, `site/src/VirtualEconomyIndex.Api/Resources/Embeds/Shared/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.Embeds.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Embeds/Shared/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Embeddable widgets", every bullet); `docs/06-architecture.md` section 6 ("Caching", last sentence) and section 3.5; `docs/03-search-engine-optimisation-playbook.md` section 9 (row "Embeddable widgets"); `docs/09-interface-design-system.md` sections 2.2 (colour tokens), 6.1 and 6.5

**Goal.** Everything the four widgets share: the HTML frame, parameters, headers, a server-drawn line chart and the attribution link rule.

**Steps.**
1. `EmbedParameters.Parse(HttpContext)`: `theme` (`dark` default, `light`), `range` (`90-days` default, `30-days`); unknown values fall back to the default; never an error.
2. `EmbedHeadersConvention` (`Embed`, `Order` 100): `Cache-Control: public, s-maxage=<Api:Embeds:SharedMaximumAgeSeconds, 300>`, `X-Robots-Tag: noindex`, `Content-Security-Policy: frame-ancestors *`. The embed group has no key, no rate limit filter and no cross-origin headers.
3. `EmbedDocument.Render(EmbedParameters, string title, string bodyHtml, string canonicalPath)`: a complete HTML document with `data-theme`, one inline `<style>` from the embedded `embed.css` (token values copied from design system section 2.2 for both themes), the body, and the footer link of step 4. No script, no image, no font file, no external address except that link.
4. Attribution link rule, `EmbedAttributionLink`: exactly one `<a>` per embed; `href` is `<Api:Embeds:SiteBaseAddress>` plus the canonical path of the item or index page, without query parameters; the anchor text is exactly `Virtual Economy Index`; `target="_blank" rel="noopener"`; never `nofollow`, never a keyword. The embed does not check whether the host page kept its own outer link.
5. `EmbedLineChartRenderer.Render(IReadOnlyList<EmbedChartPoint> points, string accessibleTitle, string accessibleDescription)`: one `<svg viewBox="0 0 640 240" role="img">` with `<title>`, `<desc>`, one path, minimum and maximum value labels, first and last date labels, colours through CSS classes, numbers in invariant culture. Fewer than two points renders the localised text "No data".
6. `EmbedNotFound`: a small HTML document with status 404 and `public, s-maxage=60`.

**Acceptance.**
- [ ] Tests: `theme=blue` gives `dark`; `range=5-years` gives `90-days`; the three headers are present on a probe embed route; no `Set-Cookie`.
- [ ] Test: a rendered document contains exactly one `<a`, no `<script`, no `<img`, and no `http` address other than the attribution link.
- [ ] Chart tests: 90 points give one path inside the view box; one point gives "No data"; output is identical under culture `da-DK`.
- [ ] Standard checks pass.

**Out of scope.** The widgets (API-031 to API-034). The "Get this chart" button and outer snippet on site pages (workstream WEB).

### API-031 Widget: price badge

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:embed-price-badge
- Depends on: API-030, read-model:ItemPageQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Embeds/PriceBadge/`, `site/src/VirtualEconomyIndex.Api/Resources/Embeds/PriceBadge/`, `site/tests/VirtualEconomyIndex.Api.Tests/Embeds/PriceBadge/`
- Read first: `docs/06-architecture.md` section 6 (route `/embed/v1/items/{gameSlug}/{itemSlug}/card`); `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Embeddable widgets"); `docs/09-interface-design-system.md` sections 5.1, 5.2 and 5.4; `docs/01-decisions.md` DATA-3, URL-3, URL-5

**Goal.** A small card showing an item's current reference price, for wikis and blogs.

**Steps.**
1. `GET /embed/v1/items/{gameSlug}/{itemSlug}/card?variant=&theme=` in the embed group. `IItemPageQuery`; null or index state `Hidden` returns `EmbedNotFound`. `variant` selects a variant slug; absent or unknown selects the default variant.
2. Body: item name, variant name, the reference price in United States dollars formatted as design system section 5.1, the 7-day change formatted as section 5.2 with a sign and a text arrow (never colour alone), "from {count} marketplaces", and "observed {time} UTC" as section 5.4 (DATA-3).
3. An item without a current price shows the last known price with its date (URL-5), or the localised "No price yet".
4. Render with `EmbedDocument`; canonical path is the item page path of the read model. Text through `IStringLocalizer`.

**Acceptance.**
- [ ] Tests with fakes: the card shows name, price `$31.20`, marketplace count and observed time; an unknown variant falls back to the default; `Hidden` and unknown items are 404.
- [ ] The response has the embed headers and exactly one link, to the item page.
- [ ] Standard checks pass.

**Out of scope.** An SVG image badge for items (not specified). Per-marketplace prices in embeds.

### API-032 Widget: item chart

- Phase: 3
- Size: S
- Model: standard
- Provides: feature:embed-item-chart
- Depends on: API-030, read-model:ItemPageQuery, read-model:PriceHistoryQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Embeds/ItemChart/`, `site/src/VirtualEconomyIndex.Api/Resources/Embeds/ItemChart/`, `site/tests/VirtualEconomyIndex.Api.Tests/Embeds/ItemChart/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Embeddable widgets"); `docs/07-data-model.md` section 7 (rows `ItemPage`, `PriceHistory`); `docs/01-decisions.md` MON-1, URL-5, PROD-8

**Goal.** A price history chart of one item variant that any site can embed.

**Steps.**
1. `GET /embed/v1/items/{gameSlug}/{itemSlug}/chart?variant=&theme=&range=` in the embed group. Resolve the item and variant as in API-031 step 1 (own code in this folder; do not reference the price badge folder).
2. Call `IPriceHistoryQuery` with the variant identifier, no marketplace identifier, daily granularity, and a window of 30 or 90 days ending today. The window is never longer than 90 days, whatever the parameters (MON-1).
3. Body: a heading with item and variant name, the latest reference price, the chart from `EmbedLineChartRenderer` with an accessible description stating the first value, last value, lowest and highest value and the dates, then the attribution footer.
4. A retired item shows its last 90 days of known history ending at its last price date (URL-5).
5. Text through `IStringLocalizer`.

**Acceptance.**
- [ ] Tests with fakes: `range=30-days` requests a 30-day window; `range=10-years` requests 90 days; the fake never receives a marketplace identifier.
- [ ] The response contains one `<svg`, one link to the item page, and the embed headers; unknown item is 404.
- [ ] Standard checks pass.

**Out of scope.** The interactive chart library (site only, TECH-7). Hourly points.

### API-033 Widget: index chart and index badge

- Phase: 3
- Size: M
- Model: standard
- Provides: feature:embed-index-chart
- Depends on: API-030, read-model:IndexPageQuery, read-model:IndexValuesQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Embeds/IndexChart/`, `site/src/VirtualEconomyIndex.Api/Resources/Embeds/IndexChart/`, `site/tests/VirtualEconomyIndex.Api.Tests/Embeds/IndexChart/`
- Read first: `docs/06-architecture.md` section 6 (routes `/embed/v1/indexes/{indexSlug}/chart` and `/badge.svg`); `docs/04-traffic-growth-and-retention-playbook.md` section 9 (snippet and bullets); `docs/01-decisions.md` POS-3, PROD-3, PROD-6

**Goal.** The index chart of the playbook snippet and a one-line SVG badge (the "index ticker") with the last daily close.

**Steps.**
1. `GET /embed/v1/indexes/{indexSlug}/chart?theme=&range=`: `IIndexPageQuery` (null or status `Draft` returns `EmbedNotFound`; `Retired` is served); `IIndexValuesQuery` with daily granularity for 30 or 90 days; only final closes are drawn.
2. Body: index name, last final close with two decimals and its date, change against the previous close with sign and text arrow, the chart, the attribution footer linking to `/indexes/{indexSlug}/`.
3. `GET /embed/v1/indexes/{indexSlug}/badge.svg?theme=`: content type `image/svg+xml`; a 320 by 40 SVG with `role="img"` and a `<title>`, showing the index name, last final close, date and change. It contains no link (an image cannot carry one); the host snippet's outer link is the attribution. Embed headers apply.
4. Both routes send the header `Link: <https://creativecommons.org/licenses/by/4.0/>; rel="license"` (PROD-6).
5. Text through `IStringLocalizer`.

**Acceptance.**
- [ ] Tests with fakes: the chart draws 90 final closes and omits a provisional one; the value reads `1042.37`; `Draft` is 404.
- [ ] The badge is well-formed XML with a `<title>`, no script and no external reference.
- [ ] The snippet address of playbook section 9 (`/embed/v1/indexes/cs2-100/chart?theme=dark&range=90-days`) answers 200 against a fake index `cs2-100`.
- [ ] Standard checks pass.

**Out of scope.** Hourly index values in embeds. Commercial index licensing (contract, monetisation plan section 8).

### API-034 Widget: movers

- Phase: 3
- Size: S
- Model: fast
- Provides: feature:embed-movers
- Depends on: API-030, read-model:MoversQuery
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Embeds/Movers/`, `site/src/VirtualEconomyIndex.Api/Resources/Embeds/Movers/`, `site/src/VirtualEconomyIndex.Api/Configuration/Api.EmbedMovers.json`, `site/tests/VirtualEconomyIndex.Api.Tests/Embeds/Movers/`
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 9 ("Embeddable widgets"); `docs/02-product-specification.md` section 3.9; `docs/06-architecture.md` section 8 (`Movers:*`); `docs/01-decisions.md` PROD-8

**Goal.** A compact list of the biggest gainers or losers of a game.

**Steps.**
1. `GET /embed/v1/games/{gameSlug}/movers?window=&direction=&theme=` in the embed group. `window` is one of `Movers:Windows` (unknown: `24-hours`); `direction` is `gainers` or `losers` (unknown: `gainers`). Unknown values fall back, as for every embed parameter.
2. `IMoversQuery`; null returns `EmbedNotFound`.
3. Body: a heading ("Top gainers, 24 hours"), a table of the first `Api:EmbedMovers:RowCount` (10) rows with rank, item name, reference price and change with sign and text arrow, then the snapshot time in Coordinated Universal Time. Item names are plain text: the only link is the attribution link, to `/{gameSlug}/movers/gainers/` or `/{gameSlug}/movers/losers/`.
4. An empty snapshot shows the localised "No movers in this window".
5. The table has a caption and header cells with `scope="col"`. Text through `IStringLocalizer`.

**Acceptance.**
- [ ] Tests with fakes: 10 rows in rank order; `direction=losers` links to the losers page; `window=1-year` falls back to `24-hours`; unknown game is 404.
- [ ] The response has the embed headers and exactly one `<a`.
- [ ] Standard checks pass.

**Out of scope.** More widget types (stop rule of playbook section 9: none while fewer than 5 embeds are live after 6 months).

### API-035 Contract tests

- Phase: 3
- Size: M
- Model: senior
- Provides: feature:api-contract-tests
- Depends on: API-019, API-020, API-025, API-026, API-027, API-028, API-029, API-031, API-032, API-033, API-034, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Api.Tests/Contract/`
- Read first: `docs/06-architecture.md` section 6 (whole section) and section 12; `docs/01-decisions.md` DATA-3, DATA-5, HOST-2, PROD-6, PROD-8; this file, "Conventions for every API task"

**Goal.** A breaking change to version 1 fails the build, and the rules that hold for every route are tested in one place against real sample data.

**Steps.**
1. `OpenApiSnapshotTests`: compares `/api/openapi/v1.json` with the committed `openapi-v1.snapshot.json`. A path, operation, parameter, response status or response property present in the snapshot and missing or retyped in the live document fails; additions pass. Running with the environment variable `UPDATE_API_SNAPSHOT=1` rewrites the snapshot. A removal is allowed only together with a new `/v2/` path (architecture section 6, first paragraph).
2. `RouteTableTests`: every route of the table in architecture section 6 exists in the endpoint data source, with its method.
3. `EnvelopeContractTests` (integration, sample data): every keyless `GET` operation of the document is called with sample slugs; each answers 200 with `data`, `meta.generatedAtUtc` ending in `Z`, `meta.currencyCode` `USD` and `meta.attribution`; property names are camelCase; every price object has `observedAtUtc` (DATA-3).
4. `HeaderContractTests`: keyed JSON is `private, max-age=60`; embeds carry their three headers; the index CSV carries its five; no route on the host sets `Set-Cookie` (HOST-2); only `/api/docs/` lacks `X-Robots-Tag: noindex`.
5. `RedistributionContractTests`: no marketplace slug whose sample row has `allows_api_redistribution = 0` appears in any response body except the marketplace list (DATA-5).
6. `ErrorContractTests`: 400, 401, 403, 404 and 429 are `application/problem+json` with `type`, `title`, `status`, `detail`, `traceId`.

**Acceptance.**
- [ ] Removing a property from a response record makes `OpenApiSnapshotTests` fail; adding one does not.
- [ ] All six test classes exist and pass against the sample data of `contract:DatabaseFixture`.
- [ ] The snapshot file is committed and equals the live document on the day of the pull request.
- [ ] Standard checks pass.

**Out of scope.** Load tests (workstream OPS). End-to-end tests of the account key page (workstream ACC).
