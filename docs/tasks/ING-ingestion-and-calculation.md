# ING - Ingestion and calculation

Date: 2026-12-16. Workstream code: `ING`. This file agrees with `docs/01-decisions.md`; where a specification document disagrees with the decisions file, the decisions file wins.

## Purpose

This workstream makes prices flow. It builds the connector contract, one connector per launch data source, the pipeline that matches observations to the catalogue and stores them on change, and every background job that turns stored observations into rollups, reference prices, movers, market capitalisation, case expected value, index values and index states. It ends phase 0 with `milestone:prices-flowing` (DATA-1: archive from the first day).

## Owned paths

| Path | Notes |
|---|---|
| `site/src/VirtualEconomyIndex.Ingestion/` | All of it. `Shared/`, `Connectors/<ConnectorName>/`, `Catalogue/CounterStrike2/`, `ExchangeRates/`, `Configuration/Ingestion.<Name>.json` |
| `site/src/VirtualEconomyIndex.Worker/Jobs/` | One folder per job |
| `site/src/VirtualEconomyIndex.Worker/Shared/` | Small helpers used by several jobs |
| `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<Name>.json` | One fragment per job or feature |
| `site/tests/VirtualEconomyIndex.Ingestion.Tests/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Shared/` | Tests |

Not owned: `site/src/VirtualEconomyIndex.Worker/Scheduling/` and `Program.cs` (FND), `site/src/VirtualEconomyIndex.Worker/Distribution/` (GRO), the jobs `AlertEvaluationJob` and `NotificationDispatchJob` (ACC), everything in `VirtualEconomyIndex.Domain` and `VirtualEconomyIndex.Data` (DAT). "Job run logging" (the `job_runs` row per run) is done by the scheduler's job runner in FND; this workstream only reads `job_runs` (ING-027, ING-048) and prunes it (ING-026).

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| ING-001 | Package references for ingestion and worker | 0 | none |
| ING-002 | Connector contract types and options | 0 | `contract:IMarketplaceConnector`, `contract:MarketplaceObservation` |
| ING-003 | Connector HTTP pipeline: User-Agent, rate limiter, resilience, pause | 0 | `contract:AddMarketplaceConnector` |
| ING-004 | Recorded-response handler and connector test harness | 0 | `contract:RecordedResponseHandler` |
| ING-005 | ByMykel catalogue source client | 0 | `connector:ByMykelCatalogue` |
| ING-006 | Skinport connector | 0 | `connector:Skinport` |
| ING-007 | White.market connector | 0 | `connector:WhiteMarket` |
| ING-008 | Waxpeer connector | 0 | `connector:Waxpeer` |
| ING-009 | BitSkins connector | 0 | `connector:BitSkins` |
| ING-010 | Market.CSGO connector | 0 | `connector:MarketCsgo` |
| ING-011 | European Central Bank exchange-rate client | 0 | `connector:EuropeanCentralBank` |
| ING-012 | DMarket connector | 1 | `connector:DMarket` |
| ING-013 | CSFloat connector | 1 | `connector:CsFloat` |
| ING-014 | Steam Community Market connector | 1 | `connector:SteamCommunityMarket` |
| ING-015 | Marketplace and index configuration sync job | 0 | `job:MarketplaceConfigurationSyncJob` |
| ING-016 | Variant matcher and unmatched-name report | 0 | `contract:IVariantMatcher` |
| ING-017 | Change detection and observation writer | 0 | `contract:IObservationChangeWriter` |
| ING-018 | Connector health recorder | 0 | `contract:IConnectorHealthRecorder` |
| ING-019 | Connector polling job and kill switch | 0 | `job:ConnectorPollingJob` |
| ING-020 | Catalogue import job: rarities, categories, items, variants, slugs | 0 | `job:CatalogueImportJob` |
| ING-021 | Catalogue import job: containers, contents, odds, collections | 0 | `job:CatalogueImportJob-containers` |
| ING-022 | Exchange-rate import job | 0 | `job:ExchangeRateImportJob` |
| ING-023 | Partition maintenance job | 0 | `job:PartitionMaintenanceJob` |
| ING-024 | Hourly rollup job | 0 | `job:HourlyRollupJob` |
| ING-025 | Daily rollup job | 0 | `job:DailyRollupJob`, `contract:IReferencePriceDailyWriter` |
| ING-026 | Data retention job | 0 | `job:DataRetentionJob` |
| ING-027 | Backup supervision job | 0 | `job:BackupSupervisionJob` |
| ING-028 | Launch connector switch-on and pipeline proof | 0 | `milestone:prices-flowing` |
| ING-029 | Cache invalidation event writer | 1 | `contract:ICacheInvalidationEventWriter` |
| ING-030 | Reference price job: price, range, counts | 1 | `job:ReferencePriceJob` |
| ING-031 | Reference price job: change percentages and liquidity score | 1 | `job:ReferencePriceJob-changes` |
| ING-032 | Movers job | 1 | `job:MoversJob` |
| ING-033 | Market capitalisation job | 1 | `job:MarketCapitalisationJob` |
| ING-034 | Container valuation job (case expected value) | 1 | `job:ContainerValuationJob` |
| ING-035 | Index calculation job (intraday) | 1 | `job:IndexCalculationJob`, `contract:IIndexSelectionRule` |
| ING-036 | Index daily close job and rebalance | 1 | `job:IndexDailyCloseJob` |
| ING-037 | Index definition: VEI CS2 100 | 1 | `feature:index-vei-cs2-100` |
| ING-038 | Index definition: VEI CS2 Case Index | 1 | `feature:index-vei-cs2-case-index` |
| ING-039 | Index definition: CS2 listed market capitalisation | 1 | `feature:index-cs2-listed-market-capitalisation` |
| ING-040 | Index-state evaluation job | 1 | `job:IndexStateEvaluationJob` |
| ING-041 | Cohort release: demand score, priority, opening | 1 | `seo:cohort-release` |
| ING-042 | Sitemap assignment job | 1 | `job:SitemapAssignmentJob` |
| ING-043 | IndexNow submission job | 1 | `job:IndexNowSubmissionJob` |
| ING-044 | Cache invalidation job (Cloudflare purge) | 1 | `job:CacheInvalidationJob` |
| ING-045 | Search document refresh job | 1 | `job:SearchDocumentRefreshJob` |
| ING-046 | Content metadata import job | 1 | `job:ContentMetadataImportJob` |
| ING-047 | Backfill and replay tool for rollups and index values | 1 | `job:RollupReplayJob` |
| ING-048 | Data-quality monitor job | 1 | `job:DataQualityMonitorJob` |
| ING-049 | Search Console inspection job | 2 | `job:SearchConsoleInspectionJob` |
| ING-050 | Portfolio valuation job | 2 | `job:PortfolioValuationJob` |

Connector tasks ING-005 to ING-014 can all run at the same time: each owns only its own folder, its own test folder and its own configuration fragment.

## Rules for every task in this file

Every task lists this section under "Read first". The rules are numbered so a task can cite them.

1. **Configuration keys follow `docs/06-architecture.md` section 8.** A source is configured under `Connectors:<ConnectorName>` and `Marketplaces:<ConnectorName>`. The scheme `Ingestion:Sources:<SourceName>` written in `docs/08-data-sources-and-compliance.md` section 1.2 is not used; map its keys as: `BaseUrl` to `BaseAddress`, `PollingInterval` to `PollingIntervalSeconds`, `RequestsPerWindow` and `WindowLength` to `RateLimit:TokensPerPeriod` and `RateLimit:PeriodSeconds`, `TermsReadOn` to `TermsReviewedOnDate`.
2. **Configuration fragments.** A fragment is one JSON file in the project's `Configuration/` folder, named `Ingestion.<Name>.json` or `Worker.<Name>.json`. The project files created by the skeleton copy `Configuration/*.json` to the output folder. If the file is not copied, stop and report; do not edit the project file. Never edit `appsettings.json`. Secrets (`ApiKey`, `ApiSecret`, tokens) are never written into a fragment; they arrive as environment variables such as `Connectors__CsFloat__ApiKey`.
3. **Job shape.** A job lives in `site/src/VirtualEconomyIndex.Worker/Jobs/<JobName>/` and contains: `<JobName>.cs` (implements `IBackgroundJob`; `Name` returns the class name), `<JobName>Options.cs` when the job has settings (bound with `ValidateDataAnnotations().ValidateOnStart()`), `<JobName>ServiceCollectionExtensions.cs` with `public static IServiceCollection Add<JobName>(this IServiceCollection services, IConfiguration configuration)` that calls `services.AddBackgroundJob<<JobName>>()`, and `<JobName>Module.cs` (an `IFeatureModule` that calls the extension method). The fragment `Configuration/Worker.<JobName>.json` holds the section `Jobs:<JobName>` with `Enabled`, exactly one of `IntervalSeconds` or `DailyAtUtc`, `TimeoutSeconds` and `StartupDelaySeconds`. The scheduler (FND) runs each job once after `StartupDelaySeconds` and then on its schedule. If the scheduler in `Scheduling/` behaves differently, stop and report.
4. **Database access.** `VirtualEconomyIndex.Ingestion` never touches the database. Worker jobs use `VirtualEconomyIndexDbContext` for small reads and writes, and raw SQL through `MySqlConnector` (`MySqlConnection` opened from `ConnectionStrings:VirtualEconomyIndex`) for set-based statements and `MySqlBulkCopy`. If `VirtualEconomyIndex.Data/Writers/` already has a writer or connection factory for the same purpose, call it instead and say so in the completion note. No task in this file adds a migration; if a column or table seems to be missing, stop and report.
5. **Time.** Inject `TimeProvider`; never call `DateTime.UtcNow`. Tests use `FakeTimeProvider`. All times are Coordinated Universal Time.
6. **Idempotency.** Running a job twice with the same input leaves the same rows (architecture section 4.1). Every write is an upsert, a replace inside one transaction, or an insert that ignores duplicate keys.
7. **Logging.** Use `ILogger<T>` with message templates. Log the counts the task names. Never log keys, tokens, email addresses or seller data.
8. **Tests.** Unit tests need no database and no network. Integration tests carry `[Trait("Category", "Integration")]` and use `DatabaseFixture` with the sample data set anchored at 2027-01-01 12:00 (architecture section 12, data model section 5). No test calls a real marketplace.
9. **Commands before the pull request.** `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
10. **Calculators.** Formulas live in `VirtualEconomyIndex.Domain` (DAT workstream) and arrive as `calculator:` capabilities. A job calls the calculator; it never re-implements a formula. If the calculator class is missing or its inputs cannot express what the task needs, stop and report.
11. **Thresholds.** Every number in a task is the default value of the configuration key named beside it (TECH-13). No threshold is a constant in code.
12. **Documents.** Tasks do not edit `docs/01` to `docs/09`. A corrected fact goes into the connector's `README.md` and into the completion note `docs/tasks/done/<TASK-ID>.md`, which every task adds.

## Connector procedure

Every connector task (ING-005 to ING-014) follows these steps in this order. The task itself gives the endpoint, headers, limits, mapping, unit pitfalls and the "Verify" items.

- **C1 Verify first.** Open the official documentation and the terms page named in the task. For each "Verify" item, confirm or correct the fact. A corrected path, parameter, field name or unit is expected: use the documented value and record it. **Stop and report without merging a connector** when the documentation shows any of: the endpoint needs a logged-in session or cookie; the terms forbid automated access or public display of prices; the endpoint does not exist and no documented replacement returns a lowest price per item; a fact the task marks as already verified is contradicted. If the documentation host cannot be reached from the agent's environment, write "not verified: no network access" for each item and continue with the values in the task.
- **C2 README.** Create `Connectors/<ConnectorName>/README.md` with: documentation URL, terms URL, date read, one line per "Verify" item with its result, the price unit and the price basis.
- **C3 Fixture.** Record one real response per endpoint into `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/Fixtures/<endpoint-name>-<yyyy-MM-dd>.json`, cut to at most 50 items plus the edge cases the task names. Remove keys, cookies, seller names, Steam identifiers, avatars and trade links. If the host cannot be reached, build the fixture by hand from the documentation's example response, name it `<endpoint-name>-documentation-example.json`, and write "fixture is not a live response" under "Follow-up needed" in the completion note.
- **C4 Configuration fragment.** Create `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.<ConnectorName>.json` with this shape and the values the task gives. `Enabled` is always `false` in the fragment.

```json
{
  "Connectors": { "<ConnectorName>": {
    "Enabled": false, "DisplayEnabled": true, "BaseAddress": "", "PollingIntervalSeconds": 0,
    "RateLimit": { "TokenLimit": 0, "TokensPerPeriod": 0, "PeriodSeconds": 0 },
    "MaximumItemsPerCycle": 2000, "IncludeInReferencePrice": true, "PriceBasis": "BuyerPays",
    "AttributionText": "", "TermsUrl": "", "TermsReviewedOnDate": "" } },
  "Marketplaces": { "<ConnectorName>": {
    "Name": "", "Slug": "", "WebsiteUrl": "", "MarketplaceType": "", "QuoteCurrencyCode": "USD",
    "Fees": { "SellerFeePercent": null, "BuyerFeePercent": null, "WithdrawalFeePercent": null, "MinimumFeeAmount": null, "VerifiedOnDate": "", "SourceUrl": "" },
    "AffiliateUrlTemplate": "", "AffiliateEnabled": false } },
  "Jobs": { "ConnectorPollingJob:<ConnectorName>": { "Enabled": true, "IntervalSeconds": 0, "TimeoutSeconds": 600, "StartupDelaySeconds": 30 } }
}
```

  The key under `Jobs` is the nested section `Jobs:ConnectorPollingJob:<ConnectorName>`; write it as nested objects (`"ConnectorPollingJob": { "<ConnectorName>": { ... } }`). Fee values stay `null` and `VerifiedOnDate` stays empty unless the implementer read the marketplace's own fee page; then fill the values, `SourceUrl` and the date.
- **C5 Classes** in `site/src/VirtualEconomyIndex.Ingestion/Connectors/<ConnectorName>/`: `<ConnectorName>Connector.cs` (implements `IMarketplaceConnector` and `INamedConnector`; takes `IHttpClientFactory`, `IOptionsMonitor<ConnectorOptions>`, `TimeProvider`, `ILogger`; creates its client with `CreateClient(ConnectorName)`), `<ConnectorName>ResponseParser.cs` (static, pure: stream in, observations and a skipped-row count out), one record per response element, `<ConnectorName>ServiceCollectionExtensions.cs` with `Add<ConnectorName>Connector` calling `services.AddMarketplaceConnector<<ConnectorName>Connector>(configuration)`, and `<ConnectorName>ConnectorModule.cs`.
- **C6 Rules.** No database access. No `Thread.Sleep`. No currency conversion. `ObservedAtUtc` is the time the response was received, from `TimeProvider`. Parse numbers with the invariant culture. Read large arrays as a stream (`JsonSerializer.DeserializeAsyncEnumerable`). A malformed row is skipped and counted, never thrown. Emit at most one observation per market hash name: when a source returns several rows for one name, keep the lowest non-null price and sum the quantities. Discard every personal field before the record leaves the parser.
- **C7 Tests** in `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/`, class `<ConnectorName>ConnectorTests`, using `ConnectorTestHarness` (ING-004): normal response; empty response; malformed row (skipped and counted); HTTP 429 (exactly one request is sent and `ConnectorPausedException` is thrown); a row in a currency other than dollars (the `CurrencyCode` is passed through unchanged and the price is not converted); one test that pins the price unit with a named item and its expected dollar price; one test that loads the fragment and asserts `Enabled` is false and every key of C4 is present.
- **C8 Completion note.** List every "Verify" item with its result under "Verified facts".

## Tasks

### ING-001 Package references for ingestion and worker

- Phase: 0
- Size: S
- Model: fast
- Provides: none
- Depends on: milestone:skeleton
- Locks: packages
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Ingestion/VirtualEconomyIndex.Ingestion.csproj`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/VirtualEconomyIndex.Ingestion.Tests.csproj`, `site/tests/VirtualEconomyIndex.Worker.Tests/VirtualEconomyIndex.Worker.Tests.csproj`
- Read first: `docs/01-decisions.md` TECH-4, TECH-8, REPO-5; `docs/06-architecture.md` sections 2.1 and 5.1; this file, "Rules for every task in this file"

**Goal.** Every package the ING tasks need is declared once, so no later ING task needs the `packages` lock and connector tasks can run in parallel.

**Steps.**
1. In `site/Directory.Packages.props` add a `PackageVersion` entry, with the newest stable version that targets `net10.0`, for each of these that is not already present: `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting`, `NSec.Cryptography` (Ed25519 signing for DMarket), `Microsoft.Extensions.TimeProvider.Testing`.
2. In `VirtualEconomyIndex.Ingestion.csproj` add `PackageReference` items (no version) for `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting` and `NSec.Cryptography`.
3. In both test project files add `PackageReference` for `Microsoft.Extensions.TimeProvider.Testing` when absent.
4. In the Ingestion test project file add, when absent, an item that copies `Connectors/**/Fixtures/**`, `Catalogue/**/Fixtures/**` and `ExchangeRates/Fixtures/**` to the output folder (`<None Update="..." CopyToOutputDirectory="PreserveNewest" />`).
5. Do not change any existing version.

**Acceptance.**
- [ ] `dotnet restore site/VirtualEconomyIndex.slnx` succeeds with no version conflict warning.
- [ ] The four packages appear exactly once each in `site/Directory.Packages.props`.
- [ ] Rule 9 commands pass.

**Out of scope.** Any code. Packages for other workstreams.

### ING-002 Connector contract types and options

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:IMarketplaceConnector, contract:MarketplaceObservation
- Depends on: ING-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Shared/Contract/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Contract/`
- Read first: `docs/06-architecture.md` sections 5.1 and 8; `docs/08-data-sources-and-compliance.md` sections 1.2 and 2.0; this file, "Rules for every task in this file"

**Goal.** The interface every connector implements, the normalised observation record and the options class bound from `Connectors:<ConnectorName>` exist, so connector and pipeline tasks can start.

**Steps.**
1. In `Shared/Contract/` (namespace `VirtualEconomyIndex.Ingestion.Shared`) create one file per type, copied exactly from architecture section 5.1: `IMarketplaceConnector.cs`, `ConnectorCapabilities.cs`, `ConnectorFetchContext.cs`, `MarketplaceObservation.cs`.
2. Create `INamedConnector.cs`: `public interface INamedConnector { static abstract string StaticConnectorName { get; } }`. Every connector implements it and returns the same value from `ConnectorName`.
3. Create `PriceBasis.cs`: enumeration with `BuyerPays` and `BeforeBuyerFee` (data sources section 2.0).
4. Create `ConnectorOptions.cs` with properties `Enabled` (bool, default false), `DisplayEnabled` (bool, default true), `BaseAddress` (string, `[Required]`, `[Url]`), `PollingIntervalSeconds` (int, `[Range(1, 604800)]`), `RateLimit` (`ConnectorRateLimitOptions`), `MaximumItemsPerCycle` (int, default 2000), `IncludeInReferencePrice` (bool, default true), `PriceBasis` (default `BuyerPays`), `AttributionText`, `TermsUrl`, `TermsReviewedOnDate` (strings), `ApiKey` and `ApiSecret` (nullable strings), `Backoff` (`ConnectorBackoffOptions`).
5. Create `ConnectorRateLimitOptions.cs`: `TokenLimit`, `TokensPerPeriod`, `PeriodSeconds`, all int with `[Range(1, int.MaxValue)]`.
6. Create `ConnectorBackoffOptions.cs`: `InitialPauseSeconds` (default 900), `MaximumPauseSeconds` (default 21600) (data sources section 1.2 rule 3).
7. Create `ConnectorPausedException.cs`: `public sealed class ConnectorPausedException(string connectorName, DateTime resumeAtUtc, int? statusCode) : Exception` with the three values as properties.
8. Create `MarketplaceObservationValidator.cs`: static method `bool IsValid(MarketplaceObservation observation, out string reason)`. Invalid when: `MarketHashName` is empty or longer than 255 characters; `CurrencyCode` is not 3 to 10 upper-case letters; `LowestPrice`, `MedianPrice` or `HighestBuyOrderPrice` is negative or above 10,000,000; `Quantity` or `SalesCountLast24Hours` is negative; `ObservedAtUtc.Kind` is not `Utc`.
9. Tests `ConnectorOptionsTests` (binding from an in-memory configuration with every key; defaults; validation failure on an empty `BaseAddress`) and `MarketplaceObservationValidatorTests` (one test per rule).

**Acceptance.**
- [ ] The four records and the interface match architecture section 5.1 member for member.
- [ ] `ConnectorOptions` binds every `Connectors:<Name>:*` key of architecture section 8.
- [ ] No file in `Shared/Contract/` references Entity Framework Core or `MySqlConnector`.
- [ ] Rule 9 commands pass.

**Out of scope.** The HTTP client registration (ING-003). The "variant qualifier" and "source time" fields of data sources section 2.0 are not added: the record of architecture section 5.1 is the contract, and finish phases are not separate variants at launch (data model section 2.1).

### ING-003 Connector HTTP pipeline: User-Agent, rate limiter, resilience, pause

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:AddMarketplaceConnector
- Depends on: ING-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Shared/Http/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Shared.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Http/`
- Read first: `docs/06-architecture.md` sections 5.1 and 8; `docs/08-data-sources-and-compliance.md` section 1.2; `docs/01-decisions.md` TECH-4, DATA-4; this file, "Rules for every task in this file"

**Goal.** One registration method gives every connector a named `HttpClient` with the descriptive User-Agent, a per-source token bucket, bounded retries and a pause on HTTP 429 or 403, all from configuration.

**Steps.**
1. Create `Configuration/Ingestion.Shared.json`: `{ "Ingestion": { "UserAgent": "VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/; data@virtualeconomyindex.com)" } }`.
2. Create `Shared/Http/IngestionOptions.cs` with `UserAgent` (`[Required]`), bound from section `Ingestion`.
3. Create `Shared/Http/MarketplaceConnectorServiceCollectionExtensions.cs` with `public static IServiceCollection AddMarketplaceConnector<TConnector>(this IServiceCollection services, IConfiguration configuration) where TConnector : class, IMarketplaceConnector, INamedConnector`. It: binds named options `ConnectorOptions` (name = `TConnector.StaticConnectorName`) from `Connectors:<name>` with validation on start; registers `TConnector` as a singleton and as `IMarketplaceConnector`; registers `TimeProvider.System` with `TryAddSingleton`; adds the named `HttpClient` (name = connector name) with `BaseAddress` from options, header `User-Agent` from `Ingestion:UserAgent`, a primary `SocketsHttpHandler` with `AutomaticDecompression = DecompressionMethods.All` (this sends `Accept-Encoding: gzip, deflate, br`), and the handlers of steps 4 to 6 in the order pause, resilience, rate limit (outermost first).
4. `Shared/Http/RateLimitingHandler.cs`: a `DelegatingHandler` holding one `TokenBucketRateLimiter` per connector built from `RateLimit:TokenLimit`, `TokensPerPeriod`, `PeriodSeconds` (`QueueLimit` 1000, `AutoReplenishment` true). It awaits `AcquireAsync(1)` before every attempt, so retries also consume tokens.
5. Resilience handler (`AddResilienceHandler`): at most 3 retries with exponential backoff and jitter starting at 2 seconds, `Retry-After` honoured, attempt timeout 30 seconds, total timeout 120 seconds, circuit breaker opening for 300 seconds at 50 percent failures over 60 seconds with at least 5 calls. Retry only on HTTP 408, 500, 502, 503, 504 and on `HttpRequestException`. Never retry 429 or 403.
6. `Shared/Http/ConnectorPauseHandler.cs` and `ConnectorPauseRegistry.cs` (singleton, in memory): when a response is 429 or 403, set the connector's pause until now plus `Retry-After`, or plus `Backoff:InitialPauseSeconds` when the header is absent; double the pause on each consecutive 429 or 403, capped at `Backoff:MaximumPauseSeconds`; reset the doubling after a successful response. Throw `ConnectorPausedException`. While a pause is active the handler throws the same exception without sending a request.
7. Tests with a stub inner handler and `FakeTimeProvider`: `UserAgentIsSentOnEveryRequest`; `BrotliResponseIsDecompressed`; `RateLimiterDelaysTheSecondRequest`; `ServerErrorIsRetriedAtMostThreeTimes`; `TooManyRequestsIsNotRetriedAndPauses`; `PauseHonoursRetryAfter`; `PauseDoublesUpToTheMaximum`; `RequestDuringPauseSendsNothing`; `SuccessResetsThePause`.

**Acceptance.**
- [ ] A connector registered with `AddMarketplaceConnector` sends the configured User-Agent (test).
- [ ] After a 429 the stub handler has received exactly one request (test).
- [ ] No value among the limits, delays or the User-Agent is a literal outside the options classes and the fragment.
- [ ] Rule 9 commands pass.

**Out of scope.** Persisting the pause across a worker restart (accepted: one extra request after a restart). Proxies and address rotation are forbidden (data sources section 1.2 rule 2).

### ING-004 Recorded-response handler and connector test harness

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:RecordedResponseHandler
- Depends on: ING-003
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Shared/Testing/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Testing/`
- Read first: `docs/06-architecture.md` sections 5.3 and 12; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** Connector tests replay recorded files instead of using the network, through one small harness every connector task uses the same way.

**Steps.**
1. `Shared/Testing/RecordedResponseHandler.cs`: an `HttpMessageHandler` with `Map(HttpMethod method, string pathAndQueryPrefix, string fixtureFilePath, HttpStatusCode statusCode = OK, string contentType = "application/json")`, `MapStatus(HttpMethod method, string pathAndQueryPrefix, HttpStatusCode statusCode, TimeSpan? retryAfter = null)`, and the property `IReadOnlyList<HttpRequestMessage> ReceivedRequests`. The longest matching prefix wins. An unmapped request throws `InvalidOperationException` naming the URL, so a test can never reach the network.
2. In the test project, `Shared/Testing/ConnectorTestHarness.cs`: `static ConnectorTestHarness<TConnector> Create<TConnector>(Action<IServiceCollection, IConfiguration> register, IDictionary<string, string?> configurationOverrides)`. It builds a service collection from the connector's own fragment file (read from the output folder `Configuration/`) plus overrides, replaces the primary handler of the named client with a `RecordedResponseHandler`, sets every rate limit to 1,000 tokens per second, and registers a `FakeTimeProvider` fixed at 2027-01-01 12:00:00. It exposes `Connector`, `Handler`, `TimeProvider`, and `Task<List<MarketplaceObservation>> FetchAllAsync(ConnectorFetchContext? context = null)` with a default context of game slug `cs2` and source game key `730`.
3. `Shared/Testing/FixturePath.cs` in the test project: `static string For(string connectorName, string fileName)` returning the path under the output folder.
4. Tests `RecordedResponseHandlerTests`: mapped file is returned; longest prefix wins; unmapped request throws; `MapStatus` returns the status and the `Retry-After` header.

**Acceptance.**
- [ ] `ConnectorTestHarness` compiles against a dummy connector defined inside the test file and returns the observations of a three-row fixture.
- [ ] An unmapped URL fails the test with the URL in the message.
- [ ] Rule 9 commands pass.

**Out of scope.** Any real connector.

### ING-005 ByMykel catalogue source client

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:ByMykelCatalogue
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Catalogue/CounterStrike2/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.ByMykelCatalogue.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Catalogue/CounterStrike2/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2 and 2.1; `docs/06-architecture.md` section 5.4 (last paragraph); `docs/07-data-model.md` sections 2.1 and 5; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** A client downloads the Counter-Strike 2 catalogue files, validates them, keeps the last good copy on disk and returns one typed snapshot, so `CatalogueImportJob` never depends on GitHub being reachable.

**Source facts.** Endpoint `GET https://raw.githubusercontent.com/ByMykel/CSGO-API/<GitReference>/public/api/en/<file>`. No authentication; our User-Agent. No published limit. Files used: `skins.json` (one record per skin: the canonical item), `skins_not_grouped.json` (one record per variant with `market_hash_name`; null on some records, which stay catalogue-only), `crates.json`, `collections.json`, `stickers.json`, `agents.json`, `keychains.json`, `keys.json`, `patches.json`, `music_kits.json`, `graffiti.json`. Risk class 3.

**Verify.** (a) the file paths and the branch name `main`; (b) the exact field names in each file (identifier, name, rarity, weapon, category, wear range `min_float` and `max_float`, `stattrak`, `souvenir`, `image`, `market_hash_name`, crate `contains` and `contains_rare`, collection membership); (c) the licence text in the repository's `LICENSE` file; (d) whether `image` is a full URL or an icon hash.

**Steps.**
1. Follow C1 to C3 of the connector procedure. Fixtures: 50-record cuts of `skins.json`, `skins_not_grouped.json`, `crates.json`, `collections.json`, and 10 records of each other file, chosen so that every variant in the `skins_not_grouped.json` cut belongs to a skin in the `skins.json` cut and at least one crate lists skins in the cut.
2. Fragment `Ingestion.ByMykelCatalogue.json`: `Connectors:ByMykelCatalogue` with `Enabled: false`, `BaseAddress: "https://raw.githubusercontent.com/ByMykel/CSGO-API/"`, `GitReference: "main"`, `PinnedCommit: "<the commit hash the fixtures were taken from>"`, `PollingIntervalSeconds: 86400`, `RateLimit` 1 token, 1 per 2 seconds, `LastGoodCopyDirectory: "/app/catalogue-data/cs2"`, `MaximumShrinkPercent: 2`, `AttributionText: "Catalogue data: ByMykel CSGO-API (MIT licence). Item names and images are property of Valve Corporation."`, `TermsUrl`, `TermsReviewedOnDate`. No `Marketplaces` section and no `Jobs` section (the job fragment belongs to ING-020).
3. `ByMykelCatalogueOptions.cs` (extends the keys above), `ByMykelCatalogueClient.cs` implementing `ICounterStrike2CatalogueSource` with `Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken)`; register it through `ByMykelCatalogueServiceCollectionExtensions.AddByMykelCatalogue` and `ByMykelCatalogueModule`. Use a named `HttpClient` built with the same handlers as `AddMarketplaceConnector` (call the internal helper of ING-003 if it is accessible; otherwise configure the client with the same User-Agent, rate limiter and resilience handler).
4. Records in the same folder, one per file: `CatalogueSkin`, `CatalogueVariant`, `CatalogueContainer` (with content source keys and a flag for rare special items), `CatalogueCollection`, `CatalogueSimpleItem` (stickers, agents, charms, keys, patches, music kits, graffiti, with an `ItemClassKey` from the list in data model section 2.1), and `CounterStrike2CatalogueSnapshot` holding the lists, `ContentHash` (SHA-256 over all file bytes in file-name order) and `RetrievedAtUtc`.
5. Behaviour: when `Enabled` is false return the last good copy from disk (or throw `CatalogueUnavailableException` when none exists). Otherwise download each file, parse, validate (every skin has a source key and a name; every variant references a known skin; no duplicate `market_hash_name`). If validation fails or any download fails, log an error and return the last good copy. After a valid download, write the raw files atomically (temporary file, then move) to `LastGoodCopyDirectory`.
6. Create `ContainerRarityOdds.json` in the same folder (copied to output) with the tier probabilities of product specification section 4.1 as `{ "version": 1, "sourceUrl": "", "verifiedOnDate": "", "odds": { "MilSpec": 0.7992, "Restricted": 0.1598, "Classified": 0.0320, "Covert": 0.0064, "RareSpecial": 0.0026 }, "statTrakProbability": 0.10 }` and `ContainerRarityOddsFile.cs` that loads it. Fill `sourceUrl` and `verifiedOnDate` only if the published odds were read on an official page.
7. Tests `ByMykelCatalogueClientTests`: parses the fixtures; a variant with null `market_hash_name` is kept with a null name; download failure returns the last good copy; malformed file returns the last good copy and does not overwrite it; disabled returns the copy without a request; the content hash is stable for equal input.

**Acceptance.**
- [ ] `GetSnapshotAsync` returns skins, variants, containers with contents and collections from the fixtures.
- [ ] No request is sent when `Connectors:ByMykelCatalogue:Enabled` is false (test).
- [ ] The last good copy is never replaced by an invalid download (test).
- [ ] `README.md` records the "Verify" results and the licence check.
- [ ] Rule 9 commands pass.

**Out of scope.** Writing to the database (ING-020, ING-021). Item images are hot-linked, never downloaded (data sources section 2.2). Other languages. A parser of the game files.

### ING-006 Skinport connector

- Phase: 0
- Size: M
- Model: fast
- Provides: connector:Skinport
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/Skinport/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Skinport.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Skinport/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.3; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** Skinport's bulk item list becomes one observation per market hash name every 5 minutes.

**Source facts.** Endpoint `GET https://api.skinport.com/v1/items?app_id=730&currency=USD&tradable=false` (verified 2026-12-16 at https://docs.skinport.com/items). No authentication. `Accept-Encoding: br` is mandatory (HTTP 406 without it); the shared handler already decompresses Brotli. Documented limit: 8 requests per 5 minutes, responses cached 5 minutes. Our interval: 300 seconds. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false)`.

**Field mapping.** JSON array. `market_hash_name` to `MarketHashName`; `min_price` to `LowestPrice` (null when `quantity` is 0); `quantity` to `Quantity`; `currency` to `CurrencyCode`; `median_price` to `MedianPrice`; `item_page` to `ListingUrl`; `HighestBuyOrderPrice`, `SalesCountLast24Hours`, `ExternalItemIdentifier`, `NextResumeCursor` null. `version` (Doppler phase) is not a variant: rows that share a `market_hash_name` are merged by rule C6. `suggested_price`, `max_price`, `mean_price`, `updated_at` are not emitted.

**Unit pitfalls.** Prices are decimal major units (dollars) in the requested currency; never divide. `min_price` may be null. Price basis `BuyerPays`.

**Verify.** (a) Skinport adds no buyer fee on top of `min_price`; (b) the site terms of use contain no bar on display; (c) `updated_at` unit (seconds), for the README only; (d) the request without `tradable=false` versus with it returns the same item set.

**Steps.**
1. Follow C1 to C3. Fixture `items-<date>.json`: 50 items including one with `quantity` 0 and null `min_price`, and two rows sharing one `market_hash_name` with different `version`.
2. C4 fragment values: `BaseAddress: "https://api.skinport.com/"`, `PollingIntervalSeconds: 300`, `RateLimit` `TokenLimit: 1`, `TokensPerPeriod: 1`, `PeriodSeconds: 150` (2 requests per 5 minutes at most), `PriceBasis: "BuyerPays"`, `AttributionText: "Prices from Skinport"`, `TermsUrl: "https://docs.skinport.com/items"`; `Marketplaces:Skinport` `Name: "Skinport"`, `Slug: "skinport"`, `WebsiteUrl: "https://skinport.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:Skinport:IntervalSeconds: 300`.
3. C5 classes: `SkinportConnector`, `SkinportResponseParser`, `SkinportItem`, `SkinportServiceCollectionExtensions`, `SkinportConnectorModule`. The connector sends the one request above with `SourceGameKey` as `app_id`.
4. C7 tests, plus `RowsWithTheSameNameAreMergedToTheLowestPrice` and `ZeroQuantityGivesNullPrice`.

**Acceptance.**
- [ ] The fixture yields one observation per distinct `market_hash_name`.
- [ ] The unit test pins one named item to its dollar price from the fixture.
- [ ] The request path and query in `ReceivedRequests` equal the endpoint above.
- [ ] `README.md` and the completion note list the four "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The `/v1/sales/history` endpoint (path and shape unverified; propose a follow-up task in the completion note). Fees in pages (TLS, WEB).

### ING-007 White.market connector

- Phase: 0
- Size: M
- Model: fast
- Provides: connector:WhiteMarket
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/WhiteMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.WhiteMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/WhiteMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.9; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** White.market's public price export becomes one observation per market hash name every 15 minutes.

**Source facts.** Endpoint `GET https://api.white.market/export/v1/prices/730.json` (endpoint and field names verified 2026-12-16 at https://api.white.market/docs_partner/rest/prices.html). No authentication. No stated limit. Our interval: 900 seconds. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false)`.

**Field mapping.** Per item: `market_hash_name` to `MarketHashName`; `price` to `LowestPrice`; `market_product_count` to `Quantity`; `market_product_link` to `ListingUrl`; `CurrencyCode` is `USD`; other fields null.

**Unit pitfalls.** The documentation says "price value in USD" but not whether `price` is a JSON string or number, nor states major units. Accept both a string and a number in the parser; settle major units from the fixture by comparing one well-known item with the public site.

**Verify.** (a) `price` type and unit; (b) the top-level shape (array or object with a list); (c) update frequency, if stated; (d) no display prohibition in the partner documentation or site terms.

**Steps.**
1. Follow C1 to C3. Fixture `prices-730-<date>.json`, 50 items, including a name with a non-ASCII character (for example `★` or `龍王`).
2. C4 values: `BaseAddress: "https://api.white.market/"`, `PollingIntervalSeconds: 900`, `RateLimit` 1, 1, 300, `AttributionText: "Prices from White.market"`, `TermsUrl: "https://api.white.market/docs_partner/rest/prices.html"`; `Marketplaces:WhiteMarket` `Name: "White.market"`, `Slug: "white-market"`, `WebsiteUrl: "https://white.market/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:WhiteMarket:IntervalSeconds: 900`.
3. C5 classes: `WhiteMarketConnector`, `WhiteMarketResponseParser`, `WhiteMarketPriceRow`, `WhiteMarketServiceCollectionExtensions`, `WhiteMarketConnectorModule`. The path uses `SourceGameKey` (`export/v1/prices/{SourceGameKey}.json`).
4. C7 tests, plus `PriceAsStringAndAsNumberBothParse` and `NonAsciiNameIsKeptExactly`.

**Acceptance.**
- [ ] The fixture yields observations with dollar prices pinned by a unit test.
- [ ] `README.md` and the completion note list the four "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The JSON Lines variant. Affiliate links (MON).

### ING-008 Waxpeer connector

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:Waxpeer
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/Waxpeer/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Waxpeer.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Waxpeer/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.6; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** Waxpeer's bulk price list becomes one observation per market hash name every 10 minutes, with the price unit settled and pinned by a test.

**Source facts (mostly unverified).** Endpoint `GET https://api.waxpeer.com/v1/prices`, believed to take `?game=csgo`. Only the endpoint's existence was verified (2026-12-16, https://docs.waxpeer.com/). Authentication believed optional. No documented limit. Our interval: 600 seconds. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false)`.

**Field mapping (believed).** `{ "success": true, "count": n, "items": [ { "name", "min", "max", "avg", "count", "steam_price" } ] }`. `name` to `MarketHashName`; `min` to `LowestPrice`; `count` to `Quantity`; `CurrencyCode` `USD`; other fields null. **Never read or store `steam_price`** (it is Waxpeer's copy of Steam data).

**Unit pitfalls.** Conflict to resolve: earlier knowledge says integers in thousandths of a dollar (1000 = 1 dollar); the documentation front page shows `min_price: 12.40` in dollars. Settle from the fixture by comparing one well-known item with the public site. The divisor is the configuration key `Connectors:Waxpeer:PriceDivisor` (1000 or 1).

**Verify.** First step, before any code: (a) path and the `game` parameter; (b) whether a key is required; (c) every field name; (d) the price unit; (e) a published rate limit; (f) no display prohibition in the terms. If the endpoint needs an account key, set `Depends on` aside, stop and report: no `owner:` action exists for a Waxpeer key.

**Steps.**
1. Follow C1 to C3. Fixture `prices-<date>.json`, 50 items, with `steam_price` values replaced by 0, including one item with `count` 0.
2. C4 values: `BaseAddress: "https://api.waxpeer.com/"`, `PollingIntervalSeconds: 600`, `RateLimit` 1, 1, 300, `PriceDivisor: <settled value>`, `AttributionText: "Prices from Waxpeer"`, `TermsUrl: "https://docs.waxpeer.com/"`; `Marketplaces:Waxpeer` `Name: "Waxpeer"`, `Slug: "waxpeer"`, `WebsiteUrl: "https://waxpeer.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:Waxpeer:IntervalSeconds: 600`.
3. C5 classes: `WaxpeerConnector`, `WaxpeerOptions` (adds `PriceDivisor`, `[Range(1, 100000)]`, bound from the same section), `WaxpeerResponseParser`, `WaxpeerPriceRow`, `WaxpeerServiceCollectionExtensions`, `WaxpeerConnectorModule`. A response with `success` false yields nothing and throws `HttpRequestException` so the poll counts as failed.
4. C7 tests, plus `SteamPriceIsNeverRead` (the row record has no such property), `SuccessFalseFailsThePoll`, `ZeroCountGivesNullPrice`.

**Acceptance.**
- [ ] A unit test pins one named item to its dollar price using the settled divisor.
- [ ] No type in the folder has a member for `steam_price`.
- [ ] `README.md` and the completion note list the six "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Bids and history. Any authenticated endpoint.

### ING-009 BitSkins connector

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:BitSkins
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/BitSkins/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.BitSkins.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/BitSkins/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.7; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; `docs/01-decisions.md` DATA-4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** BitSkins' bulk "in sell" summary becomes one observation per market hash name every 10 minutes, if and only if the endpoint is officially documented and public.

**Source facts (all unverified).** Endpoint believed `GET https://api.bitskins.com/market/insell/730`. Authentication believed none. No limit found. Our interval: 600 seconds. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false)`.

**Field mapping (believed).** `{ "list": [ { "skin_id", "name", "price_min", "price_max", "price_avg", "quantity" } ] }`. `name` to `MarketHashName`; `skin_id` to `ExternalItemIdentifier` (as a string); `price_min` to `LowestPrice`; `quantity` to `Quantity`; `CurrencyCode` `USD`; other fields null.

**Unit pitfalls.** Prices are believed to be integers in thousandths of a dollar (1000 = 1 dollar). Settle from the fixture; the divisor is `Connectors:BitSkins:PriceDivisor`.

**Verify.** First step, before any code: read the official documentation at `https://bitskins.com/docs/api`. (a) the endpoint is documented there and needs no session; (b) path and method; (c) field names; (d) price unit; (e) rate limit; (f) terms. **If the endpoint is undocumented or needs a logged-in session, the connector is not built (DATA-4): add only `Connectors/BitSkins/README.md` explaining what was found, write the completion note with "Deviations: connector not built", and stop.**

**Steps.**
1. Follow C1 to C3. Fixture `insell-730-<date>.json`, 50 items.
2. C4 values: `BaseAddress: "https://api.bitskins.com/"`, `PollingIntervalSeconds: 600`, `RateLimit` 1, 1, 300, `PriceDivisor: <settled value>`, `AttributionText: "Prices from BitSkins"`, `TermsUrl: "https://bitskins.com/docs/api"`; `Marketplaces:BitSkins` `Name: "BitSkins"`, `Slug: "bitskins"`, `WebsiteUrl: "https://bitskins.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:BitSkins:IntervalSeconds: 600`.
3. C5 classes: `BitSkinsConnector`, `BitSkinsOptions` (adds `PriceDivisor`), `BitSkinsResponseParser`, `BitSkinsSummaryRow`, `BitSkinsServiceCollectionExtensions`, `BitSkinsConnectorModule`.
4. C7 tests, plus `ExternalItemIdentifierIsTheSkinIdentifier`.

**Acceptance.**
- [ ] Either the connector exists with a unit test pinning one item's dollar price, or only the README exists and the completion note says "connector not built" with the reason.
- [ ] `README.md` and the completion note list the six "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Any endpoint that needs the `x-apikey` header.

### ING-010 Market.CSGO connector

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:MarketCsgo
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/MarketCsgo/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.MarketCsgo.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/MarketCsgo/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.8; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** Market.CSGO's bulk price file becomes one observation per market hash name every 10 minutes. The marketplace is archived and displayed without any affiliate link until the owner has checked sanctions exposure.

**Source facts (all unverified).** Endpoint believed `GET https://market.csgo.com/api/v2/prices/USD.json`; second file `GET https://market.csgo.com/api/v2/prices/class_instance/USD.json` (not used in this task). Authentication believed none. Limit believed about 5 requests per second with a key. Our interval: 600 seconds. Risk class 2 with a sanctions note. `ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false)`.

**Field mapping (believed).** `{ "success": true, "time": <unix>, "currency": "USD", "items": [ { "market_hash_name", "volume", "price" } ] }`. `market_hash_name` to `MarketHashName`; `price` to `LowestPrice`; `volume` to `Quantity`; top-level `currency` to `CurrencyCode`; other fields null.

**Unit pitfalls.** `price` is believed to be a decimal string in major units; parse with the invariant culture and accept a number too. `volume` may be a string. Whether `volume` means listed units or units sold is unverified: if the documentation says it is sales, map it to `SalesCountLast24Hours` only when the period is 24 hours, otherwise leave both `Quantity` and `SalesCountLast24Hours` null.

**Verify.** First step, before any code (the documentation page needs JavaScript; terms are at `https://market.csgo.com/en/static/terms`): (a) path; (b) no key needed; (c) field names and types; (d) meaning of `volume`; (e) price unit; (f) rate limit; (g) no display prohibition.

**Steps.**
1. Follow C1 to C3. Fixture `prices-usd-<date>.json`, 50 items.
2. C4 values: `BaseAddress: "https://market.csgo.com/"`, `PollingIntervalSeconds: 600`, `RateLimit` 1, 1, 300, `AttributionText: "Prices from Market.CSGO"`, `TermsUrl: "https://market.csgo.com/en/static/terms"`; `Marketplaces:MarketCsgo` `Name: "Market.CSGO"`, `Slug: "market-csgo"`, `WebsiteUrl: "https://market.csgo.com/"`, `MarketplaceType: "PeerToPeer"`, `AffiliateEnabled: false`, `AffiliateUrlTemplate: ""`; `Jobs:ConnectorPollingJob:MarketCsgo:IntervalSeconds: 600`.
3. C5 classes: `MarketCsgoConnector`, `MarketCsgoResponseParser`, `MarketCsgoPriceRow`, `MarketCsgoServiceCollectionExtensions`, `MarketCsgoConnectorModule`. `success` false fails the poll with `HttpRequestException`.
4. C7 tests, plus `PriceStringWithDecimalPointParsesUnderAnyCulture` (run the parser with the current culture set to `da-DK`) and `AffiliateIsDisabledInTheFragment`.

**Acceptance.**
- [ ] A unit test pins one named item to its dollar price.
- [ ] The fragment has `AffiliateEnabled: false`, and the README states: "No affiliate agreement or payment until the owner has checked European Union sanctions exposure (data sources section 2.8)."
- [ ] `README.md` and the completion note list the seven "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The `class_instance` file and buy orders (follow-up task if the first file lacks bids). Rouble prices: only the dollar file is read.

### ING-011 European Central Bank exchange-rate client

- Phase: 0
- Size: S
- Model: fast
- Provides: connector:EuropeanCentralBank
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/ExchangeRates/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.EuropeanCentralBank.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/ExchangeRates/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2 and 2.11; `docs/06-architecture.md` section 5.4; `docs/01-decisions.md` DATA-7; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** A client returns the European Central Bank daily euro reference rates as typed records, for the job that fills `exchange_rates`.

**Source facts.** `GET https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` (latest) and `eurofxref-hist-90d.xml` (last 90 days) in the same folder (verified 2026-12-16). No authentication, no limit. Published around 16:00 Central European Time on working days. Risk class 1.

**Field mapping.** XML: `<Cube time="yyyy-MM-dd">` contains `<Cube currency="USD" rate="1.0000"/>`. Each rate is units of that currency per one euro. The euro itself is not in the file: the client adds `EUR` with rate 1 for every date.

**Unit pitfalls.** Rates are per euro, not per dollar; this client does not convert (the job does). No rate on weekends and holidays. The rouble is absent. Parse `rate` with the invariant culture.

**Verify.** (a) both URLs answer with the shape above; (b) the reuse wording on the bank's "Disclaimer & Copyright" page allows use with the source named.

**Steps.**
1. Follow C1 to C3 (the fixtures are XML: `eurofxref-daily-<date>.xml` complete, and `eurofxref-hist-90d-<date>.xml` cut to 5 dates).
2. Fragment `Ingestion.EuropeanCentralBank.json`: `Connectors:EuropeanCentralBank` with `Enabled: false`, `BaseAddress: "https://www.ecb.europa.eu/stats/eurofxref/"`, `PollingIntervalSeconds: 3600`, `RateLimit` 1, 1, 60, `AttributionText: "Exchange rates: European Central Bank euro foreign exchange reference rates."`, `TermsUrl`, `TermsReviewedOnDate`. No `Marketplaces` and no `Jobs` section.
3. Classes: `IExchangeRateSource` with `Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken)` and `GetLast90DaysAsync(CancellationToken)`; `EuroReferenceRate(DateOnly RateDate, string CurrencyCode, decimal UnitsPerEuro)`; `EuropeanCentralBankClient`; `EuropeanCentralBankResponseParser` (static, uses `XmlReader`, DTD processing prohibited); `EuropeanCentralBankServiceCollectionExtensions.AddEuropeanCentralBank`; `EuropeanCentralBankModule`. Use a named client with the shared handlers as in ING-005 step 3.
4. Tests: daily file parses to about 30 currencies plus `EUR`; 90-day file parses 5 dates; malformed rate row is skipped and counted; HTTP 429 pauses; an XML document with a DTD is rejected.

**Acceptance.**
- [ ] The parser returns `USD` with the rate in the fixture and `EUR` with rate 1.
- [ ] `README.md` and the completion note list the two "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Writing `exchange_rates` and dividing by the dollar rate (ING-022). The full-history file.

### ING-012 DMarket connector

- Phase: 1
- Size: L
- Model: senior
- Provides: connector:DMarket
- Depends on: ING-003, ING-004, owner:dmarket-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/DMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.DMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/DMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.5; `docs/06-architecture.md` sections 5.1, 5.3, 5.4 and 9.5; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** DMarket's best ask and best bid per title arrive through signed requests, one full pass every 30 minutes.

**Source facts.** Base `https://api.dmarket.com` (verified 2026-12-16 at https://docs.dmarket.com/v1/swagger.html). Best prices: `/marketplace-api/v1/market-depth` is announced as the replacement of `/price-aggregator/v1/aggregated-prices`; method, parameters, batch size and response fields are unverified. Game identifier `a8db` for Counter-Strike 2 is unverified. Limit: not published. Our limiter: 1 request per second; one full pass every 1800 seconds. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true)` if the endpoint takes a list of titles; if the Swagger file shows the endpoint pages through all titles without a list, use `(true, false)` and record it.

**Headers (verified).** `X-Api-Key`: public key, lowercase hexadecimal. `X-Sign-Date`: Unix seconds, at most 2 minutes old. `X-Request-Sign`: the text `dmar ed25519 ` followed by the hexadecimal Ed25519 signature of the string method + path with query + body + timestamp. Secrets: `Connectors__DMarket__ApiKey` (public key) and `Connectors__DMarket__ApiSecret` (secret key); never in the fragment, fixtures or logs.

**Field mapping (expected; take names from the fixture).** title to `MarketHashName`; best offer price to `LowestPrice`; offer count to `Quantity`; best order price to `HighestBuyOrderPrice`; `CurrencyCode` `USD`.

**Unit pitfalls.** DMarket returns prices as strings, in cents on some endpoints and in dollars on others. Decide for this endpoint from the fixture by comparing one item with the public site; store the divisor in `Connectors:DMarket:PriceDivisor` and pin it with a unit test. The server clock must be synchronised or signatures fail.

**Verify.** First step, before any code, in the official Swagger file: (a) the market-depth path, method, parameters and batch size; (b) response field names; (c) game identifier `a8db`; (d) price unit; (e) rate-limit numbers in the linked help article; (f) whether scoped (read-only) keys exist; (g) whether the buyer pays a fee on top (price basis); (h) terms on display. If the endpoint only works with a key that also permits trading and no read-only scope exists, continue but write that in the completion note for the owner.

**Steps.**
1. Follow C1 to C3. Fixture `market-depth-<date>.json`. If no key is available to the agent, build the fixture from the Swagger example (C3) and say so.
2. C4 values: `BaseAddress: "https://api.dmarket.com/"`, `PollingIntervalSeconds: 1800`, `RateLimit` 1, 1, 1, `MaximumItemsPerCycle: 40000`, `PriceDivisor: <settled>`, `BatchSize: <from Swagger>`, `GameIdentifier: "a8db"`, `AttributionText: "Prices from DMarket"`, `TermsUrl: "https://docs.dmarket.com/v1/swagger.html"`; `Marketplaces:DMarket` `Name: "DMarket"`, `Slug: "dmarket"`, `WebsiteUrl: "https://dmarket.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:DMarket` `IntervalSeconds: 1800`, `TimeoutSeconds: 1700`.
3. `DMarketRequestSigner.cs`: `string Sign(string method, string pathAndQuery, string body, long unixSeconds, string secretKeyHexadecimal)` using `NSec.Cryptography` Ed25519; returns `dmar ed25519 <hexadecimal signature>`. If the secret is 64 bytes (seed plus public key), use the first 32 bytes as the seed.
4. `DMarketSigningHandler.cs`: a `DelegatingHandler` added by `DMarketServiceCollectionExtensions` to the named client; sets the three headers on every request with the time from `TimeProvider`. When `ApiKey` or `ApiSecret` is missing, `FetchAsync` throws `InvalidOperationException("DMarket credentials are not configured")` before any request.
5. C5 classes: `DMarketConnector`, `DMarketOptions` (adds `PriceDivisor`, `BatchSize`, `GameIdentifier`), `DMarketResponseParser`, `DMarketDepthRow`, `DMarketServiceCollectionExtensions`, `DMarketConnectorModule`. The connector sends `context.RequestedMarketHashNames` in batches of `BatchSize`, one request per batch.
6. C7 tests, plus: `SignatureMatchesKnownVector` (generate a key pair in the test from a fixed 32-byte seed, sign a fixed request at a fixed timestamp, verify the signature with the public key and compare with the hexadecimal string stored in the test); `EveryRequestCarriesTheThreeHeaders`; `SignDateIsCurrentTime`; `MissingCredentialsSendNothing`; `TitlesAreSentInBatches`; `SecretNeverAppearsInLogs` (capture the logger output).

**Acceptance.**
- [ ] The signing test passes with a fixed seed and timestamp.
- [ ] A unit test pins one named item to its dollar price.
- [ ] No secret value appears in the fragment, the fixtures or the README.
- [ ] `README.md` and the completion note list the eight "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The last-sales endpoint (not polled at launch). Any trading, balance or withdrawal call. Other games (EXP).

### ING-013 CSFloat connector

- Phase: 1
- Size: M
- Model: standard
- Provides: connector:CsFloat
- Depends on: ING-003, ING-004, owner:csfloat-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/CsFloat/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.CsFloat.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/CsFloat/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.4; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** CSFloat's lowest "buy now" listing price is fetched for the item list the pipeline supplies, one request per item, within a slow limiter.

**Source facts.** Endpoint `GET https://csfloat.com/api/v1/listings` (the exact path is unverified; parameters verified 2026-12-16 at https://docs.csfloat.com/). Request per item: `?market_hash_name=<name>&sort_by=lowest_price&type=buy_now&limit=1`. Authentication: header `Authorization: <key>` with no prefix; always send it. Secret `Connectors__CsFloat__ApiKey`. No published limit; HTTP 429 when exceeded. Our limiter: 1 request per 3 seconds; one cycle of at most 2,000 items every 7200 seconds (2,000 requests at 3 seconds take 100 minutes). Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true)`.

**Field mapping.** Listing fields `id`, `created_at`, `type`, `price`, `state`, `seller`, `item`. `item.market_hash_name` to `MarketHashName` (if the result list is empty, emit an observation for the requested name with `LowestPrice` null and `Quantity` 0); `price` of the first result to `LowestPrice`; `Quantity` null (the endpoint gives no total); `CurrencyCode` `USD`; `ListingUrl` null. **The `seller` object is personal data: the response records have no `seller` member and fixtures have it removed.**

**Unit pitfalls.** `price` is an integer in United States cents (example `260000`); divide by 100. Confirm in the fixture.

**Verify.** First step: (a) the exact base URL and path; (b) whether anonymous calls work (send the key regardless); (c) names of rate-limit response headers, and honour a "remaining" of 0 by ending the cycle early; (d) whether a total-count header or field exists (then map it to `Quantity`); (e) price in cents; (f) price basis `BuyerPays`; (g) site terms on display. The first result must be checked to have the requested `market_hash_name`; a different name is treated as an empty result.

**Steps.**
1. Follow C1 to C3. Fixtures: `listings-one-result-<date>.json` and `listings-empty-<date>.json`, both without `seller`.
2. C4 values: `BaseAddress: "https://csfloat.com/"`, `PollingIntervalSeconds: 7200`, `RateLimit` 1, 1, 3, `MaximumItemsPerCycle: 2000`, `AttributionText: "Prices from CSFloat"`, `TermsUrl: "https://docs.csfloat.com/"`; `Marketplaces:CsFloat` `Name: "CSFloat"`, `Slug: "csfloat"`, `WebsiteUrl: "https://csfloat.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:CsFloat` `IntervalSeconds: 7200`, `TimeoutSeconds: 7000`.
3. C5 classes: `CsFloatConnector`, `CsFloatResponseParser`, `CsFloatListing`, `CsFloatListingItem`, `CsFloatServiceCollectionExtensions`, `CsFloatConnectorModule`. The connector iterates `context.RequestedMarketHashNames` starting after `context.ResumeCursor` (the cursor is the last completed market hash name), URL-encodes each name, yields one observation per request, and sets `NextResumeCursor` to that name; after the last name the cursor is null. Missing `ApiKey` throws before any request.
4. C7 tests, plus: `AuthorizationHeaderHasNoPrefix`; `EmptyResultGivesNullPriceAndZeroQuantity`; `CentsAreDividedByOneHundred`; `ResumeCursorSkipsCompletedNames`; `NameWithPipeAndSpacesIsUrlEncoded`; `ResultWithAnotherNameIsTreatedAsEmpty`.

**Acceptance.**
- [ ] No type or fixture in the two folders contains the word `seller` except the README sentence saying it is discarded.
- [ ] A unit test pins `260000` to `2600.00` dollars.
- [ ] `README.md` and the completion note list the seven "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The 48-hour tier for the remaining items (follow-up after permission is asked). Float values and auctions. A bulk endpoint, should CSFloat grant one (new task).

### ING-014 Steam Community Market connector

- Phase: 1
- Size: M
- Model: standard
- Provides: connector:SteamCommunityMarket
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/SteamCommunityMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamCommunityMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/SteamCommunityMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 1.3, 2.0, 2.10 and 3; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; `docs/01-decisions.md` DATA-4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** The Steam price column is fed by a slow, anonymous crawl of the public search endpoint, disabled by default, excluded from reference prices, and the first source switched off on a complaint.

**Source facts (endpoint unverified, undocumented).** `GET https://steamcommunity.com/market/search/render/?appid=730&norender=1&start=<offset>&count=100&sort_column=name&sort_dir=asc&currency=1`. No authentication: **never send a cookie, never use a Steam account, never use the Steam Web API key here.** No published limit. Our limiter: 1 request every 15 seconds; one full pass (about 250 to 350 pages) every 21600 seconds. Risk class 3. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: false)`.

**Endpoints that must not be used.** `priceoverview`, `itemordershistogram`, `pricehistory`, any inventory call, any logged-in endpoint (data sources section 3).

**Field mapping (believed).** `{ "success", "start", "pagesize", "total_count", "results": [ { "hash_name", "sell_listings", "sell_price", "sell_price_text", "asset_description" } ] }`. `hash_name` to `MarketHashName`; `sell_price` to `LowestPrice`; `sell_listings` to `Quantity` (price null when listings are 0); `CurrencyCode` `USD`; other fields null. Never parse `sell_price_text`.

**Unit pitfalls.** `sell_price` is believed to be an integer in cents of the requested currency, and `currency=1` to be United States dollars; divide by 100. The price includes Steam's fees (price basis `BuyerPays`).

**Verify.** By reading one response only, never by probing limits: (a) the response shape; (b) cents; (c) `currency=1` is dollars; (d) `total_count` is stable between pages. The Steam Subscriber Agreement is a known grey area (DATA-4); do not stop for it, but keep `Enabled: false`.

**Steps.**
1. Follow C1 to C3. Fixtures: `search-render-page-<date>.json` (50 results), `search-render-last-page-<date>.json` (fewer results than `count`, `start` plus results equal to `total_count`), `search-render-short-page-<date>.json` (fewer than 100 results before the total).
2. C4 values: `Enabled: false`, `BaseAddress: "https://steamcommunity.com/"`, `PollingIntervalSeconds: 21600` (pass interval), `RateLimit` 1, 1, 15, `IncludeInReferencePrice: false`, `PageSize: 100`, `ResumeAfterTooManyRequestsSeconds: 1800`, `Backoff:InitialPauseSeconds: 1800`, `AttributionText: "Steam Community Market prices. Not affiliated with Valve Corporation."`, `TermsUrl: "https://store.steampowered.com/agreement"`; `Marketplaces:SteamCommunityMarket` `Name: "Steam Community Market"`, `Slug: "steam-community-market"`, `WebsiteUrl: "https://steamcommunity.com/market/"`, `MarketplaceType: "CommunityMarket"`, `Fees:SellerFeePercent: 15`; `Jobs:ConnectorPollingJob:SteamCommunityMarket` `IntervalSeconds: 1800`, `TimeoutSeconds: 1700`.
3. C5 classes: `SteamCommunityMarketConnector`, `SteamCommunityMarketOptions` (adds `PageSize`, `ResumeAfterTooManyRequestsSeconds`), `SteamCommunityMarketResponseParser`, `SteamCommunityMarketSearchResult`, `SteamCommunityMarketServiceCollectionExtensions`, `SteamCommunityMarketConnectorModule`.
4. Pass logic. The resume cursor is the text `<offset>|<pass start time in ISO 8601>`. With a null cursor, start a pass at offset 0. With a cursor whose offset is below the total, continue from that offset. When a pass finishes, the cursor becomes `done|<pass start time>`; while the pass start time is less than `PollingIntervalSeconds` old, `FetchAsync` yields nothing and sends nothing. Every yielded observation carries the cursor for the next page. A page with fewer than `PageSize` results before `total_count` is requested once more and then accepted. On HTTP 429 the enumeration ends (the shared handler pauses for 1800 seconds) and the next run resumes from the same offset. `success` false ends the run the same way.
5. C7 tests, plus: `NoCookieHeaderIsEverSent`; `PassResumesFromTheCursorOffset`; `FinishedPassYieldsNothingUntilTheIntervalHasPassed`; `ShortPageIsRetriedOnceThenAccepted`; `TooManyRequestsEndsTheRunAndKeepsTheOffset`; `CentsAreDividedByOneHundred`; `FragmentHasEnabledFalseAndIncludeInReferencePriceFalse`.

**Acceptance.**
- [ ] The fragment has `Enabled: false` and `IncludeInReferencePrice: false`.
- [ ] No request in any test carries a `Cookie` header.
- [ ] The folder contains no reference to `priceoverview`, `itemordershistogram` or `pricehistory` outside the README's "not used" list.
- [ ] `README.md` and the completion note list the four "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Enabling the connector (an owner decision after re-reading the Steam Subscriber Agreement). Steam Web API features (ACC). Inventory reads.

