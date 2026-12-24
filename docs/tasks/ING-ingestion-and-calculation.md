# ING - Ingestion and calculation

Date: 2026-12-16. Workstream code: `ING`. This file agrees with `docs/01-decisions.md`; where a specification document disagrees with the decisions file, the decisions file wins.

## Purpose

This workstream makes prices flow. It builds the connector contract, one connector per launch data source, the pipeline that matches observations to the catalogue and stores them on change, and every background job that turns stored observations into rollups, reference prices, movers, market capitalisation, case expected value, index values and index states. It also builds the worker side of the indexation gate (SEO-2): demand score, cohort release, the link graph, the weekly check and pruning (crawler statistics are recorded by the web application instead, decision SEO-8). It ends phase 0 with `milestone:prices-flowing` (DATA-1: archive from the first day).

## Owned paths

| Path | Notes |
|---|---|
| `site/src/VirtualEconomyIndex.Ingestion/` | All of it. `Shared/`, `Connectors/<ConnectorName>/`, `Catalogue/CounterStrike2/`, `ExchangeRates/`, `SearchConsole/`, `GameUpdates/`, `Configuration/Ingestion.<Name>.json` |
| `site/src/VirtualEconomyIndex.Worker/Jobs/` | One folder per job (the jobs of other workstreams listed below excepted) |
| `site/src/VirtualEconomyIndex.Worker/Shared/` | Small helpers used by several jobs |
| `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.<Name>.json` | One fragment per job or feature |
| `site/tests/VirtualEconomyIndex.Ingestion.Tests/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Shared/` | Tests |

Not owned:

- `site/src/VirtualEconomyIndex.Worker/Scheduling/` (FND). `VirtualEconomyIndex.Worker` is a class library of jobs that the web application loads (TECH-4); it has no `Program.cs`. Jobs run only inside a call of the scheduled URL `GET /jobs/run?key=<Owner:Key>`, made every 5 minutes by the simply.com URL cron, in bounded steps of at most `Jobs:StepBudgetSeconds` (default 45) that save their progress in the `job_state` table; there is no hosted service, timer or loop that keeps running. The step runner, the MySQL job lock and "job run logging" (the `job_runs` row per run) are built there (FND-006, FND-016); this workstream only reads `job_runs` (ING-048) and prunes it (ING-026).
- `site/src/VirtualEconomyIndex.Worker/Distribution/` (GRO).
- Workstream ACC: `AlertEvaluationJob`, `NotificationDispatchJob`, `InventoryImportJob`, `PortfolioInventoryRefreshJob`, `PortfolioValuationJob`, `InactiveAccountDeletionJob`.
- Workstream MON: `SubscriptionReconciliationJob`.
- Everything in `VirtualEconomyIndex.Domain` and `VirtualEconomyIndex.Data` (DAT).

## Capabilities this file waits for

| Capability | From | Used for |
|---|---|---|
| `milestone:skeleton` | FND-025 | Stands for the contracts `IBackgroundJob`, `IBackgroundJobSource`, `AddBackgroundJob`, `IFeatureModule`, `IHostCommand`, `IJobRunRecorder`, the scheduler, `VirtualEconomyIndexDbContext` and the singleton `MySqlDataSource` |
| `contract:DatabaseFixture` | DAT-035 | Integration tests; it needs the whole launch schema, so a task that lists it needs no `milestone:launch-schema` |
| `table:catalogue`, `table:marketplaces-and-prices`, `table:indexes-movers-capitalisation`, `table:urls-indexation-search-content`, `table:accounts-and-retention-features`, `table:money-api-operations` | DAT-010 to DAT-013 | Named after the sections of data model section 2. The operations tables `job_runs`, `connector_health` and `cache_invalidation_events` are created by the migration `LaunchSiteOperations` (DAT-012), so tasks that need only those depend on `table:urls-indexation-search-content` |
| `contract:IPriceObservationWriter`, `contract:IMarketplaceListingSummaryWriter`, `contract:IHourlyRollupWriter`, `contract:IDailyRollupWriter`, `contract:IRetentionDeleter`, `contract:ISlugAllocator`, `contract:SlugGenerator`, `contract:VariantDimensions`, `contract:IndexState`, `contract:ISearchDocumentBuilder`, `contract:ICachedQuery`, `contract:IMarketplaceFeeScheduleProvider` | DAT | Writers and helpers; used with the signatures they have in the Data and Domain projects (rules 4 and 10) |
| `calculator:ReferencePrice`, `calculator:Spread`, `calculator:PriceChange`, `calculator:LiquidityScore`, `calculator:MarketCapitalisation`, `calculator:ExteriorDistribution`, `calculator:CaseExpectedValue`, `calculator:IndexWeighting`, `calculator:IndexValue` | DAT-015 to DAT-023 | Every formula (rule 10) |
| `owner:dmarket-api-key`, `owner:csfloat-api-key`, `owner:search-console` | OWN | Credentials needed to record a fixture. `IndexNow__Key` is needed only at run time, so ING-043 does not wait for an owner action |

No task in this file needs a `read-model:` capability: jobs write the tables that read models read.

## Choices made where the specification is silent or disagrees

| Topic | Documents | Choice used in this file |
|---|---|---|
| Steam in the reference price | Earlier drafts excluded Steam; PROD-2 includes it whenever it is displayed | `IncludeInReferencePrice` is true in the Steam fragment; `ReferencePriceJob` requires `includes_in_reference_price` and `is_displayed` (ING-014, ING-030) |
| Reference price interval | Product specification section 4 says hourly; PROD-3 says every 5 minutes | PROD-3 (ING-030) |
| Outlier rules | Product specification section 4 adds a "hold a 50 percent move" rule; PROD-4 names two rules only | The two rules of PROD-4 (ING-017, ING-030) |
| Index slugs | Product specification section 3.14 says `cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`; the sample data of the data platform file uses the same slugs. "VEI CS2 100" is the display name only | Product specification (ING-037 to ING-039) |
| Weekly and monthly jobs | Architecture section 4.1 defines `DaysOfWeek` and `DayOfMonth`; FND-006 as written reads neither | The keys are written in the fragments, and the two jobs that use them are safe on any day (ING-054, ING-055) |
| Event mode cadence | Architecture section 4.2 wants the index every 900 seconds during event mode; the schedule has one interval per job | `GameUpdateMonitorJob` calls the index calculation service while a window is open (ING-057) |
| Grace period before `NoIndex` | Data model section 2.4 makes a failing page `NoIndex` at once; product specification section 2.3 and the pruning rule give 14 days | A released page keeps `Indexable` for fewer than `Pruning:FailedDataQualityDays` failing days (ING-040) |
| First cohort | No document says what opens cohort 1 | `IndexationGate:OpenFirstCohort` (ING-050) |
| Demand score formula | Rule 10 puts formulas in the Domain project; no `calculator:DemandScore` exists | A pure static class inside the job folder (ING-041) |
| Trading volume | No table stores sales history | Today's `sales_count_last_24_hours`, with `observation_count` as proxy (ING-031, ING-041) |
| Replay tool | Not in architecture section 4.2 | A host command `--replay`, not a scheduled job (ING-047). Production has no command line (HOST-1), so the command runs on a development machine; how to replay on production is an open question for the architecture document |
| Data-quality monitor | Architecture section 9.7 lists the signals but no job | `DataQualityMonitorJob`, a name introduced here (ING-048) |
| Pipeline folder | Architecture section 5.2 says `Worker/Jobs/ConnectorPolling/` | `Worker/Jobs/ConnectorPollingJob/`, as every job folder is named after its class |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| ING-001 | Package references for ingestion and worker | 0 | none |
| ING-002 | Connector contract types and options | 0 | `contract:IMarketplaceConnector`, `contract:MarketplaceObservation` |
| ING-003 | Connector HTTP pipeline: User-Agent, rate limiter, resilience, pause | 0 | `contract:AddMarketplaceConnector`, `contract:AddConnectorHttpClient` |
| ING-004 | Recorded-response handler and connector test harness | 0 | `contract:RecordedResponseHandler` |
| ING-005 | ByMykel catalogue source client | 0 | `connector:ByMykelCatalogue` |
| ING-006 | Skinport connector | 0 | `connector:Skinport` |
| ING-007 | White.market connector | 0 | `connector:WhiteMarket` |
| ING-008 | Waxpeer connector | 1 | `connector:Waxpeer` |
| ING-009 | BitSkins connector | 1 | `connector:BitSkins` |
| ING-010 | Market.CSGO connector | 1 | `connector:MarketCsgo` |
| ING-011 | European Central Bank exchange-rate client | 1 | `connector:EuropeanCentralBank` |
| ING-012 | DMarket connector | 2 | `connector:DMarket` |
| ING-013 | CSFloat connector | 2 | `connector:CsFloat` |
| ING-014 | Steam Community Market connector | 0 | `connector:SteamCommunityMarket` |
| ING-015 | Marketplace and index configuration sync job | 0 | `job:MarketplaceConfigurationSyncJob` |
| ING-016 | Variant matcher and unmatched-name report | 0 | `contract:IVariantMatcher` |
| ING-017 | Change detection and observation writer | 0 | `contract:IObservationChangeWriter` |
| ING-018 | Connector health recorder | 0 | `contract:IConnectorHealthRecorder` |
| ING-019 | Connector polling job source and kill switch | 0 | `job:ConnectorPollingJob` |
| ING-020 | Catalogue import job: rarities, categories, items, variants, slugs | 0 | `job:CatalogueImportJob` |
| ING-021 | Catalogue import job: containers, contents, odds, collections | 0 | `job:CatalogueImportJob-containers` |
| ING-022 | Exchange-rate import jobs | 1 | `job:ExchangeRateImportJob`, `job:ExchangeRateSecondImportJob` |
| ING-024 | Hourly rollup job | 0 | `job:HourlyRollupJob` |
| ING-025 | Daily rollup job | 0 | `job:DailyRollupJob` |
| ING-026 | Data retention job | 0 | `job:DataRetentionJob`, `contract:IRetentionRule` |
| ING-028 | Launch connector switch-on and pipeline proof | 0 | `milestone:prices-flowing` |
| ING-029 | Cache invalidation event writer | 0 | `contract:ICacheInvalidationEventWriter` |
| ING-030 | Reference price job: price, range, counts | 1 | `job:ReferencePriceJob` |
| ING-031 | Reference price job: change percentages and liquidity score | 1 | `job:ReferencePriceJob-changes` |
| ING-032 | Movers job | 1 | `job:MoversJob` |
| ING-033 | Market capitalisation job | 1 | `job:MarketCapitalisationJob` |
| ING-034 | Container valuation job (case expected value) | 1 | `job:ContainerValuationJob` |
| ING-035 | Index calculation job (hourly) | 1 | `job:IndexCalculationJob`, `contract:IIndexSelectionRule`, `contract:IIndexDirectValueProvider`, `contract:IIndexCalculationRunner` |
| ING-036 | Index daily close job and rebalance | 1 | `job:IndexDailyCloseJob` |
| ING-037 | Index definition: VEI CS2 100 | 1 | `feature:index-vei-cs2-100` |
| ING-038 | Index definition: VEI CS2 Case Index | 1 | `feature:index-vei-cs2-case-index` |
| ING-039 | Index definition: CS2 listed market capitalisation | 1 | `feature:index-cs2-listed-market-capitalisation` |
| ING-040 | Index-state evaluation job: page rows, data-quality rules, states | 1 | `job:IndexStateEvaluationJob`, `contract:IPageDataQualityRule` |
| ING-041 | Demand score job | 1 | `job:DemandScoreJob` |
| ING-042 | Sitemap assignment job | 1 | `job:SitemapAssignmentJob` |
| ING-043 | IndexNow submission job | 1 | `job:IndexNowSubmissionJob` |
| ING-045 | Search document refresh job | 1 | `job:SearchDocumentRefreshJob` |
| ING-046 | Content metadata import job | 1 | `job:ContentMetadataImportJob` |
| ING-047 | Backfill and replay tool for rollups and index values | 1 | `contract:RollupReplayCommand` |
| ING-048 | Data-quality monitor job | 1 | `job:DataQualityMonitorJob` |
| ING-049 | Search Console inspection job | 2 | `job:SearchConsoleInspectionJob` |
| ING-050 | Cohort release: fill, release-day exception, opening | 1 | `seo:cohort-release` |
| ING-051 | Google Search Console client | 2 | `connector:GoogleSearchConsole` |
| ING-052 | Link graph job | 1 | `job:LinkGraphJob` |
| ING-053 | Crawler log analysis job (superseded by SEO-038) | 1 | none |
| ING-054 | Indexation weekly check job | 2 | `job:IndexationWeeklyCheckJob` |
| ING-055 | Page pruning job | 2 | `job:PagePruningJob` |
| ING-056 | Steam news feed client | 1 | `connector:SteamNewsFeed` |
| ING-057 | Game update monitor job | 1 | `job:GameUpdateMonitorJob` |
| ING-058 | Index-state rules: marketplace profile and comparison pages | 1 | none |
| ING-059 | ByMykel catalogue: merge records that share a market hash name | 0 | none |
| ING-060 | Connector contract: complete snapshots prepared over several steps | 1 | `contract:ISnapshotPreparingConnector` |
| ING-069 | Imported history: scaled to our own prices and without false jumps | 1 | `feature:history-smoothing` |
| ING-070 | A missed daily close is made up for the same day | 1 | `feature:late-daily-close` |
| ING-071 | One far-off listing never sets a price | 1 | `feature:outlier-protection` |
| ING-072 | A game shows itself once its prices are good | 1 | `job:GameReleaseJob` |
| ING-073 | Index closes that stay provisional after a real large move | 1 | none |

What can run at the same time: the connector and source-client tasks ING-005 to ING-014, ING-051 and ING-056 (each owns only its own folder, test folder and fragment); the pipeline parts ING-016, ING-017 and ING-018; and every job task whose dependencies are done, because each job owns its own folder under `Worker/Jobs/`, its test folder and its fragment. Four jobs are built by two or three tasks in separate folders, in sequence: `CatalogueImportJob` (ING-020, ING-021), `ReferencePriceJob` (ING-030, ING-031), `IndexStateEvaluationJob` (ING-040, ING-050, ING-058) and the index definitions that plug into ING-035 (ING-037 to ING-039).

## Rules for every task in this file

Every task lists this section under "Read first". The rules are numbered so a task can cite them.

1. **Configuration keys follow `docs/06-architecture.md` section 8.** A source is configured under `Connectors:<ConnectorName>` and `Marketplaces:<ConnectorName>`. The scheme `Ingestion:Sources:<SourceName>` written in `docs/08-data-sources-and-compliance.md` section 1.2 is not used; map its keys as: `BaseUrl` to `BaseAddress`, `PollingInterval` to `PollingIntervalSeconds`, `RequestsPerWindow` and `WindowLength` to `RateLimit:TokensPerPeriod` and `RateLimit:PeriodSeconds`, `TermsReadOn` to `TermsReviewedOnDate`.
2. **Configuration fragments.** A fragment is one JSON file in the project's `Configuration/` folder, named `Ingestion.<Name>.json` or `Worker.<Name>.json`. The project files created by the skeleton copy `Configuration/*.json` to the output folder. If the file is not copied, stop and report; do not edit the project file. Never edit `appsettings.json`. Secrets (`ApiKey`, `ApiSecret`, tokens) are never written into a fragment; they arrive as environment variables such as `Connectors__CsFloat__ApiKey`.
3. **Job shape.** A job lives in `site/src/VirtualEconomyIndex.Worker/Jobs/<JobName>/` and contains: `<JobName>.cs` (implements `IBackgroundJob`; `Name` returns the class name), `<JobName>Options.cs` when the job has settings (bound with `ValidateDataAnnotations().ValidateOnStart()`), `<JobName>ServiceCollectionExtensions.cs` with `public static IServiceCollection Add<JobName>(this IServiceCollection services, IConfiguration configuration)` that calls `services.AddBackgroundJob<<JobName>>()`, and `<JobName>Module.cs` (an `IFeatureModule` that calls the extension method). The fragment `Configuration/Worker.<JobName>.json` holds the section `Jobs:<JobName>` with `Enabled` (true) and exactly one of `IntervalSeconds` or `DailyAtUtc` (`HH:mm`). Jobs run only inside a `/jobs/run` call (TECH-4, architecture section 4.1), which the simply.com URL cron makes every 5 minutes; an interval shorter than that means "at every call". An interval job is due when its interval has passed since the start of its last completed run; a `DailyAtUtc` job is due at the first call after its time; `RunAtStartup` true makes a job that has never completed due at once. `StartupDelaySeconds` is ignored and not written; `TimeoutSeconds` is left at its default unless a task names it. `RunStepAsync` does one bounded step and must finish before `context.DeadlineUtc` (the call budget `Jobs:StepBudgetSeconds`, 45 by default). A job whose work can take longer than one step works in batches, checks `DeadlineUtc` between batches, and returns `JobStepResult.Continue(...)` with its position in `SavedState`, which the runner keeps in `job_state`; the next call resumes from that saved state. Every step is idempotent, because a recycle of the application in the middle of a step loses that step and the next call repeats it. To rerun a job in production the owner opens `GET /jobs/run?key=<Owner:Key>&job=<JobName>`; locally `--run-job <JobName>` does the same. `DaysOfWeek` and `DayOfMonth` (architecture section 4.1) are written into the fragment where a task says so; because the schedule reader of FND-006 does not read them, such a job must also be correct when it runs every day, in the way its task states. A job with no `Jobs:<JobName>` section stops the application at start. If the scheduler in `Scheduling/` behaves differently from this rule, stop and report.
4. **Database access.** `VirtualEconomyIndex.Ingestion` never touches the database. Worker jobs use `VirtualEconomyIndexDbContext` for small reads and writes, and raw SQL through `MySqlConnector` (a connection from the singleton `MySqlDataSource` the skeleton registers, FND-009) for set-based statements. Bulk writes are multi-row `INSERT ... ON DUPLICATE KEY UPDATE` statements of at most 1,000 rows (TECH-3); `MySqlBulkCopy` is used only if the first data task recorded that `LOAD DATA LOCAL INFILE` works on the simply.com database. If `VirtualEconomyIndex.Data/Writers/` already has a writer or connection factory for the same purpose, call it instead and say so in the completion note. No task in this file adds a migration; if a column or table seems to be missing, stop and report.
5. **Time.** Inject `TimeProvider`; never call `DateTime.UtcNow`. Tests use `FakeTimeProvider`. All times are Coordinated Universal Time.
6. **Idempotency.** Running a job twice with the same input leaves the same rows (architecture section 4.1). Every write is an upsert, a replace inside one transaction, or an insert that ignores duplicate keys.
7. **Logging.** Use `ILogger<T>` with message templates. Log the counts the task names. Never log keys, tokens, email addresses or seller data.
8. **Tests.** Unit tests need no database and no network. Integration tests carry `[Trait("Category", "Integration")]` and use `DatabaseFixture` with the sample data set anchored at 2027-01-01 12:00 (architecture section 12, data model section 5). No test calls a real marketplace or any other real host. If the Worker test project cannot see `DatabaseFixture`, stop and report; do not edit a project file.
9. **Commands before the pull request.** `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
10. **Calculators.** Formulas live in `VirtualEconomyIndex.Domain` (DAT workstream) and arrive as `calculator:` capabilities. A job calls the calculator; it never re-implements a formula. If the calculator class is missing or its inputs cannot express what the task needs, stop and report.
11. **Thresholds.** Every number in a task is the default value of the configuration key named beside it (TECH-13). No threshold is a constant in code.
12. **Documents.** Tasks do not edit `docs/01` to `docs/09`. A corrected fact goes into the connector's `README.md` and into the completion note `docs/tasks/done/<TASK-ID>.md`, which every task adds.
13. **Job task checklist.** Every job task: (a) creates the rule 3 files and its fragment with the schedule the task states; (b) has unit tests for each branch its steps name and at least one integration test that runs the job twice on `DatabaseFixture` and asserts the second run changes no row (rule 6); (c) returns a `JobStepResult` whose summary carries the counts the architecture row says the job must log; (d) throws on a failure, so the runner records `Failed` and the next scheduled run retries, unless the task says otherwise; (e) changes nothing outside its own job folder, test folder and fragment. "Rule 13 tests" in a task means (b).

## Connector procedure

Every connector task (ING-005 to ING-014) follows these steps in this order; the two later source clients (ING-051, ING-056) follow the steps their task names. The task itself gives the endpoint, headers, limits, mapping, unit pitfalls and the "Verify" items.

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
    "Fees": { "FeeModel": "Percentage", "SellerFeePercent": null, "BuyerFeePercent": null, "DepositFeePercent": null, "WithdrawalFeePercent": null, "MinimumFeeAmount": null, "VerifiedOnDate": "", "SourceUrl": "" },
    "AffiliateUrlTemplate": "", "AffiliateEnabled": false } },
  "Jobs": { "ConnectorPollingJob:<ConnectorName>": { "Enabled": true, "IntervalSeconds": 0 } }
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
- Owned paths: `site/Directory.Packages.props`, `site/src/VirtualEconomyIndex.Ingestion/VirtualEconomyIndex.Ingestion.csproj`, `site/src/VirtualEconomyIndex.Worker/VirtualEconomyIndex.Worker.csproj`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/VirtualEconomyIndex.Ingestion.Tests.csproj`, `site/tests/VirtualEconomyIndex.Worker.Tests/VirtualEconomyIndex.Worker.Tests.csproj`
- Read first: `docs/01-decisions.md` TECH-4, TECH-8, REPO-5; `docs/06-architecture.md` sections 2.1 and 5.1; this file, "Rules for every task in this file"

**Goal.** Every package the ING tasks need is declared once, so no later ING task needs the `packages` lock and connector tasks can run in parallel.

**Steps.**
1. In `site/Directory.Packages.props` add a `PackageVersion` entry, with the newest stable version that targets `net10.0`, for each of these that is not already present: `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting`, `NSec.Cryptography` (Ed25519 signing for DMarket), `YamlDotNet` (front matter, ING-046), `AngleSharp` (anchors of rendered pages, ING-052), `Microsoft.Extensions.TimeProvider.Testing`.
2. In `VirtualEconomyIndex.Ingestion.csproj` add `PackageReference` items (no version) for `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting` and `NSec.Cryptography`. In `VirtualEconomyIndex.Worker.csproj` add them for `YamlDotNet` and `AngleSharp`.
3. In both test project files add `PackageReference` for `Microsoft.Extensions.TimeProvider.Testing` when absent.
4. In the Ingestion test project file add, when absent, an item that copies `Connectors/**/Fixtures/**`, `Catalogue/**/Fixtures/**`, `ExchangeRates/Fixtures/**`, `SearchConsole/Fixtures/**` and `GameUpdates/Fixtures/**` to the output folder (`<None Update="..." CopyToOutputDirectory="PreserveNewest" />`).
5. Do not change any existing version.

**Acceptance.**
- [ ] `dotnet restore site/VirtualEconomyIndex.slnx` succeeds with no version conflict warning.
- [ ] The six packages appear exactly once each in `site/Directory.Packages.props`.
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
- Provides: contract:AddMarketplaceConnector, contract:AddConnectorHttpClient
- Depends on: ING-002
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Shared/Http/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Shared.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Http/`
- Read first: `docs/06-architecture.md` sections 5.1 and 8; `docs/08-data-sources-and-compliance.md` section 1.2; `docs/01-decisions.md` TECH-4, DATA-4; this file, "Rules for every task in this file"

**Goal.** One registration method gives every connector a named `HttpClient` with the descriptive User-Agent, a per-source token bucket, bounded retries and a pause on HTTP 429 or 403, all from configuration.

**Steps.**
1. Create `Configuration/Ingestion.Shared.json`: `{ "Ingestion": { "UserAgent": "VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/; data@virtualeconomyindex.com)" } }`.
2. Create `Shared/Http/IngestionOptions.cs` with `UserAgent` (`[Required]`), bound from section `Ingestion`.
3. Create `Shared/Http/MarketplaceConnectorServiceCollectionExtensions.cs` with `public static IServiceCollection AddMarketplaceConnector<TConnector>(this IServiceCollection services, IConfiguration configuration) where TConnector : class, IMarketplaceConnector, INamedConnector`. It: binds named options `ConnectorOptions` (name = `TConnector.StaticConnectorName`) from `Connectors:<name>` with validation on start; registers `TConnector` as a singleton and as `IMarketplaceConnector`; registers `TimeProvider.System` with `TryAddSingleton`; adds the named `HttpClient` (name = connector name) with `BaseAddress` from options, header `User-Agent` from `Ingestion:UserAgent`, a primary `SocketsHttpHandler` with `AutomaticDecompression = DecompressionMethods.All` (this sends `Accept-Encoding: gzip, deflate, br`), and the handlers of steps 4 to 6 in the order pause, resilience, rate limit (outermost first). The client part is its own public method in the same file, `IHttpClientBuilder AddConnectorHttpClient(this IServiceCollection services, IConfiguration configuration, string connectorName)`: it binds the named `ConnectorOptions` and builds the named client with exactly this handler chain. `AddMarketplaceConnector` calls it; source clients that are not marketplaces (ING-005, ING-011, ING-051, ING-056) call it directly.
4. `Shared/Http/RateLimitingHandler.cs`: a `DelegatingHandler` holding one `TokenBucketRateLimiter` per connector built from `RateLimit:TokenLimit`, `TokensPerPeriod`, `PeriodSeconds` (`QueueLimit` 1000, `AutoReplenishment` true). It awaits `AcquireAsync(1)` before every attempt, so retries also consume tokens.
5. Resilience handler (`AddResilienceHandler`): at most 3 retries with exponential backoff and jitter starting at 2 seconds, `Retry-After` honoured, attempt timeout 30 seconds, total timeout 120 seconds, circuit breaker opening for 300 seconds at 50 percent failures over 60 seconds with at least 5 calls. Retry only on HTTP 408, 500, 502, 503, 504 and on `HttpRequestException`. Never retry 429 or 403.
6. `Shared/Http/ConnectorPauseHandler.cs` and `ConnectorPauseRegistry.cs` (singleton, in memory): when a response is 429 or 403, set the connector's pause until now plus `Retry-After`, or plus `Backoff:InitialPauseSeconds` when the header is absent; double the pause on each consecutive 429 or 403, capped at `Backoff:MaximumPauseSeconds`; reset the doubling after a successful response. Throw `ConnectorPausedException`. While a pause is active the handler throws the same exception without sending a request. `ConnectorPauseRegistry` is public and exposes `bool IsPaused(string connectorName, out DateTime resumeAtUtc)` (read by ING-018).
7. Tests with a stub inner handler and `FakeTimeProvider`: `UserAgentIsSentOnEveryRequest`; `BrotliResponseIsDecompressed`; `RateLimiterDelaysTheSecondRequest`; `ServerErrorIsRetriedAtMostThreeTimes`; `TooManyRequestsIsNotRetriedAndPauses`; `PauseHonoursRetryAfter`; `PauseDoublesUpToTheMaximum`; `RequestDuringPauseSendsNothing`; `SuccessResetsThePause`.

**Acceptance.**
- [ ] A connector registered with `AddMarketplaceConnector` sends the configured User-Agent (test).
- [ ] After a 429 the stub handler has received exactly one request (test).
- [ ] No value among the limits, delays or the User-Agent is a literal outside the options classes and the fragment.
- [ ] Rule 9 commands pass.

**Out of scope.** Persisting the pause across a recycle of the application by IIS (accepted: one extra request after a recycle). Proxies and address rotation are forbidden (data sources section 1.2 rule 2).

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
2. Fragment `Ingestion.ByMykelCatalogue.json`: `Connectors:ByMykelCatalogue` with `Enabled: false`, `BaseAddress: "https://raw.githubusercontent.com/ByMykel/CSGO-API/"`, `GitReference: "main"`, `PinnedCommit: "<the commit hash the fixtures were taken from>"`, `PollingIntervalSeconds: 86400`, `RateLimit` 1 token, 1 per 2 seconds, `LastGoodCopyDirectory: "App_Data/catalogue-data/cs2"` (inside `Storage:CatalogueDataDirectory`, relative to the content root in the simply.com web space; the publish workflow never deletes `App_Data`), `MaximumShrinkPercent: 2`, `AttributionText: "Catalogue data: ByMykel CSGO-API (MIT licence). Item names and images are property of Valve Corporation."`, `TermsUrl`, `TermsReviewedOnDate`. No `Marketplaces` section and no `Jobs` section (the job fragment belongs to ING-020).
3. `ByMykelCatalogueOptions.cs` (extends the keys above), `ByMykelCatalogueClient.cs` implementing `ICounterStrike2CatalogueSource` with `Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken)`; register it through `ByMykelCatalogueServiceCollectionExtensions.AddByMykelCatalogue` and `ByMykelCatalogueModule`. Build the named `HttpClient` with `AddConnectorHttpClient` (ING-003), so it has the same User-Agent, rate limiter, resilience and pause handlers as a marketplace connector.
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

**Out of scope.** Writing to the database (ING-020, ING-021). The job schedule (ING-020). Item images are hot-linked, never downloaded (data sources section 2.2). Other languages. A parser of the game files.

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

- Phase: 1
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

- Phase: 1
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

- Phase: 1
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

- Phase: 1
- Size: S
- Model: fast
- Provides: connector:EuropeanCentralBank
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/ExchangeRates/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.EuropeanCentralBank.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/ExchangeRates/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2 and 2.11; `docs/06-architecture.md` section 5.4; `docs/01-decisions.md` DATA-7; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** A client returns the European Central Bank daily euro reference rates as typed records, for the two jobs that fill `exchange_rates` at 15:30 and 17:30 Coordinated Universal Time (ING-022).

**Source facts.** `GET https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` (latest) and `eurofxref-hist-90d.xml` (last 90 days) in the same folder (verified 2026-12-16). No authentication, no limit. Published around 16:00 Central European Time on working days. Risk class 1.

**Field mapping.** XML: `<Cube time="yyyy-MM-dd">` contains `<Cube currency="USD" rate="1.0000"/>`. Each rate is units of that currency per one euro. The euro itself is not in the file: the client adds `EUR` with rate 1 for every date.

**Unit pitfalls.** Rates are per euro, not per dollar; this client does not convert (the job does). No rate on weekends and holidays. The rouble is absent. Parse `rate` with the invariant culture.

**Verify.** (a) both URLs answer with the shape above; (b) the reuse wording on the bank's "Disclaimer & Copyright" page allows use with the source named.

**Steps.**
1. Follow C1 to C3 (the fixtures are XML: `eurofxref-daily-<date>.xml` complete, and `eurofxref-hist-90d-<date>.xml` cut to 5 dates).
2. Fragment `Ingestion.EuropeanCentralBank.json`: `Connectors:EuropeanCentralBank` with `Enabled: false`, `BaseAddress: "https://www.ecb.europa.eu/stats/eurofxref/"`, `PollingIntervalSeconds: 3600`, `RateLimit` 1, 1, 60, `AttributionText: "Exchange rates: European Central Bank euro foreign exchange reference rates."`, `TermsUrl`, `TermsReviewedOnDate`. No `Marketplaces` and no `Jobs` section.
3. Classes: `IExchangeRateSource` with `Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken)` and `GetLast90DaysAsync(CancellationToken)`; `EuroReferenceRate(DateOnly RateDate, string CurrencyCode, decimal UnitsPerEuro)`; `EuropeanCentralBankClient`; `EuropeanCentralBankResponseParser` (static, uses `XmlReader`, DTD processing prohibited); `EuropeanCentralBankServiceCollectionExtensions.AddEuropeanCentralBank`; `EuropeanCentralBankModule`. Build the named client with `AddConnectorHttpClient` (ING-003), as in ING-005 step 3.
4. Tests: daily file parses to about 30 currencies plus `EUR`; 90-day file parses 5 dates; malformed rate row is skipped and counted; HTTP 429 pauses; an XML document with a DTD is rejected.

**Acceptance.**
- [ ] The parser returns `USD` with the rate in the fixture and `EUR` with rate 1.
- [ ] `README.md` and the completion note list the two "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Writing `exchange_rates` and dividing by the dollar rate (ING-022). The full-history file.

### ING-012 DMarket connector

- Phase: 2
- Size: L
- Model: senior
- Provides: connector:DMarket
- Depends on: ING-003, ING-004, owner:dmarket-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/DMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.DMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/DMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.5; `docs/06-architecture.md` sections 5.1, 5.3, 5.4 and 9.5; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** DMarket's best ask and best bid per title arrive through signed requests, one full pass every 30 minutes.

**Source facts.** Base `https://api.dmarket.com` (verified 2026-12-16 at https://docs.dmarket.com/v1/swagger.html). Best prices: `/marketplace-api/v1/market-depth` is announced as the replacement of `/price-aggregator/v1/aggregated-prices`; method, parameters, batch size and response fields are unverified. Game identifier `a8db` for Counter-Strike 2 is unverified. Limit: not published. Our limiter: 1 request per second; one full pass every 1800 seconds, spread over several `/jobs/run` steps (about 45 requests per step). Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true)` if the endpoint takes a list of titles; if the Swagger file shows the endpoint pages through all titles without a list, use `(true, false)` and record it.

**Affiliate programme.** The owner's referral link is `https://dmarket.com?ref=8QMeTuYrAY`. The connector always sets a listing URL that has a query string, and `WebsiteUrl` gets one too (for example `https://dmarket.com/ingame-items/item-list/csgo-skins?gameId=a8db`; verify it opens), so the fragment can set `Marketplaces:DMarket:AffiliateEnabled` true and `AffiliateUrlTemplate` `{listingUrl}&ref=8QMeTuYrAY`. Terms read on 2026-12-21 at https://dmarket.com/terms-of-use/affiliate-program: 20 percent of DMarket's revenue on a trade, the visitor must log in within 7 days, paid to the DMarket balance.

**Endpoint notes (read 2026-12-21).** DMarket's own posts disagree about the replacement of `/price-aggregator/v1/aggregated-prices`: https://dmarket.com/blog/new-endpoint-on-dmarket (2025-06-27) names `/marketplace-api/v1/market-depth`, the later https://dmarket.com/blog/dmarket-public-api-updates/ names `/marketplace-api/v1/aggregated-prices`. The Swagger file decides.

**Headers (verified).** `X-Api-Key`: public key, lowercase hexadecimal. `X-Sign-Date`: Unix seconds, at most 2 minutes old. `X-Request-Sign`: the text `dmar ed25519 ` followed by the hexadecimal Ed25519 signature of the string method + path with query + body + timestamp. Secrets: `Connectors__DMarket__ApiKey` (public key) and `Connectors__DMarket__ApiSecret` (secret key); never in the fragment, fixtures or logs.

**Field mapping (expected; take names from the fixture).** title to `MarketHashName`; best offer price to `LowestPrice`; offer count to `Quantity`; best order price to `HighestBuyOrderPrice`; `CurrencyCode` `USD`.

**Unit pitfalls.** DMarket returns prices as strings, in cents on some endpoints and in dollars on others. Decide for this endpoint from the fixture by comparing one item with the public site; store the divisor in `Connectors:DMarket:PriceDivisor` and pin it with a unit test. The host's clock must be synchronised or signatures fail (simply.com controls it; record a clock error in the completion note if a signed request is refused for its timestamp).

**Verify.** First step, before any code, in the official Swagger file: (a) the market-depth path, method, parameters and batch size; (b) response field names; (c) game identifier `a8db`; (d) price unit; (e) rate-limit numbers in the linked help article; (f) whether scoped (read-only) keys exist; (g) whether the buyer pays a fee on top (price basis); (h) terms on display. If the endpoint only works with a key that also permits trading and no read-only scope exists, continue but write that in the completion note for the owner.

**Steps.**
1. Follow C1 to C3. Fixture `market-depth-<date>.json`. If no key is available to the agent, build the fixture from the Swagger example (C3) and say so.
2. C4 values: `BaseAddress: "https://api.dmarket.com/"`, `PollingIntervalSeconds: 1800`, `RateLimit` 1, 1, 1, `MaximumItemsPerCycle: 40000`, `PriceDivisor: <settled>`, `BatchSize: <from Swagger>`, `GameIdentifier: "a8db"`, `AttributionText: "Prices from DMarket"`, `TermsUrl: "https://docs.dmarket.com/v1/swagger.html"`; `Marketplaces:DMarket` `Name: "DMarket"`, `Slug: "dmarket"`, `WebsiteUrl: "https://dmarket.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:DMarket` `IntervalSeconds: 1800`. A pass longer than one step continues from the stored resume cursor at the next `/jobs/run` call.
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

- Phase: 2
- Size: M
- Model: standard
- Provides: connector:CsFloat
- Depends on: ING-003, ING-004, owner:csfloat-api-key
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/CsFloat/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.CsFloat.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/CsFloat/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 2.0 and 2.4; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** CSFloat's lowest "buy now" listing price is fetched for the item list the pipeline supplies, one request per item, within a slow limiter.

**Source facts.** Endpoint `GET https://csfloat.com/api/v1/listings` (the exact path is unverified; parameters verified 2026-12-16 at https://docs.csfloat.com/). Request per item: `?market_hash_name=<name>&sort_by=lowest_price&type=buy_now&limit=1`. Authentication: header `Authorization: <key>` with no prefix; always send it. Secret `Connectors__CsFloat__ApiKey`. No published limit; HTTP 429 when exceeded. Our limiter: 1 request per 3 seconds; one cycle of at most 2,000 items every 7200 seconds. A step of 45 seconds sends about 15 requests, and `/jobs/run` is called every 5 minutes, so a full cycle of 2,000 items takes about 11 hours; the cycle continues from the resume cursor across calls, and the interval is a minimum time between cycle starts. Risk class 2. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true)`.

**Field mapping.** Listing fields `id`, `created_at`, `type`, `price`, `state`, `seller`, `item`. `item.market_hash_name` to `MarketHashName` (if the result list is empty, emit an observation for the requested name with `LowestPrice` null and `Quantity` 0); `price` of the first result to `LowestPrice`; `Quantity` null (the endpoint gives no total); `CurrencyCode` `USD`; `ListingUrl` null. **The `seller` object is personal data: the response records have no `seller` member and fixtures have it removed.**

**Unit pitfalls.** `price` is an integer in United States cents (example `260000`); divide by 100. Confirm in the fixture.

**Verify.** First step: (a) the exact base URL and path; (b) whether anonymous calls work (send the key regardless); (c) names of rate-limit response headers, and honour a "remaining" of 0 by ending the cycle early; (d) whether a total-count header or field exists (then map it to `Quantity`); (e) price in cents; (f) price basis `BuyerPays`; (g) site terms on display. The first result must be checked to have the requested `market_hash_name`; a different name is treated as an empty result.

**Steps.**
1. Follow C1 to C3. Fixtures: `listings-one-result-<date>.json` and `listings-empty-<date>.json`, both without `seller`.
2. C4 values: `BaseAddress: "https://csfloat.com/"`, `PollingIntervalSeconds: 7200`, `RateLimit` 1, 1, 3, `MaximumItemsPerCycle: 2000`, `AttributionText: "Prices from CSFloat"`, `TermsUrl: "https://docs.csfloat.com/"`; `Marketplaces:CsFloat` `Name: "CSFloat"`, `Slug: "csfloat"`, `WebsiteUrl: "https://csfloat.com/"`, `MarketplaceType: "PeerToPeer"`; `Jobs:ConnectorPollingJob:CsFloat` `IntervalSeconds: 7200`.
3. C5 classes: `CsFloatConnector`, `CsFloatResponseParser`, `CsFloatListing`, `CsFloatListingItem`, `CsFloatServiceCollectionExtensions`, `CsFloatConnectorModule`. The connector iterates `context.RequestedMarketHashNames` starting after `context.ResumeCursor` (the cursor is the last completed market hash name), URL-encodes each name, yields one observation per request, and sets `NextResumeCursor` to that name; after the last name the cursor is null. Missing `ApiKey` throws before any request.
4. C7 tests, plus: `AuthorizationHeaderHasNoPrefix`; `EmptyResultGivesNullPriceAndZeroQuantity`; `CentsAreDividedByOneHundred`; `ResumeCursorSkipsCompletedNames`; `NameWithPipeAndSpacesIsUrlEncoded`; `ResultWithAnotherNameIsTreatedAsEmpty`.

**Acceptance.**
- [ ] No type or fixture in the two folders contains the word `seller` except the README sentence saying it is discarded.
- [ ] A unit test pins `260000` to `2600.00` dollars.
- [ ] `README.md` and the completion note list the seven "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** The 48-hour tier for the remaining items (follow-up after permission is asked). Float values and auctions. A bulk endpoint, should CSFloat grant one (new task).

### ING-014 Steam Community Market connector

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:SteamCommunityMarket
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/SteamCommunityMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamCommunityMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/SteamCommunityMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` sections 1.2, 1.3, 2.0, 2.10 and 3; `docs/06-architecture.md` sections 5.1, 5.3 and 5.4; `docs/01-decisions.md` DATA-4, PROD-2; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** The Steam price column is fed by a slow, anonymous crawl of the public search endpoint. The connector is disabled by default and is the first source switched off on a complaint. When it is enabled for display its prices count as one marketplace in the reference price (PROD-2), and no page, index or calculator may depend on it.

**Source facts (endpoint unverified, undocumented).** `GET https://steamcommunity.com/market/search/render/?appid=730&norender=1&start=<offset>&count=100&sort_column=name&sort_dir=asc&currency=1`. No authentication: **never send a cookie, never use a Steam account, never use the Steam Web API key here.** No published limit. Our limiter: 1 request every 15 seconds; one full pass (about 250 to 350 pages) every 21600 seconds at most. A step of 45 seconds fetches about 3 pages and `/jobs/run` is called every 5 minutes, so a pass takes about 7 to 10 hours; it resumes from the cursor across calls. Risk class 3. `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: false)`.

**Endpoints that must not be used.** `priceoverview`, `itemordershistogram`, `pricehistory`, any inventory call, any logged-in endpoint (data sources section 3).

**Field mapping (believed).** `{ "success", "start", "pagesize", "total_count", "results": [ { "hash_name", "sell_listings", "sell_price", "sell_price_text", "asset_description" } ] }`. `hash_name` to `MarketHashName`; `sell_price` to `LowestPrice`; `sell_listings` to `Quantity` (price null when listings are 0); `CurrencyCode` `USD`; other fields null. Never parse `sell_price_text`.

**Unit pitfalls.** `sell_price` is believed to be an integer in cents of the requested currency, and `currency=1` to be United States dollars; divide by 100. The price includes Steam's fees (price basis `BuyerPays`).

**Verify.** By reading one response only, never by probing limits: (a) the response shape; (b) cents; (c) `currency=1` is dollars; (d) `total_count` is stable between pages. The Steam Subscriber Agreement is a known grey area (DATA-4); do not stop for it, but keep `Enabled: false`.

**Steps.**
1. Follow C1 to C3. Fixtures: `search-render-page-<date>.json` (50 results), `search-render-last-page-<date>.json` (fewer results than `count`, `start` plus results equal to `total_count`), `search-render-short-page-<date>.json` (fewer than 100 results before the total).
2. C4 values: `Enabled: false`, `BaseAddress: "https://steamcommunity.com/"`, `PollingIntervalSeconds: 21600` (pass interval), `RateLimit` 1, 1, 15, `IncludeInReferencePrice: true` (PROD-2), `PageSize: 100`, `ResumeAfterTooManyRequestsSeconds: 1800`, `Backoff:InitialPauseSeconds: 1800`, `AttributionText: "Steam Community Market prices. Not affiliated with Valve Corporation."`, `TermsUrl: "https://store.steampowered.com/agreement"`; `Marketplaces:SteamCommunityMarket` `Name: "Steam Community Market"`, `Slug: "steam-community-market"`, `WebsiteUrl: "https://steamcommunity.com/market/"`, `MarketplaceType: "CommunityMarket"`, `Fees:FeeModel: "SteamExact"`, `Fees:SellerFeePercent: 15`; `Jobs:ConnectorPollingJob:SteamCommunityMarket` `IntervalSeconds: 300` (every call continues the pass; the pass interval is `PollingIntervalSeconds`).
3. C5 classes: `SteamCommunityMarketConnector`, `SteamCommunityMarketOptions` (adds `PageSize`, `ResumeAfterTooManyRequestsSeconds`), `SteamCommunityMarketResponseParser`, `SteamCommunityMarketSearchResult`, `SteamCommunityMarketServiceCollectionExtensions`, `SteamCommunityMarketConnectorModule`.
4. Pass logic. The resume cursor is the text `<offset>|<pass start time in ISO 8601>`. With a null cursor, start a pass at offset 0. With a cursor whose offset is below the total, continue from that offset. When a pass finishes, the cursor becomes `done|<pass start time>`; while the pass start time is less than `PollingIntervalSeconds` old, `FetchAsync` yields nothing and sends nothing. Every yielded observation carries the cursor for the next page. A page with fewer than `PageSize` results before `total_count` is requested once more and then accepted. On HTTP 429 the enumeration ends (the shared handler pauses for 1800 seconds) and the next run resumes from the same offset. `success` false ends the run the same way.
5. C7 tests, plus: `NoCookieHeaderIsEverSent`; `PassResumesFromTheCursorOffset`; `FinishedPassYieldsNothingUntilTheIntervalHasPassed`; `ShortPageIsRetriedOnceThenAccepted`; `TooManyRequestsEndsTheRunAndKeepsTheOffset`; `CentsAreDividedByOneHundred`; `FragmentHasEnabledFalseAndIncludeInReferencePriceTrue`.

**Acceptance.**
- [ ] The fragment has `Enabled: false`, `DisplayEnabled: true` and `IncludeInReferencePrice: true`; the README states that setting `DisplayEnabled` to false removes Steam from pages and from the reference price.
- [ ] No request in any test carries a `Cookie` header.
- [ ] The folder contains no reference to `priceoverview`, `itemordershistogram` or `pricehistory` outside the README's "not used" list.
- [ ] `README.md` and the completion note list the four "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Enabling the connector (an owner decision after re-reading the Steam Subscriber Agreement). Steam Web API features (ACC). Inventory reads.

### ING-015 Marketplace and index configuration sync job

- Phase: 0
- Size: M
- Model: standard
- Provides: job:MarketplaceConfigurationSyncJob
- Depends on: milestone:skeleton, ING-002, ING-029, contract:DatabaseFixture, table:marketplaces-and-prices, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/MarketplaceConfigurationSyncJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.MarketplaceConfigurationSyncJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/MarketplaceConfigurationSyncJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `MarketplaceConfigurationSyncJob`) and 8; `docs/07-data-model.md` sections 2.2 (`marketplaces`, `currencies`) and 2.3 (`indexes`); `docs/01-decisions.md` PROD-2; this file, "Rules for every task in this file"

**Goal.** The `marketplaces` and `indexes` rows always mirror configuration, so a connector fragment or an index definition is enough to create its row and a kill switch reaches the database without a deployment.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:MarketplaceConfigurationSyncJob` with `IntervalSeconds` 60 and `RunAtStartup` true (architecture section 4.2: at the first call, then at every `/jobs/run` call, which makes both switches of data sources section 1.2 rule 4 take effect within about 5 minutes of a publish).
2. For every `Marketplaces:<Name>` section: upsert `marketplaces` by `connector_name`. From configuration on every run: `slug`, `name`, `website_url`, `marketplace_type`, `quote_currency_identifier` (looked up by `QuoteCurrencyCode`), `is_enabled` (`Connectors:<Name>:Enabled`), `is_displayed` (`DisplayEnabled`), `includes_in_reference_price` (`IncludeInReferencePrice`). On insert only: `allows_api_redistribution` 0, `permission_status` `NotAsked`, `sort_order` = highest existing plus 1. Rows without a configuration section are left untouched.
3. For every `Indexes:Definitions:<IndexSlug>`: upsert `indexes` by `configuration_key` (`slug` = the key, `name`, `game_identifier`, `base_value`, `base_date`). On insert only: `divisor` 1, `status` `Draft`. A definition with an empty `BaseDateUtc` is skipped and logged, except when `Weighting` is `DirectValue`: that one is inserted with `base_date` = today, `base_value` 0, `status` `Live`. Never overwrite `divisor`, `status`, `current_value` or `previous_close_value`.
4. When `is_displayed` of a row changed, write the tag of that marketplace with `purgesEdge` true through `ICacheInvalidationEventWriter`.
5. Configuration errors (a `Marketplaces` section without its `Connectors` section, unknown currency or game, duplicate slug, unknown `MarketplaceType`): log at `Critical` naming the key and call `IHostApplicationLifetime.StopApplication()`; write nothing.
6. Rule 13 tests, plus: insert, update of a switch, untouched owner columns (`permission_status`, `sort_order`), skipped definition without base date, `DirectValue` definition, each configuration error stops the host.

**Acceptance.**
- [ ] With the sample fragments of four connectors the job creates four rows; a second run changes no row.
- [ ] Setting `Connectors:Skinport:DisplayEnabled` to false updates `is_displayed` and writes one edge-purging event.
- [ ] `permission_status` set by hand survives a run.
- [ ] Rule 9 commands pass.

**Out of scope.** Fees (read from configuration by `contract:IMarketplaceFeeScheduleProvider`, never stored). Index constituents (ING-036). Removing a marketplace row.

### ING-016 Variant matcher and unmatched-name report

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IVariantMatcher
- Depends on: milestone:skeleton, ING-002, contract:DatabaseFixture, table:catalogue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Matching/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Matching/`
- Read first: `docs/06-architecture.md` section 5.2 (step 3); `docs/07-data-model.md` section 2.1 (`item_variants`, `marketplace_variant_mappings`); `docs/08-data-sources-and-compliance.md` section 2.0; this file, "Rules for every task in this file"

**Goal.** Observations are matched to catalogue variants by exact market hash name, then by the marketplace's own identifier; names that match nothing are counted and reported, never created.

**Steps.**
1. `IVariantMatcher.cs`: `Task<VariantMatchIndex> LoadAsync(short gameIdentifier, short marketplaceIdentifier, CancellationToken cancellationToken)`.
2. `VariantMatchIndex.cs`: built from two queries (all `item_variants` of the game with a non-null `market_hash_name`; all `marketplace_variant_mappings` of the marketplace). `bool TryMatch(string marketHashName, string? externalItemIdentifier, out int variantIdentifier)`: dictionary lookup with `StringComparer.Ordinal` on the name exactly as received (no trimming, no case folding), then on the external identifier.
3. `UnmatchedNameReport.cs`: `Add(string marketHashName)`, `int Count` (distinct names), `IReadOnlyList<string> Sample` (the first `ConnectorPolling:UnmatchedNamesLogged`, default 20, in arrival order). `void Log(ILogger logger, string connectorName)` writes one `Warning` line with the count and the sample when the count is above zero.
4. `VariantMatcher.cs` (scoped), `VariantMatchingServiceCollectionExtensions.cs` (`AddVariantMatching`), `VariantMatchingModule.cs`. The option `UnmatchedNamesLogged` is bound here from section `ConnectorPolling`; its default lives in the options class (the fragment is ING-019).
5. Tests: exact match; different case does not match; a name with `★` and `™` matches byte for byte; mapping match by external identifier; unmatched names counted once per distinct name; the sample stops at 20; integration test against the sample data set (`AK-47 | Redline (Field-Tested)` matches).

**Acceptance.**
- [ ] `LoadAsync` runs exactly two SQL statements (test).
- [ ] No code path inserts into `items`, `item_variants` or `marketplace_variant_mappings`.
- [ ] Rule 9 commands pass.

**Out of scope.** Filling `marketplace_variant_mappings` (a data task per source that needs it). Fuzzy matching (never).

### ING-017 Change detection and observation writer

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:IObservationChangeWriter
- Depends on: milestone:skeleton, ING-002, contract:IPriceObservationWriter, contract:IMarketplaceListingSummaryWriter, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Writing/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Writing/`
- Read first: `docs/06-architecture.md` sections 2.4 and 5.2 (steps 2 and 4 to 7); `docs/07-data-model.md` sections 2.2 (`marketplace_listing_summaries`, `price_observations`, `reference_prices`, `exchange_rates`) and 3 ("Write rule"); `docs/01-decisions.md` DATA-2, PROD-4; this file, "Rules for every task in this file"

**Goal.** One service turns the matched observations of one poll into dollar prices, rejects outliers, writes only what changed and marks delistings, so storage follows DATA-2 and a repeated poll is harmless.

**Steps.**
1. `MatchedObservation.cs`: `record MatchedObservation(int VariantIdentifier, MarketplaceObservation Observation)`. `PollBatch.cs`: `record PollBatch(short MarketplaceIdentifier, string ConnectorName, IReadOnlyList<MatchedObservation> Observations, bool IsCompleteSnapshot, DateTime PollStartedAtUtc)`. `PollWriteResult.cs`: `record PollWriteResult(int Seen, int Changed, int Rejected, int Unconvertible, int Delisted)`.
2. `IObservationChangeWriter.cs`: `Task<PollWriteResult> WriteAsync(PollBatch batch, CancellationToken cancellationToken)`; implementation `ObservationChangeWriter.cs` (scoped), registration `AddObservationChangeWriter`, `ObservationChangeWriterModule.cs`.
3. Order of work: (a) load the marketplace's summaries into a dictionary by variant; (b) load the newest `exchange_rates` row per currency and the `reference_prices.price` of the variants in the batch; (c) convert: a price whose `CurrencyCode` is not `USD` is divided by `units_per_united_states_dollar`; no rate means the row is dropped and counted as `Unconvertible`; (d) outlier rule of PROD-4: with a non-null reference price, reject a price above reference × `Ingestion:OutlierRejectionFactor` (10) or below reference ÷ that factor; a rejected row is not written, its summary keeps every previous value including `last_seen_at_utc`, and the first 20 are logged with connector, market hash name, price and reference price; (e) a row is changed when the variant has no summary or price or quantity differs; (f) changed rows go to `IPriceObservationWriter` (duplicates ignored) with `observed_at_utc` cut to whole seconds; every accepted row goes to `IMarketplaceListingSummaryWriter` (all columns for changed rows, `last_seen_at_utc` only for unchanged rows); (g) when `IsCompleteSnapshot` is true, each summary with a non-null price or a quantity above 0 that is absent from the batch gets one observation `price NULL, quantity 0` at `PollStartedAtUtc` and its summary is set to that state.
4. Prices are rounded to 4 decimals before comparison. The option `OutlierRejectionFactor` (`[Range(1.01, 1000)]`) is bound from section `Ingestion`.
5. Unit tests for the pure part (`ObservationChangeDetector`, static: inputs summaries, rates, reference prices, batch; output rows to write): one test per lettered rule, including "no reference price accepts every price" and "exactly 10 times is accepted". Integration tests: first poll writes all; identical second poll writes no observation and moves `last_seen_at_utc`; changed quantity writes one row; delisting row; euro price converted; duplicate key ignored.

**Acceptance.**
- [ ] An identical second poll adds zero rows to `price_observations` (integration test).
- [ ] A price 11 times the reference price is rejected and counted; the summary row is unchanged (test).
- [ ] No SQL text for the two tables exists in this folder when the DAT writers cover the operation (rule 4).
- [ ] Rule 9 commands pass.

**Out of scope.** Matching (ING-016). `connector_health` (ING-018). The reference price rule with factor 2 (ING-030).

### ING-018 Connector health recorder

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:IConnectorHealthRecorder
- Depends on: milestone:skeleton, ING-003, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Health/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Health/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `ConnectorPollingJob`), 5.2 (step 8) and 9.7; `docs/07-data-model.md` section 2.6 (`connector_health`); this file, "Rules for every task in this file"

**Goal.** Every poll, successful or not, leaves one current row per connector in `connector_health`, which monitoring (ING-048) and the resume logic of slow connectors read.

**Steps.**
1. `ConnectorPollOutcome.cs`: `record ConnectorPollOutcome(string ConnectorName, DateTime AttemptedAtUtc, bool Succeeded, int? StatusCode, string? Error, int FetchedCount, int MatchedCount, int UnmatchedCount, int ChangedCount, int RejectedCount, string? ResumeCursor)`.
2. `IConnectorHealthRecorder.cs`: `Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken)` and `Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken)`.
3. `ConnectorHealthRecorder.cs`: one `INSERT … ON DUPLICATE KEY UPDATE` by `connector_name`. Success: sets `last_attempt_at_utc`, `last_success_at_utc`, the five counts, `consecutive_failure_count` 0, `last_error` null. Failure: sets `last_attempt_at_utc`, `last_status_code`, `last_error` (cut to 500 characters, with any query string removed from URLs), `consecutive_failure_count` plus 1; the counts and `last_success_at_utc` keep their values. Both set `resume_cursor` to the outcome's value when it is not null, and `circuit_state` to `Paused` when `ConnectorPauseRegistry.IsPaused(connectorName, …)` is true, otherwise `Closed`.
4. Registration `AddConnectorHealthRecorder`, `ConnectorHealthRecorderModule.cs`.
5. Tests (integration): first success inserts; failure after success keeps `last_success_at_utc` and counts; three failures give `consecutive_failure_count` 3; success resets it; a key in a URL of the error text is not stored; cursor round trip; `Paused` state.

**Acceptance.**
- [ ] The SQL names exactly the columns of data model section 2.6.
- [ ] `last_error` never contains the text after `?` of a URL (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Alert thresholds (ING-048). Persisting the pause itself (accepted in ING-003).

### ING-019 Connector polling job source and kill switch

- Phase: 0
- Size: M
- Model: senior
- Provides: job:ConnectorPollingJob
- Depends on: ING-016, ING-017, ING-018, contract:DatabaseFixture, table:catalogue, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Polling/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ConnectorPollingJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Polling/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1, 4.2 (row `ConnectorPollingJob`), 5.1 and 5.2; `docs/08-data-sources-and-compliance.md` section 1.2; `docs/01-decisions.md` DATA-4; this file, "Rules for every task in this file"

**Goal.** One background job per registered connector, named `ConnectorPollingJob:<ConnectorName>`, runs the pipeline of architecture section 5.2 end to end.

**Steps.**
1. `ConnectorPollingJobSource.cs` implements `IBackgroundJobSource`: `CreateJobs()` returns one `ConnectorPollingJob` per `IMarketplaceConnector` service. Register with `AddBackgroundJobSource<ConnectorPollingJobSource>()` in `ConnectorPollingJobServiceCollectionExtensions.cs` and `ConnectorPollingJobModule.cs`. The schedule sections already exist in the connector fragments (connector procedure C4).
2. Fragment: `ConnectorPolling` with `DefaultGameSlug` `cs2` and `UnmatchedNamesLogged` 20. Options class `ConnectorPollingOptions`.
3. `ConnectorPollingJob.cs`, `Name` = `ConnectorPollingJob:<ConnectorName>`. Each run: (a) read `ConnectorOptions` with `IOptionsMonitor`; when `Enabled` is false return `JobStepResult.Completed(0, 0, "disabled")` and send, write and record nothing (kill switch); (b) load the game and the `marketplaces` row by `connector_name`; a missing row is an error naming `MarketplaceConfigurationSyncJob`; (c) build `ConnectorFetchContext`: `RequestedMarketHashNames` is empty unless `Capabilities.RequiresItemList`, then the `MaximumItemsPerCycle` variants with the highest `reference_prices.listed_value` (variants without a reference price last, by identifier); `ResumeCursor` from `IConnectorHealthRecorder`; (d) enumerate `FetchAsync`, drop observations that fail `MarketplaceObservationValidator`, match the rest (ING-016); stop enumerating when the step budget of the run (`Jobs:StepBudgetSeconds`, TECH-4) is used up, so a connector with a resume cursor continues from it at the next `/jobs/run` call, and a complete-snapshot connector whose fetch did not finish counts as a failed enumeration under step 4; (e) call `IObservationChangeWriter` with `IsCompleteSnapshot` = capability and the enumeration ended without exception; (f) record the outcome (ING-018) with the last non-null `NextResumeCursor`; (g) log fetched, matched, unmatched, changed, rejected and the HTTP status.
4. Failure rule: when the enumeration throws, a connector with `ReturnsCompleteSnapshot` true writes nothing; a connector without it writes the observations received before the failure and stores the cursor. In both cases the outcome is recorded as failed and the exception is rethrown so the runner records `Failed`. `ConnectorPausedException` is recorded with its status code and returned as `JobStepResult.Completed(0, 1, "paused until <time>")` without rethrowing.
5. Tests with fake connectors defined in the test folder: disabled sends nothing and writes no health row; complete snapshot happy path; failed complete snapshot writes no observation; partial run of a cursor connector writes its rows and the cursor; the item list is ordered by listed value and cut to `MaximumItemsPerCycle`; an invalid observation is dropped; missing marketplace row fails with the job name in the message; two registered connectors give two jobs with distinct names.

**Acceptance.**
- [ ] `CreateJobs()` returns one job per connector, and every name has a `Jobs:ConnectorPollingJob:<ConnectorName>` section in the shipped fragments (test that loads all fragments).
- [ ] With `Enabled` false the fake connector's `FetchAsync` is never called.
- [ ] Rule 9 commands pass.

**Out of scope.** The 48-hour tier of CSFloat. Switching real connectors on (ING-028).

### ING-020 Catalogue import job: rarities, categories, items, variants, slugs

- Phase: 0
- Size: L
- Model: senior
- Provides: job:CatalogueImportJob
- Depends on: milestone:skeleton, connector:ByMykelCatalogue, ING-059, ING-029, contract:ISlugAllocator, contract:SlugGenerator, contract:VariantDimensions, contract:DatabaseFixture, table:catalogue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.CatalogueImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/CatalogueImportJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `CatalogueImportJob`); `docs/07-data-model.md` sections 2.1, 4 and 5; `docs/08-data-sources-and-compliance.md` section 2.1; `docs/01-decisions.md` URL-2, URL-5; this file, "Rules for every task in this file"

**Goal.** The Counter-Strike 2 catalogue (rarities, categories, items, variants and their slugs) is created and kept current from the catalogue source, without ever deleting a row or changing a slug.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:CatalogueImportJob` with `IntervalSeconds` 21600; `CatalogueImport:GameSlug` `cs2`. The first `/jobs/run` call after a publish runs it when `items` is empty ("at start when `items` is empty"). The first full import is larger than one step: the job saves the finished import step and the last written batch in `job_state` and resumes from that saved state at the next call, and it fetches the snapshot again only when the saved content hash differs.
2. `ICatalogueImportStep.cs`: `int Order { get; }` and `Task<CatalogueImportCounts> ExecuteAsync(CounterStrike2CatalogueSnapshot snapshot, CatalogueImportContext context, CancellationToken cancellationToken)`; `CatalogueImportCounts(string TableName, int Added, int Changed, int Unchanged)`; `CatalogueImportContext(short GameIdentifier, bool WasCatalogueEmptyAtStart, DateTime NowUtc)`. The job gets the snapshot from `ICounterStrike2CatalogueSource`, then runs every registered step in `Order`, each in its own transaction, and logs the counts per table.
3. Shrink guard before any step: when the snapshot has more than `Connectors:ByMykelCatalogue:MaximumShrinkPercent` (2) percent fewer skins than `items` rows of the classes `WeaponSkin`, `Knife` and `Gloves`, throw `CatalogueShrinkException`; nothing is written.
4. Step 100 `RarityImportStep`: upsert `rarities` by `(game_identifier, rarity_key)`.
5. Step 200 `CategoryImportStep`: top-level categories from the source's weapon category, second level per weapon (`rifles`, `rifles/ak-47`); one top-level category per simple class (`stickers`, `agents`, `charms`, `patches`, `music-kits`, `graffiti`, `keys`). Slugs through `SlugGenerator`. Containers get no category. A top-level slug on the reserved list of data model section 4 is an error.
6. Step 300 `ItemImportStep`: upsert `items` by `(game_identifier, source_key)`. Insert: slug from `ISlugAllocator` in the same transaction, class (`Knife` and `Gloves` by category, `Container` for crates, else by the source), category, rarity, name, description, `image_source_url`, `released_on`, `status` `Active`, attributes. Update: only columns whose value differs, never `slug` or `source_key`. Items missing from the snapshot are not touched.
7. Step 400 `VariantImportStep`: upsert `item_variants` by `(game_identifier, market_hash_name)`, or by `(item_identifier, slug)` when the name is null. Label = optional `StatTrak` or `Souvenir` followed by the exterior name; slug = `SlugGenerator` of the label; an item with one variant gets slug `standard`. `sort_order`: normal, StatTrak, Souvenir, each from Factory New to Battle-Scarred. Attributes through the DAT-003 records. Set `items.default_variant_identifier` when null (normal Field-Tested, else the lowest `sort_order`) and refresh `item_categories.item_count`.
8. When any step added a row, write the catalogue tag of the game with `purgesEdge` true.
9. Tests with a fake source and source keys prefixed `test-`: first import creates everything; second import reports only `Unchanged`; a renamed item keeps its slug; a vanished item stays; a 3 percent shrink aborts; a variant with a null market hash name is stored; two items with the same name get `-2` on the second slug.

**Acceptance.**
- [ ] No `DELETE` statement and no slug update exists in the folder.
- [ ] A second run with the same snapshot changes no row (rule 13).
- [ ] The shrink guard leaves the tables untouched (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Containers, collections and release detection (ING-021). `page_index_states` rows (ING-040). Images (hot-linked, data sources section 2.2). Deliberate renames (a data task using `ISlugAllocator`).

### ING-021 Catalogue import job: containers, contents, odds, collections

- Phase: 0
- Size: M
- Model: standard
- Provides: job:CatalogueImportJob-containers
- Depends on: ING-020, contract:ISlugAllocator, contract:DatabaseFixture, table:catalogue, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/CatalogueImportJobContainers/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/CatalogueImportJobContainers/`
- Read first: `docs/06-architecture.md` section 4.2 (row `CatalogueImportJob`); `docs/07-data-model.md` sections 2.1 (`containers` to `collection_items`), 2.4 (`game_updates`, `game_update_entities`) and 5; `docs/02-product-specification.md` section 4.1; this file, "Rules for every task in this file"

**Goal.** Cases, capsules, their contents and odds, and collections are imported by three further steps of `CatalogueImportJob`, and a newly appeared case or collection is recorded as a game update for the release-day procedure.

**Steps.**
1. Step 500 `ContainerImportStep` (`ICatalogueImportStep`): upsert `containers` by `item_identifier` (`container_type` from the source type: `Case`, `Capsule`, `Package`, `Terminal`; `key_item_identifier` when the source names the key). Insert missing `container_contents` rows (`rarity_identifier` from the item, `is_special_item` from the source's rare list). For containers of type `Case`, upsert `container_rarity_odds` from `ContainerRarityOddsFile` (ING-005) with its `sourceUrl`.
2. Step 600 `CollectionImportStep`: upsert `collections` by `(game_identifier, source_key)` with a slug from `ISlugAllocator` on insert; insert missing `collection_items`.
3. Step 700 `ReleaseDetectionStep`: only when `WasCatalogueEmptyAtStart` is false. For each container or collection inserted in this run: upsert `game_updates` by `(game_identifier, 'CatalogueImport', source_key)` with `update_type` `ContainerRelease` or `CollectionRelease`, `title` = the name, a slug from `ISlugAllocator` (scope `game:<identifier>:update`), `published_at_utc` and `detected_at_utc` = now, `status` `Detected`; insert `game_update_entities` for the entity and each of its items.
4. Register the three steps in `CatalogueContainerImportServiceCollectionExtensions.cs` and `CatalogueContainerImportModule.cs`. Nothing in `Jobs/CatalogueImportJob/` is edited.
5. Tests: contents and odds of one case; odds sum to 1 within 0.0001; the first import of an empty catalogue creates no `game_updates` row; a case added in a later import creates one row and its entity rows; a second run adds nothing.

**Acceptance.**
- [ ] Odds values are read from the file, not written in code.
- [ ] Release detection is keyed so that a rerun creates no second `game_updates` row (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Expected value (ING-034). Drafting the release page (GRO, CNT). Admitting release-day pages to a cohort (ING-050).

### ING-022 Exchange-rate import jobs

- Phase: 1
- Size: S
- Model: standard
- Provides: job:ExchangeRateImportJob, job:ExchangeRateSecondImportJob
- Depends on: milestone:skeleton, connector:EuropeanCentralBank, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ExchangeRateImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ExchangeRateImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ExchangeRateImportJob/`
- Read first: `docs/06-architecture.md` section 4.2 (rows `ExchangeRateImportJob`, `ExchangeRateSecondImportJob`); `docs/07-data-model.md` section 2.2 (`currencies`, `exchange_rates`); `docs/08-data-sources-and-compliance.md` section 2.11; `docs/01-decisions.md` DATA-7; this file, "Rules for every task in this file"

**Goal.** `exchange_rates` holds one dollar-based rate per currency and day from the European Central Bank file, fetched at 15:30 and again at 17:30 Coordinated Universal Time.

**Steps.**
1. `ExchangeRateImportJob.cs` (not sealed; `Name` is virtual and returns `ExchangeRateImportJob`) and `ExchangeRateSecondImportJob.cs` (a subclass that only overrides `Name`), both registered with `AddBackgroundJob`. Other rule 3 files once.
2. Fragment: `Jobs:ExchangeRateImportJob` with `DailyAtUtc` `15:30`, `RunAtStartup` true; `Jobs:ExchangeRateSecondImportJob` with `DailyAtUtc` `17:30`; `ExchangeRates:MaximumAgeDays` 4.
3. Run: when `Connectors:EuropeanCentralBank:Enabled` is false return `JobStepResult.Completed(0, 0, "disabled")`. When `exchange_rates` is empty call `GetLast90DaysAsync`, otherwise `GetLatestAsync`. For each date: `units_per_united_states_dollar` = `UnitsPerEuro(currency) ÷ UnitsPerEuro(USD)`; the dollar is 1; skip a date without a dollar rate and currencies absent from `currencies`. Upsert by `(currency_identifier, rate_date)` with `source_name` `EuropeanCentralBank` and `imported_at_utc`.
4. After writing, when the newest `rate_date` is older than `MaximumAgeDays`, throw so the run is `Failed` (the stored rates stay in use). Log the rate date and whether any row changed.
5. Tests: euro and krone values computed from a fixture-like list; empty table loads 90 days; second run is a no-operation; disabled sends nothing; a 5-day-old newest rate fails after writing; both job names resolve.

**Acceptance.**
- [ ] The value for `EUR` equals 1 ÷ the dollar rate of the same date (test).
- [ ] Both `Jobs:` sections exist and each sets exactly one schedule key.
- [ ] Rule 9 commands pass.

**Out of scope.** Converting prices (ING-017, and the client script of the currency selector). Roubles (no rate exists).

### ING-024 Hourly rollup job

- Phase: 0
- Size: M
- Model: standard
- Provides: job:HourlyRollupJob
- Depends on: milestone:skeleton, contract:IHourlyRollupWriter, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/HourlyRollupJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.HourlyRollupJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/HourlyRollupJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `HourlyRollupJob`); `docs/07-data-model.md` sections 2.2 (`price_rollups_hourly`, `reference_prices`, `reference_price_hourly`) and 3 ("Hourly rollup"); this file, "Rules for every task in this file"

**Goal.** Raw observations become hourly rows every 10 minutes, and the hour's reference price is archived, so history survives the 14-day raw retention.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:HourlyRollupJob` with `IntervalSeconds` 600.
2. `HourlyRollupRecomputer.cs` (public, scoped): `Task<int> RecomputeAsync(DateTime fromHourUtc, DateTime toHourUtc, CancellationToken cancellationToken)` calls `IHourlyRollupWriter` for every hour bucket in the range. The job calls it from `PreviousSuccessStartedAtUtc` minus 1 hour (floored to the hour; on the first run from now minus `Retention:RawObservationDays`) to the current hour.
3. `reference_price_hourly`: for the current hour bucket only, upsert one row per variant whose `reference_prices.price_changed_at_utc` lies in the bucket (`price`, `marketplace_count`, `total_quantity`). If `IHourlyRollupWriter` already does this, call it and write no SQL here. Past buckets of this table cannot be rebuilt and are never touched.
4. Log buckets and rows. Rule 13 tests, plus: open, high, low, close and count of one series against hand-computed values; an hour whose last observation is a delisting has a null close; an hour without observations has no row; a late observation in the previous hour is picked up by the next run; the reference price row appears only when the price changed in the hour.

**Acceptance.**
- [ ] Running the job twice over the sample data leaves `price_rollups_hourly` identical (checksum in the test).
- [ ] `HourlyRollupRecomputer` is public and usable without the job (used by ING-047).
- [ ] Rule 9 commands pass.

**Out of scope.** The rollup SQL (DAT-027). Daily rows (ING-025).

### ING-025 Daily rollup job

- Phase: 0
- Size: M
- Model: standard
- Provides: job:DailyRollupJob
- Depends on: ING-024, contract:IDailyRollupWriter, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/DailyRollupJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DailyRollupJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/DailyRollupJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `DailyRollupJob`); `docs/07-data-model.md` sections 2.2 (`price_rollups_daily`, `reference_price_hourly`, `reference_price_daily`) and 3 ("Daily rollup"); `docs/01-decisions.md` PROD-3; this file, "Rules for every task in this file"

**Goal.** Hourly rows become daily rows every hour for the current and previous day, and `reference_price_daily` gets one row per priced variant per day, which every chart, index and gate reads.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:DailyRollupJob` with `IntervalSeconds` 3600.
2. `DailyRollupRecomputer.cs` (public, scoped): `Task<int> RecomputeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)`. Per date: call `IDailyRollupWriter`, then upsert `reference_price_daily` as in step 3. The job calls it for yesterday and today.
3. `reference_price_daily` for date D, per variant, by upsert on `(variant_identifier, price_date)`: `close_price` = the last `reference_price_hourly.price` with a bucket inside D, else the close of D minus 1 (carried forward; no row when the variant never had a price); `open_price` = the close of D minus 1, else the first hourly price of D; `high_price` and `low_price` = extremes of the hourly prices of D and the open; `marketplace_count` and `total_quantity` from the last hourly row of D, else carried forward; `listed_value` = `reference_prices.listed_value` when D is today, otherwise the stored value is kept (on insert: carried forward). If `IDailyRollupWriter` already writes this table, call it instead.
4. Rule 13 tests, plus: daily open, high, low, close against hand-computed values; a day without change carries the close forward; a variant without any price has no row; yesterday is recomputed after a late hourly row; `listed_value` of yesterday is not overwritten.

**Acceptance.**
- [ ] After a run every variant with a reference price has a row for today and yesterday.
- [ ] `DailyRollupRecomputer` is public (used by ING-036 and ING-047).
- [ ] Rule 9 commands pass.

**Out of scope.** The sitemap `lastmod` value (ING-042). Index closes (ING-036).

### ING-026 Data retention job

- Phase: 0
- Size: M
- Model: standard
- Provides: job:DataRetentionJob, contract:IRetentionRule
- Depends on: milestone:skeleton, contract:IRetentionDeleter, contract:DatabaseFixture, table:marketplaces-and-prices, table:indexes-movers-capitalisation, table:urls-indexation-search-content, table:accounts-and-retention-features, table:money-api-operations
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/DataRetentionJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DataRetentionJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/DataRetentionJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `DataRetentionJob` and "Removed jobs") and 8 (`Retention:*`); `docs/07-data-model.md` sections 3 (retention), 2.3 (`index_values`, `market_capitalisation_snapshots`), 2.5 (`alert_events`, `notification_outbox`, `notification_throttle_counters`, `inventory_imports`, `newsletter_subscriptions`) and 2.6; `docs/08-data-sources-and-compliance.md` section 8.1; this file, "Rules for every task in this file"

**Goal.** Rows past their retention period, including the raw and hourly price tables of DATA-2, are deleted nightly in small batches, one rule class per table, so other workstreams can add a rule without editing this job. There is no table partitioning (TECH-3); this job is the whole retention mechanism.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:DataRetentionJob` with `DailyAtUtc` `03:30`; section `Retention` with every key and default of architecture section 8 (including `RawObservationDays` 14, `HourlyRollupDays` 90 and `DeleteBatchSize` 10000), plus `CacheInvalidationEventDays` 1.
2. `IRetentionRule.cs`: `string TableName { get; }` and `Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)` (one `DELETE … LIMIT @batchSize`; returns rows deleted). The job runs every registered rule batch by batch until it returns 0, and logs the total per table. When `Jobs:StepBudgetSeconds` is used up it saves the current rule in `job_state` and resumes from that saved state at the next `/jobs/run` call, until every rule has returned 0 for the day. A failing rule is logged and counted in `FailedCount`; the others still run.
3. Rules, one class each in `Rules/`: `price_observations` by `observed_at_utc` (`RawObservationDays`), `price_rollups_hourly` and `reference_price_hourly` by their hour bucket (`HourlyRollupDays`), each calling `IRetentionDeleter` (DAT-029) and writing no SQL of its own; `job_runs` by `started_at_utc` (`JobRunDays`); `cache_invalidation_events` by `created_at_utc`; `index_values` with `granularity = 'Hourly'` and `market_capitalisation_snapshots` with `is_daily_close = 0`, both by `HourlyRollupDays`; `alert_events` by `trigger_bucket_utc` (`AlertEventDays`); `affiliate_clicks` by `clicked_at_utc`; `notification_outbox` rows in `Sent`, `Failed` or `Cancelled` by `created_at_utc`; `billing_webhook_events` processed rows by `created_at_utc`; `account_deletions` by `deleted_at_utc`; `notification_throttle_counters` and `export_usage_counters` by `usage_date`; `inventory_imports` where `expires_at_utc` is past; `newsletter_subscriptions` exactly as data model section 2.5 and data sources section 8.1 state for unconfirmed and long-unsubscribed rows (`NewsletterConsentProofDays`).
4. Tests: one integration test per rule (an old row goes, a young row stays); batches of 2 delete 5 rows in three calls; a throwing rule does not stop the next; daily index values and daily capitalisation closes are never deleted.

**Acceptance.**
- [ ] No rule deletes from `price_rollups_daily`, `reference_price_daily`, `index_values` daily rows or `link_graph_reports`.
- [ ] Every period is read from `Retention:*`.
- [ ] Rule 9 commands pass.

**Out of scope.** The batched delete statements of the price tables (DAT-029). Deleting users (workstream ACC).

### ING-028 Launch connector switch-on and pipeline proof

- Phase: 0
- Size: M
- Model: senior
- Provides: milestone:prices-flowing
- Depends on: ING-006, ING-007, ING-014, ING-015, ING-019, ING-021, ING-024, ING-025, ING-026
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/PipelineProof/`, `site/src/VirtualEconomyIndex.Worker/Jobs/README.md`
- Read first: `docs/06-architecture.md` sections 4.2, 5.2 and 9.1; `docs/08-data-sources-and-compliance.md` sections 1.2 and 1.3; `docs/01-decisions.md` DATA-1, DATA-4; `docs/tasks/README.md` (milestone table); this file, "Rules for every task in this file"

**Goal.** One integration test proves the whole phase 0 pipeline from catalogue to daily rollup with three connectors, and a short operator checklist says how to switch the real connectors on. This task provides `milestone:prices-flowing`.

**Steps.**
1. `PricesFlowingTests.cs` (integration, `DatabaseFixture` reset to reference data only, `FakeTimeProvider`): register three fake connectors `ProofAlpha`, `ProofBeta`, `ProofGamma` with complete in-memory configuration sections, and a fake catalogue source with 5 skins and 12 variants. Run in this order through the real job classes: `MarketplaceConfigurationSyncJob`, `CatalogueImportJob`, the three polling jobs, the three polling jobs again 10 minutes later with one price changed and one item gone, `HourlyRollupJob`, `DailyRollupJob`, `DataRetentionJob`.
2. Assert: 3 `marketplaces` rows; 12 variants with slugs; after the first polls 36 observations and 36 summaries; after the second polls exactly 6 more observations (3 changes, 3 delistings); 3 `connector_health` rows with `consecutive_failure_count` 0; hourly and daily rollup rows for every series; one unmatched name counted; `DataRetentionJob` deletes nothing younger than 14 days.
3. `Jobs/README.md`, at most 60 lines: the phase 0 jobs and their order at first start; how an operator switches a connector on and off (set `Connectors:<Name>:Enabled` in the connector's fragment, or the GitHub secret or variable the publish workflow writes into `web.config`, then merge or re-run the publish workflow; the change is live within minutes, HOST-5); the three SQL statements that show health (`connector_health`, newest `job_runs` per job, fresh summaries per marketplace); the rule that `SteamCommunityMarket` stays off until the owner has re-read the Steam Subscriber Agreement (DATA-4).
4. In the completion note list, per phase 0 connector task (ING-006, ING-007, ING-014), whether its connector was built and whether its fixture is a live response.

**Acceptance.**
- [ ] `PricesFlowingTests` passes without any network access.
- [ ] ING-006, ING-007 and ING-014 ended with a built connector (completion note).
- [ ] `Jobs/README.md` names the kill switch key for every launch connector.
- [ ] Rule 9 commands pass.

**Out of scope.** Switching connectors on in production: that is an operator action after `milestone:production-live`, recorded under "Follow-up needed"; it is not part of acceptance (README rule 6). Reference prices and everything after them (phase 1). The phase 1 connectors ING-008 to ING-010 and exchange rates (ING-022).

### ING-029 Cache invalidation event writer

- Phase: 0
- Size: S
- Model: fast
- Provides: contract:ICacheInvalidationEventWriter
- Depends on: milestone:skeleton, contract:ICachedQuery, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Shared/CacheInvalidation/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Shared/CacheInvalidation/`
- Read first: `docs/06-architecture.md` sections 3.3 (tags column) and 3.4; `docs/07-data-model.md` section 2.6 (`cache_invalidation_events`); `docs/tasks/DAT-data-platform.md`, "Read-model conventions" (caching); this file, "Rules for every task in this file"

**Goal.** Every job signals a change through one small writer, so the in-process listener evicts the right cache tags (FND-026). `purgesEdge` is stored only for the content delivery network upgrade (architecture sections 3.4 and 13).

**Steps.**
1. `ICacheInvalidationEventWriter.cs`: `Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)`.
2. `CacheInvalidationEventWriter.cs` (scoped): removes duplicate tags, rejects an empty tag or one longer than 100 characters with `ArgumentException`, and inserts all rows in one multi-row `INSERT` into `cache_invalidation_events` (`tag`, `purges_edge`, `created_at_utc`). An empty collection writes nothing.
3. Tag texts are built only with the `CacheTags` helper of the Data project (DAT-036), which matches the tags of architecture section 3.3. This folder defines no tag string. If `CacheTags` lacks a tag a task needs, stop and report.
4. `CacheInvalidationEventWriterServiceCollectionExtensions.cs` (`AddCacheInvalidationEventWriter`) and `CacheInvalidationEventWriterModule.cs`.
5. Tests: three tags give three rows; duplicates collapse; `purgesEdge` is stored; empty input writes nothing; a 101-character tag throws.

**Acceptance.**
- [ ] One call is one SQL statement (test).
- [ ] No literal tag text exists in the folder.
- [ ] Rule 9 commands pass.

**Out of scope.** Reading events (FND-026). Deleting old events (ING-026).

### ING-030 Reference price job: price, range, counts

- Phase: 0
- Size: M
- Model: senior
- Provides: job:ReferencePriceJob
- Depends on: milestone:prices-flowing, ING-029, calculator:ReferencePrice, calculator:Spread, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ReferencePriceJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ReferencePriceJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ReferencePriceJob/`
- Read first: `docs/06-architecture.md` sections 3.4, 4.2 (row `ReferencePriceJob`) and 8 (`ReferencePrice:*`, `Freshness:*`, `Caching:MaximumItemTagsPerRun`); `docs/07-data-model.md` section 2.2 (`reference_prices`); `docs/02-product-specification.md` sections 2.3 and 4; `docs/01-decisions.md` PROD-2, PROD-3, PROD-4, PROD-5; this file, "Rules for every task in this file"

**Goal.** Every 5 minutes each variant gets its neutral reference price: the median of current lowest asks after the factor-2 outlier rule, with range, counts, spread and listed value.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:ReferencePriceJob` with `IntervalSeconds` 300; `ReferencePrice` with `MaximumAgeMinutes` 360, `MinimumMarketplaces` 1, `OutlierFactor` 2.0, `FullRecalculationMinutes` 30.
2. Variants to recompute: those with a summary whose `last_changed_at_utc` or `last_seen_at_utc` is at or after `PreviousSuccessStartedAtUtc` minus 60 seconds. Every `FullRecalculationMinutes`, and on the first run, all variants with a summary (this is what notices a price going stale).
3. Eligible ask: marketplace with `includes_in_reference_price = 1` and `is_displayed = 1` (PROD-2: Steam counts whenever it is displayed); `lowest_price` not null; `quantity` null or at least 1; `last_seen_at_utc` within `MaximumAgeMinutes`.
4. Call `calculator:ReferencePrice` with the eligible asks, `OutlierFactor` and `MinimumMarketplaces`. Upsert `reference_prices`: `price`, `lowest_price`, `highest_price`, `lowest_marketplace_identifier`, `marketplace_count` (asks used), `total_quantity`, `listed_value` (sum of ask × quantity over the asks used), `spread_percent` from `calculator:Spread` with the highest `highest_buy_order_price` of the eligible rows, `calculated_at_utc`; `price_changed_at_utc` only when `price` differs. With no eligible ask: `price` null and counts 0; the row stays. The three change columns and `liquidity_score` are not written here.
5. `IReferencePriceStep.cs`: `int Order { get; }`, `Task ExecuteAsync(IReadOnlyCollection<int> recomputedVariantIdentifiers, bool isFullRun, CancellationToken cancellationToken)`; the job runs registered steps after its own write (ING-031 adds one).
6. Invalidation: when the price of at most `Caching:MaximumItemTagsPerRun` (500) items changed, one item tag per item; otherwise one prices tag per game; `purgesEdge` false.
7. Rule 13 tests, plus: the pinned sample variant gives 31.20 from 3 marketplaces; a stale summary is ignored; a hidden marketplace is ignored; Steam counts when displayed and not when `DisplayEnabled` is false; an ask 2.5 times the median is excluded and not counted; no asks gives a null price; more than 500 changed items gives one tag per game.

**Acceptance.**
- [ ] The median, the outlier rule and the spread formula appear only as calculator calls (rule 10).
- [ ] An unchanged summary set produces no `price_changed_at_utc` change and no event (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Change percentages and liquidity (ING-031). The "hold a 50 percent move" rule of product specification section 4: it is not in PROD-4; if `calculator:ReferencePrice` implements it, pass what it needs, otherwise note it as follow-up.

### ING-031 Reference price job: change percentages and liquidity score

- Phase: 0
- Size: M
- Model: standard
- Provides: job:ReferencePriceJob-changes
- Depends on: ING-030, ING-025, calculator:PriceChange, calculator:LiquidityScore, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ReferencePriceJobChanges/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ReferencePriceJobChanges.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ReferencePriceJobChanges/`
- Read first: `docs/07-data-model.md` section 2.2 (`reference_prices`, `reference_price_hourly`, `reference_price_daily`, `marketplace_listing_summaries`); `docs/02-product-specification.md` section 4 (rows "24 hour change", "7 day and 30 day change", "Volume", "Liquidity score"); this file, "Rules for every task in this file"

**Goal.** `reference_prices` carries the 24-hour, 7-day and 30-day change and the liquidity score, written by one further step of `ReferencePriceJob`.

**Steps.**
1. `ReferencePriceChangeStep.cs` implements `IReferencePriceStep` (Order 100); `ReferencePriceChangesServiceCollectionExtensions.cs`, `ReferencePriceChangesModule.cs`. Fragment: `ReferencePrice:ChangeRefreshMinutes` 60.
2. Variants handled: the recomputed ones on every run; all priced variants when the run is a full run or the last full change refresh is older than `ChangeRefreshMinutes` (changes move with time even when prices do not).
3. `change_percent_24_hours`: against the newest `reference_price_hourly.price` at or before now minus 24 hours. `change_percent_7_days`, `change_percent_30_days`: against `reference_price_daily.close_price` of today minus 7 and minus 30 days. Through `calculator:PriceChange`; null when the earlier value is missing; no interpolation.
4. `liquidity_score` through `calculator:LiquidityScore` with: volume = the sum of `sales_count_last_24_hours` over eligible summaries, or "unavailable" when no marketplace reports it (the calculator then moves the weight); listings = `total_quantity`; eligible marketplaces = `marketplace_count`; spread = `spread_percent`. No 7-day volume history is stored, so today's 24-hour figure stands in for the 7-day average; say so in the completion note.
5. Set-based reads (one statement per input table for the whole batch), one bulk update.
6. Tests: each change against hand-computed values from the sample data; missing history gives null; a variant without a price gets null changes and a null score; statement count does not grow with the batch size.

**Acceptance.**
- [ ] Nothing in `Jobs/ReferencePriceJob/` is edited.
- [ ] No formula for change or liquidity exists outside calculator calls.
- [ ] Rule 9 commands pass.

**Out of scope.** All-time high and low (read models). Movers (ING-032).

### ING-032 Movers job

- Phase: 0
- Size: S
- Model: standard
- Provides: job:MoversJob
- Depends on: ING-031, contract:DatabaseFixture, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/MoversJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.MoversJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/MoversJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `MoversJob`) and 8 (`Movers:*`); `docs/07-data-model.md` section 2.3 (`movers_snapshots`); `docs/02-product-specification.md` section 3.9; this file, "Rules for every task in this file"

**Goal.** The top gainers and losers per game and window are recalculated hourly and replace the previous snapshot atomically.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:MoversJob` with `IntervalSeconds` 3600; `Movers` with `Windows` `24-hours`, `7-days`, `30-days`; `ListSize` 50; `MinimumPrice` 1.00; `MinimumMarketplaces` 3; `MinimumLiquidityScore` 40.
2. Eligible variant: `price` at least `MinimumPrice`, `marketplace_count` at least `MinimumMarketplaces`, `liquidity_score` at least `MinimumLiquidityScore`, the window's change column not null.
3. Per game, window and direction: `Gainers` are the `ListSize` highest positive changes, `Losers` the `ListSize` lowest negative changes; ties by variant identifier. `previous_price` = `price ÷ (1 + change ÷ 100)` rounded to 4 decimals; `position` from 1.
4. In one transaction per `(game, window, direction)`: delete its rows, insert the new ones with one `calculated_at_utc`. Any failure rolls back, so the previous snapshot stays.
5. Rule 13 tests, plus: filters each exclude one prepared variant; a zero change is in neither list; fewer than 50 eligible rows gives a shorter list; a forced failure in the insert leaves the old snapshot.

**Acceptance.**
- [ ] `window_key` values are exactly `24-hours`, `7-days`, `30-days`.
- [ ] After a failed run the previous rows are still present (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The page gate "at least 20 eligible rows" (ING-040). Social posts (GRO).

### ING-033 Market capitalisation job

- Phase: 1
- Size: M
- Model: standard
- Provides: job:MarketCapitalisationJob
- Depends on: ING-030, ING-025, calculator:MarketCapitalisation, contract:DatabaseFixture, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/MarketCapitalisationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.MarketCapitalisationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/MarketCapitalisationJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `MarketCapitalisationJob`); `docs/07-data-model.md` sections 2.2 (`reference_prices`, `reference_price_daily`) and 2.3 (`market_capitalisation_snapshots`); `docs/02-product-specification.md` section 4 (both market capitalisation rows); `docs/01-decisions.md` POS-3; this file, "Rules for every task in this file"

**Goal.** Listed market capitalisation per game, item class and category is stored hourly, and once a day as the daily close.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:MarketCapitalisationJob` with `IntervalSeconds` 3600; `MarketCapitalisation` with `SupplyMedianDays` 7 and `MinimumMarketplaces` 2.
2. Per variant with a reference price from at least `MinimumMarketplaces` marketplaces: listed supply = the median of `total_quantity` over the last `SupplyMedianDays` daily rows (today included); value through `calculator:MarketCapitalisation`.
3. Hourly row: `snapshot_at_utc` = start of the current hour, `is_daily_close` 0, one row per scope: `Game`, each `ItemClass`, each `Category` row (a category includes its children). `estimated_capitalisation` = sum of price × `estimated_supply` over variants that have one, null when none has. `variant_count` and `priced_variant_count` per scope. Upsert by the primary key.
4. Daily close: on the first run after 00:00, also upsert the row with `snapshot_at_utc` = 00:00 of today and `is_daily_close` 1, computed from yesterday's `reference_price_daily.close_price` and supply median up to yesterday (call `DailyRollupRecomputer` for yesterday first). An existing daily close row is not overwritten.
5. Rule 13 tests, plus: one scope against a hand-computed sum; a variant with one marketplace is excluded from the game total; the 00:00 row is written once and survives later runs.

**Acceptance.**
- [ ] The daily close row for a date is identical after any number of reruns.
- [ ] The interface label "listed" rule is respected: no total supply is invented (`estimated_capitalisation` null in the sample data).
- [ ] Rule 9 commands pass.

**Out of scope.** The index built on this value (ING-039). Supply sources (none permitted yet).

### ING-034 Container valuation job (case expected value)

- Phase: 0
- Size: M
- Model: standard
- Provides: job:ContainerValuationJob
- Depends on: ING-030, ING-025, ING-021, calculator:ExteriorDistribution, calculator:CaseExpectedValue, contract:DatabaseFixture, table:catalogue
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ContainerValuationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ContainerValuationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ContainerValuationJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `ContainerValuationJob`); `docs/07-data-model.md` section 2.1 (`containers` to `container_valuation_daily`); `docs/02-product-specification.md` section 4.1; this file, "Rules for every task in this file"

**Goal.** Each case gets today's expected value, opening cost and return ratio every 15 minutes, from reference prices and the stored odds.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:ContainerValuationJob` with `IntervalSeconds` 900; `ContainerValuation` with `MaximumCloseAgeDays` 7, `MinimumPricedSharePercent` 90, `DefaultKeyPrice` 2.49.
2. Per container with contents and odds: price of each content variant = its reference price, else its newest `reference_price_daily.close_price` at most `MaximumCloseAgeDays` old, else unpriced. Exterior probabilities from `calculator:ExteriorDistribution` with the item's wear range; expected value, redistribution of unpriced variants and `priced_content_share` from `calculator:CaseExpectedValue` with `container_rarity_odds`, `drop_probability` and the StatTrak chance of the container's attributes.
3. `opening_cost` = the container's reference price plus the key price: the key item's reference price when `key_item_identifier` is set and priced, else `DefaultKeyPrice`, and 0 when the container's attributes say it needs no key. `return_ratio` as section 4.1 defines.
4. Upsert `container_valuation_daily` by `(container_identifier, valuation_date)` for today. A container below `MinimumPricedSharePercent`, without a reference price of its own, or of a type without odds is skipped: no row is written for today and it is counted in "skipped for missing prices".
5. Rule 13 tests, plus: the sample case against a hand-computed value; a 7-day-old close is used and an 8-day-old one is not; under 90 percent priced writes no row; a keyless container has cost equal to its price.

**Acceptance.**
- [ ] No probability and no key price is a literal in code.
- [ ] Log line contains containers valued and skipped.
- [ ] Rule 9 commands pass.

**Out of scope.** "Chance of profit" (the calculator page, TLS). Sealed terminals with other mechanics (shown without expected value).

### ING-035 Index calculation job (hourly)

- Phase: 0
- Size: L
- Model: senior
- Provides: job:IndexCalculationJob, contract:IIndexSelectionRule, contract:IIndexDirectValueProvider, contract:IIndexCalculationRunner
- Depends on: ING-030, ING-015, ING-029, calculator:IndexValue, contract:DatabaseFixture, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexCalculationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexCalculationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexCalculationJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `IndexCalculationJob`) and 8 (`Indexes:*`); `docs/07-data-model.md` section 2.3 (`indexes`, `index_constituents`, `index_values`); `docs/02-product-specification.md` section 4.2; `docs/01-decisions.md` POS-3, PROD-3; this file, "Rules for every task in this file"

**Goal.** Every live index gets an indicative value each hour, rounded to two decimals, and the contracts that index definitions implement exist.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:IndexCalculationJob` with `IntervalSeconds` 3600; `Indexes` with `MinimumCoveragePercent` 90, `DecimalPlaces` 2, `MaximumCarryForwardDays` 7.
2. Contracts in `Contracts/`: `IndexDefinitionOptions` (bound from `Indexes:Definitions:<IndexSlug>` with the keys of architecture section 8); `IIndexSelectionRule` (`string SelectionRuleName { get; }`, `Task<IReadOnlyList<IndexCandidate>> SelectAsync(IndexDefinitionOptions definition, short indexIdentifier, DateOnly asOfDate, CancellationToken cancellationToken)`, with `IndexCandidate(int VariantIdentifier, decimal WeightingValue)`); `IIndexDirectValueProvider` (`string SelectionRuleName { get; }`, `Task<decimal?> GetValueAsync(short indexIdentifier, DateTime asOfUtc, CancellationToken cancellationToken)`) for definitions with `Weighting` `DirectValue`.
3. `IIndexCalculationRunner` and `IndexCalculationRunner` (public, scoped): `Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken)`; the job only calls it. Per `indexes` row with `status` `Live`: current constituents (`effective_to_date` null); price of each = reference price, else the newest daily close at most `MaximumCarryForwardDays` old; coverage = share of weight with a reference price; value through `calculator:IndexValue` with `units` and `divisor`. A `DirectValue` index takes its value from the provider and has coverage 100.
4. When coverage is below `MinimumCoveragePercent` the value is not published: nothing is written and a `Warning` is logged. Otherwise upsert `index_values` (`granularity` `Hourly`, `period_start_utc` = start of the hour, `value` rounded, `coverage_percent`, `constituent_count`, `is_final` 0) and set `indexes.current_value` and `current_value_at_utc`; write the index tag with `purgesEdge` false. An index without constituents and without a provider is skipped.
5. Rule 13 tests, plus: a three-constituent index against a hand-computed value; two runs in one hour leave one row; coverage 85 percent writes nothing; a constituent with a 3-day-old close is carried; rounding to two decimals; a `DirectValue` index with a fake provider.

**Acceptance.**
- [ ] The chain-linking formula appears only as a calculator call.
- [ ] `IIndexCalculationRunner` is public (ING-057 calls it during event mode).
- [ ] Rule 9 commands pass.

**Out of scope.** Daily closes and rebalancing (ING-036). The definitions (ING-037 to ING-039). The 900-second cadence of event mode (ING-057).

### ING-036 Index daily close job and rebalance

- Phase: 0
- Size: L
- Model: senior
- Provides: job:IndexDailyCloseJob
- Depends on: ING-035, ING-025, calculator:IndexValue, calculator:IndexWeighting, contract:DatabaseFixture, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexDailyCloseJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexDailyCloseJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexDailyCloseJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `IndexDailyCloseJob`) and 8 (`Indexes:*`, `Distribution:QualityGate:*`); `docs/07-data-model.md` section 2.3; `docs/02-product-specification.md` section 4.2; `docs/04-traffic-growth-and-retention-playbook.md` section 3.1; `docs/01-decisions.md` POS-3, PROD-3; this file, "Rules for every task in this file"

**Goal.** At 00:10 each index gets the close of the day that ended at 00:00, final when the quality gate passes, and on the rebalance day its constituents are replaced without a jump in value.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:IndexDailyCloseJob` with `DailyAtUtc` `00:10`; `Distribution:QualityGate` with `MinimumPricedConstituentPercent` 90, `MinimumLiveMarketplaces` 3, `MaximumAbsoluteDailyChangePercent` 8 (omit the section if the GRO fragment already defines it).
2. `IndexDailyCloseCalculator.cs` (public, scoped): `Task<IndexCloseResult> CloseDayAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)`. It calls `DailyRollupRecomputer` for `day`, takes each constituent's `reference_price_daily.close_price` of `day` (the last valid price before 00:00), computes the value through `calculator:IndexValue`, and upserts the `Daily` row with `period_start_utc` = 00:00 of `day`, `open_value`, `high_value`, `low_value` from that day's hourly rows and the close, coverage and count. The job calls it for yesterday for every `Live` index.
3. Quality gate: `is_final` 1 when priced constituents, marketplaces with a summary seen within `Freshness:StaleAfterMinutes`, and the absolute change against the previous final close all meet the three keys; otherwise 0 (provisional; approval is a GRO task). A row that is already final is never changed. On a final close set `indexes.previous_close_value` and write the index tag with `purgesEdge` true.
4. Constituent without a reference price for more than `Indexes:MaximumCarryForwardDays`: set its `effective_to_date` to `day` and scale the remaining `units` through the calculator so the close is unchanged.
5. Rebalance, when the day after `day` has day-of-month `RebalanceDayOfMonth` and no constituent row with that `effective_from_date` exists: candidates from the definition's `IIndexSelectionRule`, weights from `calculator:IndexWeighting`, old rows closed with `effective_to_date` = `day`, new rows inserted with `units` and the index `divisor` set so that the value at the prices of `day` equals the close of `day`. First constitution: the same, when the index has no constituents and `day` plus 1 is on or after its `base_date`; the value is exactly `base_value` and `status` becomes `Live`.
6. Failure is logged at `Critical`; the job is due again and the next `/jobs/run` call retries it; the owner can also rerun it at once with `/jobs/run?key=<Owner:Key>&job=IndexDailyCloseJob`. The failure is shown on `/owner/status/` (HOST-7). Log close, change and gate result per index.
7. Rule 13 tests, plus: close against a hand-computed value; gate fails on a 9 percent move and the row is provisional; a final row survives a rerun with different prices; rebalance continuity to two decimals; rebalance rerun inserts nothing; removal after 8 days without a price keeps the value.

**Acceptance.**
- [ ] No final close is ever updated (test).
- [ ] Value before and after a rebalance at the same prices is equal to two decimals (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Approving a provisional close and posting (GRO). Dated corrections of a final close (a manual data task).

### ING-037 Index definition: VEI CS2 100

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:index-vei-cs2-100
- Depends on: ING-035, ING-031, contract:VariantDimensions, contract:DatabaseFixture, table:catalogue, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexDefinitions/VeiCs2100/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexVeiCs2100.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexDefinitions/VeiCs2100/`
- Read first: `docs/02-product-specification.md` sections 3.14 and 4.2 (row "VEI CS2 100"); `docs/06-architecture.md` section 8 (`Indexes:Definitions:*`); `docs/07-data-model.md` sections 2.1 and 2.2 (`reference_price_daily`); `docs/01-decisions.md` POS-3, PROD-2; this file, "Rules for every task in this file"

**Goal.** The definition and selection rule of the headline index exist: 100 liquid weapon skins, knives and gloves, weighted by listed market capitalisation with a 5 percent cap.

**Steps.**
1. Fragment: `Indexes:Definitions:cs2-100` with `Name` `VEI CS2 100`, `GameSlug` `cs2`, `SelectionRule` `VeiCs2100`, `ConstituentCount` 100, `Weighting` `CapitalisationWeightedCapped`, `RebalanceDayOfMonth` 1, `BaseValue` 1000, `BaseDateUtc` empty (the owner sets it once the full set has 14 days of history), and `Rule` with `MinimumMarketplaces` 3, `WindowDays` 30, `MinimumEligibleDays` 25, `FirstRebalanceWindowDays` 16, `FirstRebalanceMinimumEligibleDays` 14, `MinimumPrice` 5.00, `MinimumLiquidityScore` 50, `MaximumWeightPercent` 5.
2. `VeiCs2100SelectionRule.cs` implements `IIndexSelectionRule`. Candidates: variants of items in classes `WeaponSkin`, `Knife`, `Gloves`, not Souvenir; `reference_price_daily.marketplace_count` at least `MinimumMarketplaces` on at least `MinimumEligibleDays` of the last `WindowDays` days (the first-rebalance pair while the index has no constituents); reference price at least `MinimumPrice`; `liquidity_score` at least `MinimumLiquidityScore`. `WeightingValue` = the median over the window of `close_price × total_quantity`. Keep one variant per item (highest value), then the top `ConstituentCount`.
3. Because Steam must never be required (PROD-2 and data sources section 2.10), the rule reads only `marketplace_count` and never names a marketplace.
4. `VeiCs2100ServiceCollectionExtensions.cs`, `VeiCs2100Module.cs`. The cap is applied by `calculator:IndexWeighting` from `MaximumWeightPercent`.
5. Tests on prepared rows: each filter removes one candidate; one variant per item; ordering; fewer than 100 candidates returns them all; the first-rebalance thresholds apply only without constituents.

**Acceptance.**
- [ ] The fragment's slug is `cs2-100` (product specification section 3.14).
- [ ] No threshold is a literal in the rule class.
- [ ] Rule 9 commands pass.

**Out of scope.** Calculation (ING-035, ING-036). The methodology page (CNT).

### ING-038 Index definition: VEI CS2 Case Index

- Phase: 1
- Size: S
- Model: fast
- Provides: feature:index-vei-cs2-case-index
- Depends on: ING-035, ING-021, contract:DatabaseFixture, table:catalogue, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexDefinitions/VeiCs2CaseIndex/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexVeiCs2CaseIndex.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexDefinitions/VeiCs2CaseIndex/`
- Read first: `docs/02-product-specification.md` sections 3.14 and 4.2 (row "VEI CS2 Case Index"); `docs/06-architecture.md` section 8 (`Indexes:Definitions:*`); `docs/07-data-model.md` section 2.1 (`containers`); this file, "Rules for every task in this file"

**Goal.** The definition and selection rule of the equal-weight index of weapon cases exist.

**Steps.**
1. Fragment: `Indexes:Definitions:cs2-case-index` with `Name` `VEI CS2 Case Index`, `GameSlug` `cs2`, `SelectionRule` `VeiCs2CaseIndex`, `ConstituentCount` 0 (no limit), `Weighting` `Equal`, `RebalanceDayOfMonth` 1, `BaseValue` 1000, `BaseDateUtc` empty, and `Rule` with `MinimumMarketplaces` 3, `MinimumHistoryDays` 14.
2. `VeiCs2CaseIndexSelectionRule.cs`: the default variant of every container with `container_type` `Case` whose `reference_price_daily` has `marketplace_count` at least `MinimumMarketplaces` on the as-of date and a row for each of the last `MinimumHistoryDays` days. `WeightingValue` 1 for all. Capsules, packages and terminals are excluded by type.
3. `VeiCs2CaseIndexServiceCollectionExtensions.cs`, `VeiCs2CaseIndexModule.cs`.
4. Tests: a capsule is excluded; a case with 13 days of history is excluded; a case with 2 marketplaces is excluded; all weights equal.

**Acceptance.**
- [ ] The fragment's slug is `cs2-case-index`.
- [ ] A new case enters only through the next rebalance (no code path adds a constituent between rebalances).
- [ ] Rule 9 commands pass.

**Out of scope.** Calculation (ING-035, ING-036).

### ING-039 Index definition: CS2 listed market capitalisation

- Phase: 1
- Size: S
- Model: fast
- Provides: feature:index-cs2-listed-market-capitalisation
- Depends on: ING-035, ING-033, contract:DatabaseFixture, table:indexes-movers-capitalisation
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexDefinitions/Cs2ListedMarketCapitalisation/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexCs2ListedMarketCapitalisation.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexDefinitions/Cs2ListedMarketCapitalisation/`
- Read first: `docs/02-product-specification.md` sections 3.14 and 4.2 (row "CS2 listed market capitalisation"); `docs/07-data-model.md` section 2.3 (`market_capitalisation_snapshots`); `docs/01-decisions.md` POS-3; this file, "Rules for every task in this file"

**Goal.** The third launch index reports the game's listed market capitalisation in dollars, not rebased, through the same index tables.

**Steps.**
1. Fragment: `Indexes:Definitions:cs2-market-capitalisation` with `Name` `CS2 listed market capitalisation`, `GameSlug` `cs2`, `SelectionRule` `Cs2ListedMarketCapitalisation`, `Weighting` `DirectValue`, `ConstituentCount` 0, `RebalanceDayOfMonth` 1, `BaseValue` 0, `BaseDateUtc` empty.
2. `Cs2ListedMarketCapitalisationValueProvider.cs` implements `IIndexDirectValueProvider`: returns `listed_value` of the newest `market_capitalisation_snapshots` row with `scope_type` `Game` for the index's game at or before `asOfUtc` and at most 2 hours old; for an `asOfUtc` at 00:00 it returns the row with `is_daily_close` 1 of that time. Null when no such row exists (the index value is then not published).
3. `Cs2ListedMarketCapitalisationServiceCollectionExtensions.cs`, `Cs2ListedMarketCapitalisationModule.cs`.
4. Tests: newest hourly row is returned; a 3-hour-old row gives null; the 00:00 call returns the daily close row.

**Acceptance.**
- [ ] The fragment's slug is `cs2-market-capitalisation` and `Weighting` is `DirectValue`.
- [ ] The provider contains no capitalisation formula.
- [ ] Rule 9 commands pass.

**Out of scope.** The capitalisation itself (ING-033). If ING-036 as merged cannot close a `DirectValue` index from the provider, stop and report.

### ING-040 Index-state evaluation job: page rows, data-quality rules, states

- Phase: 0
- Size: L
- Model: senior
- Provides: job:IndexStateEvaluationJob, contract:IPageDataQualityRule
- Depends on: ING-031, ING-032, ING-034, ING-036, ING-029, contract:IndexState, contract:DatabaseFixture, table:catalogue, table:marketplaces-and-prices, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexStateEvaluationJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexStateEvaluationJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexStateEvaluationJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `IndexStateEvaluationJob`) and 8 (`IndexationGate:*`, `Freshness:*`); `docs/07-data-model.md` section 2.4 (`page_index_states` and the "State rule" paragraph, `release_cohorts`); `docs/02-product-specification.md` sections 2.3, 2.7 and the "Gate" line of 3.3 to 3.9 and 3.14; `docs/03-search-engine-optimisation-playbook.md` sections 2.1 and 2.2; `docs/01-decisions.md` section 5, SEO-1, SEO-2, PROD-5, URL-2; this file, "Rules for every task in this file"

**Goal.** Every programmatic page has a `page_index_states` row whose data-quality result and state are recomputed daily as a pure function of data, rules and cohort state.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:IndexStateEvaluationJob` with `DailyAtUtc` `05:00` (it evaluates pages in batches and resumes from its saved state in `job_state` across `/jobs/run` calls); `IndexationGate` with `Paused` false, `Rules` (`Item`, `Variant`, `Container`: `MinimumMarketplaces` 3, `MinimumHistoryDays` 30; `Variant:MinimumLiquidityScore` 25; `Container:MinimumPricedContentPercent` 90; `ItemList:MinimumItemsCategory` 10, `MinimumItemsWeapon` 5; `Collection:MinimumPassingItemPercent` 70; `Index:MinimumDailyCloses` 30; `Movers:MinimumRows` 20), `MaximumHistoryGapDays` 2, `ReleaseHistoryExceptionDays` 30.
2. `IIndexStateEvaluationStep.cs` (`int Order { get; }`, `Task<int> ExecuteAsync(DateTime nowUtc, CancellationToken cancellationToken)`); the job runs registered steps in order. Own steps: 100 page rows, 200 data quality, 900 states.
3. Step 100: insert the missing row for every item, variant, container, collection, category (`ItemList`), index and the two movers pages per game, with `url_path` built from decisions section 5 and the stored slugs, `state` `Hidden`, `release_priority` 0, `content_changed_at_utc` = now. Existing rows keep their path.
4. Step 200: `IPageDataQualityRule.cs` (`string PageType { get; }`, `Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, CancellationToken cancellationToken)`, set-based, with `PageDataQualityResult(int EntityIdentifier, bool Passes, string? Reason)`). One rule class per page type in `Rules/`, implementing the "Gate" line of its product specification entry with the thresholds of step 1. Shared definitions: a current marketplace is a displayed one whose summary has a price and `last_seen_at_utc` within `Freshness:StaleAfterMinutes`; N days of history means a `reference_price_daily` row on at least N of the most recent N plus `MaximumHistoryGapDays` days; for a page with `game_update_identifier` set whose update was published at most `ReleaseHistoryExceptionDays` ago, history means every day since publication. Write `passes_data_quality`, `data_quality_reason` (cut to 200) and `data_quality_failed_since_date` (today when a pass turns into a fail, null on a pass).
5. Step 900, per row (decision SEO-2 of 2026-12-20, "visible now"): `Hidden` only when the entity has no data at all (no `reference_prices` row with a price and no `reference_price_daily` row of either `history_basis`; for hubs: no priced child) and the row was never released; every other page is at least `NoIndex` from its first evaluation; `NoIndex` when `pruned_at_utc` is set; `Indexable` when `cohort_identifier` refers to a cohort that is `Open` or `Closed`, `inbound_link_count` is at least `LinkGraph:MinimumInboundLinks`, and the page passes, or fails for fewer than `Pruning:FailedDataQualityDays` (14) consecutive days after having been `Indexable` (product specification section 2.3); otherwise `NoIndex`. A released page never becomes `Hidden`. Steps 200 and 900 cover every page type that has a registered `IPageDataQualityRule` (ING-058 adds two); rows of other page types (`Content`, `Tool`, `Static`, `Update`, `Statistics`) are never touched.
6. On a state change set `content_changed_at_utc` = now and write the page's entity tag with `purgesEdge` true. Log counts per state and page type.
7. Rule 13 tests, plus: one passing and one failing sample entity per rule (`ak-47-redline` passes, `sticker-crown-foil` fails with a reason, `charm-lil-ava` is `Hidden`); history with 2 gaps passes and with 3 fails; a released page failing for 5 days stays `Indexable`, for 14 days becomes `NoIndex`; a pruned page stays `NoIndex`; a page with 4 inbound links is not made `Indexable`.

**Acceptance.**
- [ ] No row with a non-null `cohort_identifier` ever gets `state` `Hidden` (test).
- [ ] Every threshold comes from `IndexationGate:*`, `Freshness:*`, `LinkGraph:*` or `Pruning:*`.
- [ ] The job never writes `cohort_identifier`, `released_at_utc` or `release_cohorts`.
- [ ] Rule 9 commands pass.

**Out of scope.** Cohort fill and opening (ING-050). Marketplace profile and comparison rules (ING-058). Statistics pages (phase 2, human review). Pruning (ING-055).

### ING-041 Demand score job

- Phase: 1
- Size: M
- Model: standard
- Provides: job:DemandScoreJob
- Depends on: ING-040, ING-025, contract:DatabaseFixture, table:catalogue, table:marketplaces-and-prices, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/DemandScoreJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DemandScoreJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/DemandScoreJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `DemandScoreJob`) and 8 (`DemandScore:*`); `docs/07-data-model.md` section 2.4 (`page_index_states`: `release_priority`, `demand_score`); `docs/03-search-engine-optimisation-playbook.md` section 2.4; this file, "Rules for every task in this file"

**Goal.** Every item, variant and container page gets a demand score between 0 and 1 each night, and every gated page a release priority, so cohorts fill in the order of the search playbook.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:DemandScoreJob` with `DailyAtUtc` `04:45` (in batches, resuming from its saved state in `job_state` across `/jobs/run` calls); `DemandScore` with `Weights` (`TradingVolume` 0.40, `ListingCount` 0.25, `MedianPrice` 0.20, `Recency` 0.15), `VolumeWindowDays` 30, `RecencyDays` 90, and `EntryTiers` (`ItemList` 9, `Container` 8, `Collection` 7, `Index` 6, `Movers` 6, `Marketplace` 5, `MarketplaceComparison` 4, `Item` 3, `Variant` 1).
2. `DemandScoreFormula.cs` (static, pure; no calculator for it exists in the Domain project): `decimal Calculate(decimal volumePercentile, decimal listingPercentile, decimal pricePercentile, bool isRecent, DemandScoreWeights weights)` and `IReadOnlyDictionary<int, decimal> PercentileRanks(IReadOnlyDictionary<int, decimal> values)` (rank ÷ count, ties share the higher rank, empty input gives an empty result).
3. Inputs per variant, one set-based statement each: trading volume = the sum of `sales_count_last_24_hours` over its summaries; when no marketplace reports sales for any variant of the game, the sum of `price_rollups_daily.observation_count` over `VolumeWindowDays` is the proxy (log which was used); listing count = the sum of summary `quantity`; median price = the median `reference_price_daily.close_price` over `VolumeWindowDays`; recency = `items.released_on` within `RecencyDays`. An item's inputs are the sums over its variants and the median price of its default variant; a container's are those of its own item. Percentiles are taken within the game and page type.
4. Write `demand_score` (6 decimals) and `demand_score_calculated_at_utc` for `Item`, `Variant` and `Container` rows; `release_priority` = tier × 1,000,000 + round(`demand_score` × 1,000,000) for every row whose page type has a tier (score 0 when the type has none). One bulk update; other columns untouched.
5. Log pages scored, pages without volume data, and the score at the 50th and 90th percentile. On failure the previous scores stay.
6. Rule 13 tests, plus: the formula against the playbook's weights; percentile ties; recency boundary at 90 days; a container outranks every item through its tier; the proxy is used when no sales count exists.

**Acceptance.**
- [ ] Weights and tiers are read from configuration; the four weights are validated to sum to 1.
- [ ] Same data, same scores on a second run.
- [ ] Rule 9 commands pass.

**Out of scope.** Search Console impressions as an input (after gate A, a new task). Filling cohorts (ING-050).

### ING-042 Sitemap assignment job

- Phase: 0
- Size: M
- Model: standard
- Provides: job:SitemapAssignmentJob
- Depends on: ING-040, ING-025, ING-029, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/SitemapAssignmentJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SitemapAssignmentJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/SitemapAssignmentJob/`
- Read first: `docs/06-architecture.md` sections 2.3 (sitemap section), 4.2 (row `SitemapAssignmentJob`) and 8 (`Sitemaps:*`); `docs/07-data-model.md` section 2.4 (`page_index_states`, `content_pages`); `docs/03-search-engine-optimisation-playbook.md` sections 4.6 and 4.7; `docs/01-decisions.md` SEO-5; this file, "Rules for every task in this file"

**Goal.** Every `Indexable` page has a permanent sitemap file name, and the one "content modified" value of price pages moves at most once a day and only when a displayed daily value changed.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:SitemapAssignmentJob` with `DailyAtUtc` `05:30` (it assigns pages in batches and resumes from its saved state in `job_state` across `/jobs/run` calls, so a large page set is spread over several calls); `Sitemaps` with `MaximumUrlsPerFile` 10000 and `Sections` mapping page type to section name: `Item` `{game}-items`, `Variant` `{game}-variants`, `Container` `{game}-cases`, `Collection` `{game}-collections`, `ItemList` `{game}-lists`, `Movers` `{game}-movers`, `Marketplace` and `MarketplaceComparison` `marketplaces`, `Index` `indexes`, `Statistics` `statistics`, `Update` `{game}-updates`, `Tool` `{game}-tools`, `Static` `static`; `Content` by `content_pages.content_type`: `Article` `learn`, `GlossaryTerm` `glossary`, `Methodology` `methodology`, others `static`.
2. For each `Indexable` row with a null `sitemap_file_name`, in order of `identifier`: gated pages (non-null `cohort_identifier`) get `{section}-cohort-{nn}-{part}`, ungated pages `{section}-{part}` (`nn` = two-digit cohort number, `part` from 1). Fill the highest existing part of that name up to `MaximumUrlsPerFile`, then start the next part. The stored value has no path and no `.xml`. An assigned name is never changed or cleared, whatever the page's later state.
3. `content_changed_at_utc` for `Item`, `Variant` and `Container` rows: set to 00:00 of today when yesterday's `reference_price_daily.close_price` or `marketplace_count` of the page's entity (the default variant for an item) differs from the day before, and the stored value is older than today. No other page type is touched here.
4. When any name was assigned, write the sitemap tag with `purgesEdge` true.
5. Rule 13 tests, plus: 10,001 pages of one section and cohort give parts 1 and 2; a page that became `NoIndex` keeps its name; cohort 0 naming; an unchanged close leaves `content_changed_at_utc`; a changed close sets it once however often the job runs that day.

**Acceptance.**
- [ ] No statement sets `sitemap_file_name` on a row where it is not null.
- [ ] File names match the pattern of search playbook section 4.6.
- [ ] Rule 9 commands pass.

**Out of scope.** Streaming the XML (`ProgrammaticPagesSitemapProvider`, workstream SEO). Submitting files to Search Console (owner).

### ING-043 IndexNow submission job

- Phase: 1
- Size: S
- Model: standard
- Provides: job:IndexNowSubmissionJob
- Depends on: ING-042, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexNowSubmissionJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexNowSubmissionJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexNowSubmissionJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `IndexNowSubmissionJob`), 8 (`IndexNow:*`) and 9.5; `docs/07-data-model.md` section 2.4 (`page_index_states`); `docs/03-search-engine-optimisation-playbook.md` section 4.8; `docs/01-decisions.md` SEO-5; this file, "Rules for every task in this file"

**Goal.** Changed pages are announced to IndexNow every 15 minutes, at most once per page per day, and marked only after the service accepted them.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:IndexNowSubmissionJob` with `IntervalSeconds` 900; `IndexNow` with `Enabled` false, `Endpoint` `https://api.indexnow.org/indexnow`, `Host` `virtualeconomyindex.com`, `MaximumUrlsPerRequest` 10000. Changed 2026-12-23: the key is in the fragment, the switch is on, and only `IndexNow:LiveDatabaseName` submits (architecture section 8).
2. Run: when `Enabled` is false or the key is empty return `JobStepResult.Completed(0, 0, "disabled")`. Select rows with `content_changed_at_utc` later than `index_now_submitted_at_utc` (or never submitted), not submitted since 00:00 today, and either `state` `Indexable`, or `state` `NoIndex` with a non-null `released_at_utc` (a page that returned to `NoIndex`). Oldest change first, at most `MaximumUrlsPerRequest`.
3. One `POST` with JSON `host`, `key`, `keyLocation` (`https://<Host>/<key>.txt`) and `urlList` (absolute URLs), through a named `HttpClient` `IndexNow` with a 30-second timeout and no retry handler.
4. Status 200 or 202: set `index_now_submitted_at_utc` = now for the batch. Status 429: write nothing, return `FailedCount` 1 (the next tick retries). Status 403 or 422: log at `Error` "IndexNow rejected the key file" and throw. Other statuses: throw. The key is never logged.
5. Rule 13 tests with a stub handler: body shape; 202 marks; 429 marks nothing; 403 fails with the message; a page submitted today is not sent again after a second change; disabled sends nothing.

**Acceptance.**
- [ ] No row is marked unless the response was 200 or 202 (test).
- [ ] The request never goes to a Google endpoint (playbook section 4.8 rule 5).
- [ ] Rule 9 commands pass.

**Out of scope.** Serving the key file and manual submissions (workstream SEO). Redirect events (the redirect's two pages reach this job through `content_changed_at_utc` set by the rename task).

### ING-045 Search document refresh job

- Phase: 1
- Size: S
- Model: fast
- Provides: job:SearchDocumentRefreshJob
- Depends on: milestone:skeleton, ING-020, contract:ISearchDocumentBuilder, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/SearchDocumentRefreshJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SearchDocumentRefreshJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/SearchDocumentRefreshJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `SearchDocumentRefreshJob`); `docs/07-data-model.md` section 2.4 (`search_documents`); `docs/01-decisions.md` TECH-10; this file, "Rules for every task in this file"

**Goal.** The site search table is rebuilt from the catalogue and content every night by calling the document builder of the data platform.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:SearchDocumentRefreshJob` with `DailyAtUtc` `04:30` and `RunAtStartup` true. It refreshes documents in batches and resumes from its saved state in `job_state` across `/jobs/run` calls.
2. The job calls `ISearchDocumentBuilder` (DAT-031) once and returns its counts. If the builder only returns documents, the job upserts them by `(document_type, entity_identifier)` in batches of 1,000 and changes only rows whose `title`, `search_text`, `url_path`, `image_file_name` or `popularity_score` differ. It contains no rule for what a document's text is.
3. Documents whose entity no longer exists are left in place (items are never deleted, URL-5). On failure the previous table stays.
4. Rule 13 tests, plus: the sample catalogue yields a document for `ak-47-redline`; a renamed item's title is updated; an unchanged run updates zero rows.

**Acceptance.**
- [ ] The folder contains no text-building logic (rule 10 applied to the builder).
- [ ] A second run updates zero rows.
- [ ] Rule 9 commands pass.

**Out of scope.** The search query (DAT-059). Ranking by popularity inputs (DAT-031).

### ING-046 Content metadata import job

- Phase: 1
- Size: M
- Model: standard
- Provides: job:ContentMetadataImportJob
- Depends on: milestone:skeleton, ING-001, ING-029, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/ContentMetadataImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ContentMetadataImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ContentMetadataImportJob/`
- Read first: `docs/06-architecture.md` section 4.2 (row `ContentMetadataImportJob`); `docs/07-data-model.md` section 2.4 (`content_pages`, `page_index_states`, `game_updates`); `docs/02-product-specification.md` sections 2.7 and 9.1; `docs/01-decisions.md` section 5, PROD-7; this file, "Rules for every task in this file"

**Goal.** The front matter of every Markdown file under the content folder is mirrored into `content_pages`, and each published page gets its `page_index_states` row, so editorial pages need no database work by hand.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:ContentMetadataImportJob` with `IntervalSeconds` 3600; `Content:Directory` `content` (relative to the application folder; the publish workflow copies the repository's `content/` folder there).
2. Read every `**/*.md` under the directory; parse the YAML front matter with `YamlDotNet` into `ContentFrontMatter` (fields of product specification section 9.1). `content_hash` = SHA-256 of the file bytes; a file whose stored hash is equal is counted "unchanged" and skipped.
3. Mapping: folder `authors/` gives `Author` and `/authors/{slug}/`; folder `legal/` gives `Legal` and `/legal/{slug}/`; otherwise by `type`: `article` and `guide` to `Article` and `/learn/{slug}/`; `glossary` to `GlossaryTerm` and `/glossary/{slug}/`; `methodology` to `Methodology` and `/methodology/{slug}/`; `marketplace` to `MarketplaceProfile` and `/marketplaces/{slug}/` (with `related_entity_type` `Marketplace`); `update` to `Update` and `/{game}/updates/{slug}/`; `statistics` to `Statistics` and `/statistics/{slug}/`. Files of type `tool` hold text for tool pages and are counted "skipped".
4. Upsert `content_pages` by `source_path` (`is_draft` from `status`, `published_on`, `updated_on`, `author_slug`, game). A file with missing required fields, an unknown type, or a `url_path` already used by another file is counted "invalid", logged with its path, and its previous row is kept. Rows of vanished files are kept and logged.
5. For every published row except `MarketplaceProfile`: upsert `page_index_states` by `url_path` with `page_type` `Update`, `Statistics` or `Content`, `state` `Indexable`, null cohort, `passes_data_quality` 1, and `content_changed_at_utc` = now when the hash changed. A draft gets `state` `Hidden`. For an `Update` whose slug equals a `game_updates.slug`, set `content_page_identifier` and `status` `Published`.
6. When anything changed write the content tag with `purgesEdge` true. Log files read, changed, invalid.
7. Rule 13 tests on a temporary directory: one file per type; unchanged hash skips; a draft is `Hidden`; invalid front matter keeps the old row; a duplicate path is invalid; the update link.

**Acceptance.**
- [ ] The body of a file is never stored.
- [ ] A second run over unchanged files writes nothing.
- [ ] Rule 9 commands pass.

**Out of scope.** Rendering Markdown (workstream WEB). Validating `related-*` slugs (the content build of CNT). Tool and static page rows (their own workstreams).

### ING-047 Backfill and replay tool for rollups and index values

- Phase: 1
- Size: M
- Model: senior
- Provides: contract:RollupReplayCommand
- Depends on: ING-024, ING-025, ING-036, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/RollupReplay/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/RollupReplay/`
- Read first: `docs/06-architecture.md` sections 4.1 and 9.1 (host commands); `docs/07-data-model.md` section 3; `docs/tasks/FND-foundation.md` task FND-009 (the `IHostCommand` contract); `docs/01-decisions.md` DATA-1, DATA-2, PROD-3; this file, "Rules for every task in this file"

**Goal.** An operator can rebuild rollups and missing index closes for a date range with one command, after an outage or a restore, using the same code the jobs use. Production on simply.com has no command line (HOST-1): the command runs on a development machine or in continuous integration. If a replay against the production database is needed, report it as an open question; do not add an endpoint for it in this task.

**Steps.**
1. `RollupReplayHostCommand.cs` implements `IHostCommand` with `Name` `replay`. Usage: `--replay <target> <from yyyy-MM-dd> <to yyyy-MM-dd>`; targets `hourly-rollups`, `daily-rollups`, `index-closes`, `all` (in that order). Register it as scoped in `RollupReplayServiceCollectionExtensions.cs` and `RollupReplayModule.cs`. It is a command, not a scheduled job, so it has no `Jobs:` section.
2. `hourly-rollups`: `HourlyRollupRecomputer.RecomputeAsync` one day at a time; dates older than `Retention:RawObservationDays` are refused with a message, because their raw rows are gone. `daily-rollups`: `DailyRollupRecomputer.RecomputeAsync` one day at a time, oldest first (so carried-forward closes are right). `index-closes`: `IndexDailyCloseCalculator.CloseDayAsync` for every `Live` index and day, oldest first; final closes are left as they are (ING-036 rule), so only missing or provisional days change.
3. Print one line per day with rows written. Exit code 0 on success, 1 on a failed day (the days before it stay written; rerunning is safe), 3 on wrong arguments or a range longer than `Replay:MaximumDays` (400, default in the options class).
4. Tests (integration): delete the hourly and daily rows of two sample days and replay them; the tables equal their state before the delete (checksum); a provisional close is recomputed and a final one is not; a date outside raw retention is refused; wrong arguments give 3; replaying twice gives the same rows.

**Acceptance.**
- [ ] The folder contains no rollup or index SQL of its own; it only calls the three public services.
- [ ] Replaying a range twice leaves identical rows (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Rebuilding `reference_price_hourly` (not reconstructible, ING-024). Replaying raw observations (DATA-1: they cannot be fetched again).

### ING-048 Data-quality monitor job

- Phase: 1
- Size: M
- Model: standard
- Provides: job:DataQualityMonitorJob
- Depends on: ING-019, ING-030, contract:DatabaseFixture, table:marketplaces-and-prices, table:urls-indexation-search-content, table:money-api-operations
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/DataQualityMonitorJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.DataQualityMonitorJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/DataQualityMonitorJob/`
- Read first: `docs/06-architecture.md` sections 5.2 (step 5), 8 (`Freshness:*`, `ReferencePrice:OutlierFactor`, `Ingestion:OutlierRejectionFactor`) and 9.7; `docs/07-data-model.md` sections 2.2 and 2.6 (`connector_health`, `job_runs`); `docs/01-decisions.md` PROD-4, PROD-5, DATA-3; this file, "Rules for every task in this file"

**Goal.** Stale connectors, thinning price coverage and unusual outlier counts are noticed within minutes, as log entries and metrics that the monitoring of architecture section 9.7 alerts on.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:DataQualityMonitorJob` with `IntervalSeconds` 300; `DataQuality` with `ConnectorWarningIntervals` 3, `ConnectorCriticalIntervals` 12, `FreshSummariesWarningPercent` 80, `FreshSummariesCriticalPercent` 50, `MaximumRejectedPercent` 5, `MaximumExcludedAskPercent` 10, `MaximumUnmatchedPercent` 20, `JobFailureWarningCount` 2, `JobFailureCriticalCount` 3.
2. `IDataQualityCheck.cs` (`string CheckName { get; }`, `Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)`, with `DataQualityFinding(string CheckName, string Subject, LogLevel Severity, string Message, decimal MeasuredValue)`). One class per check in `Checks/`:
   - `StaleConnectorCheck`: per connector with `Enabled` true, time since `last_success_at_utc` (or since the connector's first `job_runs` row when null) in units of its `PollingIntervalSeconds`, against the two interval keys.
   - `FreshSummariesCheck`: per displayed marketplace and overall, the share of summaries with `last_seen_at_utc` within `Freshness:StaleAfterMinutes`.
   - `IngestionOutlierCheck` (first rule of PROD-4): `last_rejected_count ÷ last_fetched_count` above `MaximumRejectedPercent`.
   - `ReferenceOutlierCheck` (second rule of PROD-4): among variants with 3 or more current asks, the share whose `reference_prices.marketplace_count` is lower than its current ask count, above `MaximumExcludedAskPercent`.
   - `UnmatchedNamesCheck`: `last_unmatched_count ÷ last_fetched_count` above `MaximumUnmatchedPercent`.
   - `JobFailureCheck`: jobs whose newest 2 or 3 `job_runs` rows are all `Failed`.
3. The job runs all checks, logs each finding at its severity with the fields `checkName` and `subject`, records the gauges `virtualeconomyindex.connector.intervals_since_success` and `virtualeconomyindex.summaries.fresh_share` on `Telemetry.Meter`, and returns `ProcessedCount` = checks run, `FailedCount` = critical findings. It never throws for a finding and writes nothing to the database.
4. Tests: each check with one value on each side of each threshold; a disabled connector is never reported; a check that throws is logged and the others still run.

**Acceptance.**
- [ ] The job has no `INSERT`, `UPDATE` or `DELETE`.
- [ ] Every threshold is a `DataQuality:*` or existing architecture key.
- [ ] Rule 9 commands pass.

**Out of scope.** Sending alerts (an upgrade, MIN-6; the owner reads `/owner/status/`). Repairing data (ING-047). Switching a connector off automatically (an operator decision, DATA-4).

### ING-049 Search Console inspection job

- Phase: 2
- Size: M
- Model: standard
- Provides: job:SearchConsoleInspectionJob
- Depends on: ING-051, ING-050, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/SearchConsoleInspectionJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SearchConsoleInspectionJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/SearchConsoleInspectionJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `SearchConsoleInspectionJob`) and 8 (`SearchConsole:*`, `IndexationGate:SpotCheckPageCount`); `docs/07-data-model.md` section 2.4 (`page_index_states`: the `search_engine_*` columns, `release_cohorts`); `docs/03-search-engine-optimisation-playbook.md` section 2.5; `docs/01-decisions.md` SEO-2; this file, "Rules for every task in this file"

**Goal.** Each day the pages checked longest ago are inspected through the URL Inspection interface, so every released page carries Google's coverage state and each cohort its indexed share.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:SearchConsoleInspectionJob` with `DailyAtUtc` `06:00` (it inspects URLs in batches and resumes from its saved state in `job_state` across `/jobs/run` calls); `SearchConsole:PublicBaseUrl` `https://virtualeconomyindex.com`.
2. Run: when `SearchConsole:ServiceAccountJson` is empty return "disabled". Budget = `SearchConsole:DailyInspectionLimit` (2000) minus `IndexationGate:SpotCheckPageCount` (200, kept for ING-054). Select released pages (`released_at_utc` not null) without `pruned_at_utc`, never-checked first, then oldest `search_engine_checked_at_utc`, up to the budget.
3. Per page call `ISearchConsoleClient.InspectUrlAsync`; write `search_engine_coverage_state`, `search_engine_is_indexed`, `search_engine_checked_at_utc`, and `search_engine_first_indexed_at_utc` the first time the page is reported indexed. Each page is its own small update, so a stopped run keeps its progress.
4. A quota or rate response (`ConnectorPausedException`) ends the run normally with what was written. Any other error on one page is counted in `FailedCount` and the run continues; more than 20 consecutive errors abort.
5. After the loop, per cohort that is `Open` or `Closed`: `page_count` is not touched; `indexed_page_count` and `indexed_share` = indexed ÷ released, both without pruned pages; `share_checked_at_utc` = now. Log inspected and the share per cohort.
6. Rule 13 tests with a fake client: ordering; the budget; first-indexed time is set once; a pause keeps earlier writes; share arithmetic excludes pruned pages; disabled calls nothing.

**Acceptance.**
- [ ] The fake client receives at most budget calls.
- [ ] `search_engine_first_indexed_at_utc` is never overwritten (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The weekly decision (ING-054). Opening a cohort (ING-050). The Page indexing report (no interface exists).

### ING-050 Cohort release: fill, release-day exception, opening

- Phase: 1
- Size: L
- Model: senior
- Provides: seo:cohort-release
- Depends on: ING-040, ING-041, ING-052, ING-021, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexStateEvaluationJobCohortRelease/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexStateCohortRelease.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexStateEvaluationJobCohortRelease/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `IndexStateEvaluationJob`) and 8 (`IndexationGate:*`, `LinkGraph:MinimumInboundLinks`); `docs/07-data-model.md` section 2.4 (`release_cohorts`, `page_index_states`, `indexation_checks`, `game_updates`, `game_update_entities`); `docs/03-search-engine-optimisation-playbook.md` sections 2.3, 2.4 and 6.6; `docs/01-decisions.md` SEO-2; this file, "Rules for every task in this file"

**Goal.** One further step of `IndexStateEvaluationJob` decides which pages enter the open cohort, admits release-day pages, and opens the next cohort when the weekly check allows it. Cohort membership, once given, never changes.

**Steps.**
1. `CohortReleaseStep.cs` implements `IIndexStateEvaluationStep` with Order 300 (after data quality, before states); `CohortReleaseServiceCollectionExtensions.cs`, `CohortReleaseModule.cs`. Fragment: `IndexationGate` with `OpenFirstCohort` false (SEO-035 sets it true in a one-line pull request once the launch check passes), `Cohorts:RequireIndexationThreshold` false, `MaximumReleaseDayPages` 60, `ReleaseDayWindowDays` 30, `FirstVariantCohort` 4, `VariantMinimumMedianPrice` 500, and `CohortQuotas:1` (`Container` 40, `Collection` 20, `Marketplace` 8). `IndexationGate:Paused` true makes the whole step a no-operation.
2. Opening (decision SEO-2 of 2026-12-20: no weekly schedule). No cohort was ever opened: open cohort 1 (`status` `Open`, `opened_at_utc`) when `OpenFirstCohort` is true. Otherwise, when the open cohort's `page_count` has reached its `size_limit`, set it to `Closed` and the next `Planned` one to `Open` in the same run, so filling continues at once. Only when `Cohorts:RequireIndexationThreshold` is true does opening also need the newest `indexation_checks` row of the open cohort (and of every closed one) to have `decision` `OpenNextCohort` and a `check_date` after the open cohort's `opened_at_utc`. The step never reads Search Console itself.
3. Release-day exception. For each `game_updates` row published within `ReleaseDayWindowDays`: its pages (the `Update` page, and the item, container and collection pages of its `game_update_entities`) that have no cohort get `game_update_identifier`, `cohort_identifier` = the open cohort and `released_at_utc` = now, highest `release_priority` first, until `MaximumReleaseDayPages` pages carry that update. They do not count in `page_count`.
4. Fill. While the open cohort's `page_count` is below `size_limit`: candidates have no cohort, `passes_data_quality` 1, no `pruned_at_utc`, `inbound_link_count` at least `LinkGraph:MinimumInboundLinks`; a `Variant` page is a candidate only from cohort `FirstVariantCohort` on and when its item's class is `Knife` or `Gloves` or its median 30-day close is above `VariantMinimumMedianPrice`; a page type with a quota for this cohort stops at the quota. Order: `release_priority` descending, `identifier` ascending. Set `cohort_identifier` and `released_at_utc`, and increase `page_count`, in one transaction per batch of 500.
5. Log cohort fill, pages admitted per type, release-day pages per update, and any opening.
6. Tests: fill stops at `size_limit`; the order follows priority; the cohort 1 quotas; a page with 4 inbound links waits; a variant is refused before cohort 4; release-day pages stop at 60 and do not count; opening needs `OpenNextCohort` on a check newer than the opening; `Paused` changes nothing; a second run on the same data changes nothing; no statement ever changes a non-null `cohort_identifier`.

**Acceptance.**
- [ ] No `UPDATE` in the folder can change a non-null `cohort_identifier` (the `WHERE` clause requires null).
- [ ] With `OpenFirstCohort` false and no open cohort, no page is released.
- [ ] A full open cohort is closed and the next opened in the same run when `RequireIndexationThreshold` is false (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The state value itself (step 900 of ING-040 turns membership into `Indexable`). Re-entry of pruned pages and manual cohort changes (`seo:cohort-administration`, workstream SEO). The variant test on Search Console impressions (needs query data; a later task).

### ING-051 Google Search Console client

- Phase: 2
- Size: M
- Model: standard
- Provides: connector:GoogleSearchConsole
- Depends on: ING-003, ING-004, owner:search-console
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/SearchConsole/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.GoogleSearchConsole.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/SearchConsole/`
- Read first: `docs/06-architecture.md` sections 4.2 (rows `SearchConsoleInspectionJob`, `IndexationWeeklyCheckJob`), 8 (`SearchConsole:*`) and 9.5; `docs/03-search-engine-optimisation-playbook.md` section 2.5; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** One client gives the worker two Search Console readings, URL inspection and page performance, authenticated with the owner's service account and tested only against recorded responses.

**Steps.**
1. Follow C1 to C3 and C8 of the connector procedure. Verify on Google's own documentation: (a) the inspection endpoint `POST https://searchconsole.googleapis.com/v1/urlInspection/index:inspect` with body `inspectionUrl`, `siteUrl`, and the fields `inspectionResult.indexStatusResult.coverageState`, `verdict`, `lastCrawlTime`; (b) the performance endpoint `POST https://www.googleapis.com/webmasters/v3/sites/{siteUrl}/searchAnalytics/query` with `startDate`, `endDate`, `dimensions` `["page"]`, `rowLimit`, `startRow`; (c) the daily and per-minute inspection quota (believed 2,000 and 600); (d) the scope `https://www.googleapis.com/auth/webmasters.readonly`; (e) the service-account token exchange at `https://oauth2.googleapis.com/token`. Fixtures: one indexed inspection, one "crawled, not indexed" inspection, one performance page of 5 rows, one token response with the token replaced by `test-token`.
2. Fragment: `Connectors:GoogleSearchConsole` with `Enabled` false, `BaseAddress` `https://searchconsole.googleapis.com/`, `RateLimit` 5 tokens, 5 per 1 second, `TermsUrl`, `TermsReviewedOnDate`; `SearchConsole` with `SiteUrl` `sc-domain:virtualeconomyindex.com`, `DailyInspectionLimit` 2000, `PerformanceRowLimit` 25000. The service account arrives as `SearchConsole__ServiceAccountJson`.
3. `ISearchConsoleClient.cs`: `Task<UrlInspectionResult> InspectUrlAsync(string absoluteUrl, CancellationToken cancellationToken)` and `IAsyncEnumerable<PagePerformanceRow> QueryPagePerformanceAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)` (pages through `startRow`); records `UrlInspectionResult(string CoverageState, string Verdict, bool IsIndexed, DateTime? LastCrawlTimeUtc)` (`IsIndexed` = verdict `PASS`) and `PagePerformanceRow(string Path, int Impressions, int Clicks)`.
4. `GoogleServiceAccountTokenProvider.cs`: builds the signed assertion with `System.Security.Cryptography.RSA` (RS256) from the service account's private key, exchanges it, and caches the token until 5 minutes before expiry. No Google client package is added.
5. `GoogleSearchConsoleClient.cs`, `GoogleSearchConsoleServiceCollectionExtensions.cs` (`AddGoogleSearchConsole`, using `AddConnectorHttpClient` of ING-003 with the name `GoogleSearchConsole`), `GoogleSearchConsoleModule.cs`. HTTP 429 and 403 pause through the shared handler.
6. Tests from fixtures: both inspection results; paging of performance rows; the token is requested once for two calls and again after expiry (`FakeTimeProvider`); the assertion verifies with the test key's public half; 429 throws `ConnectorPausedException`; the private key and token never appear in logs.

**Acceptance.**
- [ ] No test or fixture contains a real key, token or site other than the placeholder.
- [ ] `README.md` and the completion note list the five "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Writing to the database (ING-049, ING-054). The BigQuery bulk export of HOST-7 (workstream VAL). Sitemap submission.

### ING-052 Link graph job

- Phase: 1
- Size: L
- Model: senior
- Provides: job:LinkGraphJob
- Depends on: DAT-090, ING-001, ING-040, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/LinkGraphJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.LinkGraphJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/LinkGraphJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `LinkGraphJob`), 8 (`LinkGraph:*`) and 9.7; `docs/07-data-model.md` section 2.4 (`internal_links`, `link_graph_reports`, `page_index_states`: `inbound_link_count`, `click_depth`, `links_checked_at_utc`; `url_redirects`); `docs/03-search-engine-optimisation-playbook.md` sections 4.6 and 6.6; this file, "Rules for every task in this file"

**Goal.** Each night the link graph job crawls our own rendered pages, stores the internal link graph, gives every page its inbound link count and click depth, and writes the orphan report that the indexation gate depends on.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:LinkGraphJob` with `DailyAtUtc` `01:30`; `LinkGraph` with `BaseAddress` `https://virtualeconomyindex.com` (there is no internal address on shared hosting; the crawl requests the public site), `PublicHost` `virtualeconomyindex.com`, `RequestsPerSecond` 10, `MinimumInboundLinks` 5, `MaximumClickDepth` 3, `MaximumFailedRequestPercent` 1.
2. Crawl set: every `page_index_states` row in `Indexable` or `NoIndex`, plus every URL of `/sitemap.xml` and its child files. Requests go to `BaseAddress` with the `Host` header set to `PublicHost` and the User-Agent `VirtualEconomyIndexLinkGraph/1.0`, through a named `HttpClient` `LinkGraph` behind a token bucket of `RequestsPerSecond`. Redirects are not followed. The crawl runs in steps (TECH-4): at 10 requests per second a step of `Jobs:StepBudgetSeconds` (45) covers about 450 pages, so the crawl position is saved in `SavedState` and resumes from that saved state at the next `/jobs/run` call until the crawl set is done. As architecture section 4.1 ("Chunked backfills") requires, the links found so far are written under the run's identifier during the run and made visible in the final step; write them to `internal_link_candidates` (DAT-090) under the run's identifier, and in the final step replace `internal_links` with that run's rows and delete them, in one transaction.
3. `AnchorExtractor.cs` (static, `AngleSharp`): every `a[href]` that is relative or on `PublicHost`; drop the fragment and query string, add the trailing slash; skip `mailto:`, `/go/`, `/account/` and `/search/`. Count repeats per target.
4. Target status: a `page_index_states` row in `Indexable` or `NoIndex` is `Available`, in `Hidden` is `Hidden`; a path in `url_redirects` is `Redirect`; any other path is requested once: 200 is `Available`, otherwise `NotFound`.
5. When more than `MaximumFailedRequestPercent` of the crawl-set requests fail (network error or status 5xx), stop: keep the previous graph, write no report, throw.
6. Otherwise, in one transaction: replace `internal_links`; per page set `inbound_link_count` (distinct `Indexable` source pages linking to it), `click_depth` (breadth-first from `/`, null when unreachable) and `links_checked_at_utc`; upsert `link_graph_reports` by `report_date` with the eight counts of data model section 2.4 computed for `Indexable` pages against `MinimumInboundLinks` and `MaximumClickDepth`, and `passes_check`.
7. Log pages crawled, links found and each count; `Warning` when any count is above zero.
8. Tests with a stub handler serving a 7-page site and a sitemap: counts and depths against a hand-drawn graph; links from `NoIndex` pages do not count as inbound; a link to a hidden page, a redirect and a missing page each raise their count; an unlinked sitemap URL; 2 percent failures keep the old graph; anchor normalisation cases; a rerun on the same day replaces the report row.

**Acceptance.**
- [ ] `internal_links` is never left half-written: the switch to the new graph is one short transaction in the final step (test with a forced failure, and a test that resumes a crawl from `SavedState`).
- [ ] The job sends no request to any host other than `BaseAddress`.
- [ ] Rule 9 commands pass.

**Out of scope.** Fixing orphans (link modules, workstreams WEB and SEO). The crawl test of the SEO workstream. External link checking.

### ING-053 Crawler log analysis job (superseded by SEO-038)

- Phase: 1
- Size: S
- Model: fast
- Provides: none
- Depends on: none
- Locks: none
- Owned paths: `docs/tasks/done/ING-053.md`
- Read first: `docs/01-decisions.md` SEO-8; `docs/06-architecture.md` section 4.2 (paragraph "Removed jobs") and section 9.7 ("Crawler hit recorder")

**Goal.** None: this task is superseded and is not built. It was to read the previous day's IIS access log of the simply.com suite into `crawler_hits_daily`. simply.com shows and offers those log files only in its control panel, never in the web space (support article https://www.simply.com/en/support/faq/php/333-php-error-messages-logs-and-log-files/, verified 2026-12-19), so the application can never read them. By the owner's decision of 2026-12-19 (SEO-8, "Record crawler hits in the app") the crawler hit recorder of task SEO-038 in `docs/tasks/SEO-search-plumbing.md`, with the writer of DAT-087, records verified crawler hits into `crawler_hits_daily` and `page_index_states.last_crawled_at_utc` from inside the application; nothing is left for a daily job to aggregate. The tasks that waited for `job:CrawlerLogAnalysisJob` (ING-054, SEO-035, SEO-037) now depend on `seo:crawler-hit-recorder`. The completion note `docs/tasks/done/ING-053.md` records the supersession, so no agent picks this task up.

**Steps.**
1. None. The identifier is kept because identifiers are never reused (`docs/tasks/README.md`).

**Acceptance.**
- [ ] `docs/tasks/done/ING-053.md` exists and says "superseded".

**Out of scope.** Everything: no folder `Worker/Jobs/CrawlerLogAnalysisJob/` and no fragment `Worker.CrawlerLogAnalysisJob.json` is created.

### ING-054 Indexation weekly check job

- Phase: 2
- Size: L
- Model: senior
- Provides: job:IndexationWeeklyCheckJob
- Depends on: ING-049, ING-051, ING-052, seo:crawler-hit-recorder, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexationWeeklyCheckJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexationWeeklyCheckJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexationWeeklyCheckJob/`
- Read first: `docs/06-architecture.md` sections 4.1, 4.2 (row `IndexationWeeklyCheckJob`) and 8 (`IndexationGate:*`, `SearchConsole:*`); `docs/07-data-model.md` section 2.4 (`indexation_checks`, `release_cohorts`, `page_index_states`, `crawler_hits_daily`, `link_graph_reports`); `docs/03-search-engine-optimisation-playbook.md` sections 2.5 and 2.6; `docs/01-decisions.md` SEO-2; this file, "Rules for every task in this file"

**Goal.** Every Monday one `indexation_checks` row per released cohort records the measurements of the weekly check and its decision, which is the only thing that lets the next cohort open.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:IndexationWeeklyCheckJob` with `DailyAtUtc` `07:00`, `DaysOfWeek` `Monday` (in batches, resuming from its saved state in `job_state` across `/jobs/run` calls); `IndexationGate` with `RequiredIndexedPercent` 70, `MinimumCohortAgeDays` 14, `MaximumCrawledNotIndexedPercent` 20, `StallIndexedPercent` 40, `StallCrawledNotIndexedPercent` 30, `StallMinimumAgeDays` 28, `SpotCheckPageCount` 200, `SpotCheckTolerancePercent` 10, `MaximumCrawlerErrorPercent` 0.5, `MaximumMedianCrawlerResponseMilliseconds` 200.
2. `check_date` = the Monday of the current week. The job is safe on any day (rule 3): everything below is an upsert for that date, and the two calls to Search Console (steps 4 and 5) are made only while the week's rows have a null `spot_check_page_count`.
3. Per cohort that is `Open` or `Closed`, from `page_index_states` without pruned pages: submitted, indexed, "crawled, not indexed" and "discovered, not indexed" counts by `search_engine_coverage_state`, the two shares, `cohort_age_days`.
4. Spot check: `SpotCheckPageCount` random released pages across cohorts through `ISearchConsoleClient.InspectUrlAsync`; update their `search_engine_*` columns; store both spot-check counts per cohort.
5. Performance import: `QueryPagePerformanceAsync` for the last 90 and the last 180 days; write `search_impressions_last_90_days`, `search_impressions_last_180_days`, `search_clicks_last_180_days` (0 for released pages absent from the result) and `search_performance_imported_at_utc`.
6. From `crawler_hits_daily` (verified `Googlebot`, last 7 days; the rows are written by the crawler hit recorder of SEO-038, decision SEO-8): `crawler_error_share` and `median_crawler_response_milliseconds` (the request-weighted mean of the stored medians, which are themselves merged approximations, architecture section 9.7 item 3). `passes_link_graph_check` = the newest `link_graph_reports.passes_check`. Update `release_cohorts.indexed_share`.
7. Decision through `IndexationDecisionRule.cs` (static, pure): `OpenNextCohort` when every threshold of search playbook section 2.5 is met, the "discovered" share is not above the previous week's, the spot-check share agrees with the indexed share within `SpotCheckTolerancePercent`, and `passes_core_web_vitals` and `passes_search_engine_update_check` are both 1; `Stall` by the two conditions of section 2.6; otherwise `Hold`. `passes_all_checks` accordingly.
8. Upsert by `(cohort_identifier, check_date)` with `source_name` `UrlInspection`. Never change a row whose `source_name` is `ManualEntry`, and never write `passes_core_web_vitals`, `passes_search_engine_update_check` or `note`; the decision is recomputed from their current values, so the owner enters them and the job applies them at its next run.
9. On failure: `Warning`, no row for the week. Log measurements and decision per cohort. The job never opens a cohort.
10. Tests: the decision rule on each side of every threshold; null hand-entered columns give `Hold`; a `ManualEntry` row is untouched; a rerun in the same week spends no further client calls; pruned pages are left out of both sides.

**Acceptance.**
- [ ] No statement in the folder updates `release_cohorts.status` or `cohort_identifier`.
- [ ] A second run in the same week makes zero client calls (test with a counting fake).
- [ ] Rule 9 commands pass.

**Out of scope.** Opening the cohort (ING-050). Entering Core Web Vitals and update status (owner, by hand or through `seo:cohort-administration`). The log file `docs/tasks/done/indexation-log.md` of the playbook (the table replaces it).

### ING-055 Page pruning job

- Phase: 2
- Size: M
- Model: standard
- Provides: job:PagePruningJob
- Depends on: ING-040, ING-054, ING-029, contract:DatabaseFixture, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/PagePruningJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.PagePruningJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/PagePruningJob/`
- Read first: `docs/06-architecture.md` sections 4.1, 4.2 (row `PagePruningJob`) and 8 (`Pruning:*`); `docs/07-data-model.md` section 2.4 (`page_index_states`, including the "State rule" paragraph); `docs/03-search-engine-optimisation-playbook.md` section 2.7; `docs/01-decisions.md` URL-5, SEO-2; this file, "Rules for every task in this file"

**Goal.** Once a month, released pages that keep failing their data-quality rule or earn no search traffic return to `NoIndex`, with a hard limit that stops a faulty rule from pruning the site.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:PagePruningJob` with `DailyAtUtc` `04:30`, `DayOfMonth` 1; `Pruning` with `FailedDataQualityDays` 14, `NotIndexedDays` 90, `LowTrafficDays` 180, `LowTrafficMaximumImpressions` 10, `MaximumPagesPerRun` 500, `RunOnAnyDay` false.
2. Day guard (rule 3): when today's day of month differs from `Jobs:PagePruningJob:DayOfMonth` and `RunOnAnyDay` is false, return `JobStepResult.Completed(0, 0, "not scheduled today")`.
3. Candidates: `state` `Indexable`, non-null `cohort_identifier`, null `pruned_at_utc`. `PruningRule.cs` (static, pure) returns the first matching reason: `FailedDataQuality` when `data_quality_failed_since_date` is at least `FailedDataQualityDays` old; `NotIndexedWithoutImpressions` when `released_at_utc` is at least `NotIndexedDays` old, `search_engine_is_indexed` is 0 and `search_impressions_last_90_days` is 0; `IndexedWithoutClicks` when `search_engine_first_indexed_at_utc` is at least `LowTrafficDays` old, `search_clicks_last_180_days` is 0 and `search_impressions_last_180_days` is below `LowTrafficMaximumImpressions`. A null input never matches. Page types `ItemList`, `Collection`, `Index` and `Marketplace` are exempt from the second and third reason.
4. When more than `MaximumPagesPerRun` pages qualify: log at `Critical` with the count per reason, prune nothing, return `FailedCount` = the count.
5. Otherwise, in one transaction: set `pruned_at_utc` = now, `prune_reason`, `state` `NoIndex`, `content_changed_at_utc` = now; write one entity tag per page with `purgesEdge` true. The page keeps its URL, its cohort and its sitemap file name. Log pages pruned per reason.
6. Rule 13 tests, plus: one page per reason; a hub is exempt from the traffic reasons but not from the first; null impressions do not prune; 501 qualifying pages prune nothing; an already pruned page is skipped; the day guard.

**Acceptance.**
- [ ] No pruned row changes `url_path`, `cohort_identifier` or `sitemap_file_name`.
- [ ] Every threshold is a `Pruning:*` key.
- [ ] Rule 9 commands pass.

**Out of scope.** Re-entry of a pruned page (`seo:cohort-administration`). Removing pages (never, URL-5).

### ING-056 Steam news feed client

- Phase: 1
- Size: S
- Model: fast
- Provides: connector:SteamNewsFeed
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/GameUpdates/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamNewsFeed.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/GameUpdates/`
- Read first: `docs/06-architecture.md` sections 4.2 (row `GameUpdateMonitorJob`) and 8 (`GameUpdates:Sources:*`); `docs/08-data-sources-and-compliance.md` sections 1.2, 1.3, 2.10 (the Steam Web API paragraph) and 3; `docs/01-decisions.md` DATA-4; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** A small client returns the newest official news posts of a game from Steam's public news feed, so the update monitor can detect a game update within minutes.

**Steps.**
1. Follow C1 to C3 and C8. Verify on Valve's documentation of the Steam Web API: (a) that `GET https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=730&count=20&maxlength=1&format=json` is documented and needs no key; (b) the fields `appnews.newsitems[]` with `gid`, `title`, `url`, `date` (Unix seconds), `feedname`, `feedlabel`; (c) which `feedname` values mark official posts (believed `steam_community_announcements`); (d) the terms of use on automated polling. If the endpoint needs a key or a session, stop and report (connector procedure C1). Never send the Steam Web API key or a cookie.
2. Fragment: `Connectors:SteamNewsFeed` with `Enabled` false, `BaseAddress` `https://api.steampowered.com/`, `PollingIntervalSeconds` 300, `RateLimit` 1 token, 1 per 60 seconds, `AttributionText`, `TermsUrl`, `TermsReviewedOnDate`; `GameUpdates:Sources:cs2` with `NewsFeedUrl` (the path and query above), `OfficialFeedNames` (the verified list). No `Marketplaces` and no `Jobs` section.
3. Classes: `IGameNewsFeedSource` (`Task<IReadOnlyList<GameNewsPost>> GetLatestAsync(string gameSlug, CancellationToken cancellationToken)`), `GameNewsPost(string SourceKey, string Title, string Url, DateTime PublishedAtUtc, string FeedName)`, `SteamNewsFeedClient`, `SteamNewsFeedResponseParser` (static, pure), `SteamNewsFeedServiceCollectionExtensions` (`AddSteamNewsFeed`, using `AddConnectorHttpClient`), `SteamNewsFeedModule`. Only posts whose `feedname` is in `OfficialFeedNames` are returned; a game without a configured source returns an empty list; `Enabled` false returns an empty list without a request.
4. Tests from the fixture: official posts only; Unix time to Coordinated Universal Time; malformed item skipped; HTTP 429 pauses; disabled sends nothing; no `Cookie` and no `key` parameter in any request.

**Acceptance.**
- [ ] No request carries a key, a cookie or an `Authorization` header (test).
- [ ] `README.md` and the completion note list the four "Verify" results.
- [ ] Rule 9 commands pass.

**Out of scope.** Writing `game_updates` (ING-057). Patch-note text (never stored; only title and link). Other games' feeds (EXP).

### ING-057 Game update monitor job

- Phase: 1
- Size: M
- Model: senior
- Provides: job:GameUpdateMonitorJob
- Depends on: ING-056, ING-035, contract:ISlugAllocator, contract:DatabaseFixture, table:urls-indexation-search-content, table:indexes-movers-capitalisation, table:accounts-and-retention-features
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/GameUpdateMonitorJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.GameUpdateMonitorJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/GameUpdateMonitorJob/`
- Read first: `docs/06-architecture.md` sections 4.2 (rows `GameUpdateMonitorJob`, `IndexCalculationJob`) and 8 (`GameUpdates:*`); `docs/07-data-model.md` sections 2.4 (`game_updates`), 2.3 (`index_values`) and 2.5 (`notification_outbox`); `docs/04-traffic-growth-and-retention-playbook.md` section 3.5; this file, "Rules for every task in this file"

**State on 2026-12-22.** Only the reader of the feed exists (ING-056). Missing: the job.

**Goal.** A new official game update, or a sharp index move, is recorded within 5 minutes, starts event mode, speeds up the indicative index and tells the owner once.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:GameUpdateMonitorJob` with `IntervalSeconds` 300; `GameUpdates` with `HeadlineIndexSlug` `cs2-100`, `ConsecutiveFailureErrorCount` 12, `EventMode` (`IndexMovePercent` 4, `WindowHours` 6, `DurationHours` 24, `IndexIntervalSeconds` 900) and `OwnerNotification` (`ChannelType` `Telegram`, `TemplateName` `OwnerGameUpdate`; the recipient is read from `Distribution:ControlBot:OwnerChatIdentifier`).
2. New posts: for each post of `IGameNewsFeedSource`, insert `game_updates` by `(game_identifier, 'SteamNewsFeed', SourceKey)` when absent: `update_type` `GameUpdate`, `title`, `source_url`, a slug from `ISlugAllocator`, `published_at_utc`, `detected_at_utc` = now, `status` `Detected`, `index_value_before` = the headline index's `current_value`, `event_mode_started_at_utc` = now. On the very first run (no `SteamNewsFeed` row for the game) posts are stored without event mode and without notification.
3. Index move: compare the newest hourly `index_values` row of each `Live` index with the newest row at least `WindowHours` old. When the absolute change exceeds `IndexMovePercent` and no `game_updates` row has an open event mode, insert one row with `update_type` `Other`, `source_name` `Manual`, `source_key` `index-move:<index slug>:<yyyy-MM-dd>`, `status` `Ignored`, and event mode started. One per index and day.
4. End: set `event_mode_ended_at_utc` = start plus `DurationHours` on rows whose window has passed.
5. While any row has an open event mode and the headline index's `current_value_at_utc` is older than `IndexIntervalSeconds`, call `IIndexCalculationRunner.CalculateAsync` (the hourly job keeps its own schedule; its upsert makes the extra calls harmless).
6. Owner notification: one `notification_outbox` row per inserted update or index move, `INSERT IGNORE` on `deduplication_key` `game-update:<identifier>`, `status` `Pending`, payload with title, link, index slug and change. Skipped when the recipient is empty.
7. A failed feed request fails the run (retry next tick); after `ConsecutiveFailureErrorCount` failed runs in a row (from `job_runs`) log at `Error`. Log posts seen, new updates, event mode changes.
8. Rule 13 tests with a fake feed and a fake runner: a new post creates one row, one outbox row and event mode; the same post again creates nothing; first run stores quietly; a 5 percent move starts event mode once per day; the runner is called only inside an open window and only when the value is old; the window closes after 24 hours.

**Acceptance.**
- [ ] A repeated run with the same feed inserts nothing and notifies nobody.
- [ ] The job never edits `Jobs:IndexCalculationJob:*`.
- [ ] Rule 9 commands pass.

**Out of scope.** Drafting the release page, chart posts and the press note (`job:EventResponseJob`, GRO). The message template `OwnerGameUpdate` and its sending (`NotificationDispatchJob`, workstream ACC). Scheduled events entered by hand.

### ING-058 Index-state rules: marketplace profile and comparison pages

- Phase: 1
- Size: M
- Model: standard
- Provides: none
- Depends on: ING-040, ING-046, ING-036, contract:IMarketplaceFeeScheduleProvider, contract:DatabaseFixture, table:marketplaces-and-prices, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexStateEvaluationJobMarketplaceRules/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexStateMarketplaceRules.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexStateEvaluationJobMarketplaceRules/`
- Read first: `docs/02-product-specification.md` sections 3.12 and 3.13 ("Gate" lines); `docs/03-search-engine-optimisation-playbook.md` sections 2.2 and 7.3; `docs/07-data-model.md` section 2.4 (`page_index_states`, `content_pages`); `docs/06-architecture.md` section 8 (`Marketplaces:*:Fees:*`); `docs/01-decisions.md` section 5, MON-5; this file, "Rules for every task in this file"

**Goal.** Marketplace profile pages and the chosen comparison pages get their `page_index_states` rows and data-quality results through two more rule classes of `IndexStateEvaluationJob`.

**Steps.**
1. Fragment: `IndexationGate:Rules` with `Marketplace` (`MinimumPricedItems` 500, `MaximumFeeAgeDays` 90, `MinimumReviewWords` 400) and `MarketplaceComparison` (`MinimumSharedItems` 500, `MinimumSharedIndexConstituents` 50, `MinimumHistoryDays` 14); `IndexationGate:ComparisonPairs`, an empty list of `<a>-vs-<b>` slugs in alphabetical order (the 10 pairs are chosen by content task, search playbook section 7.3); `Content:Directory` is read, not defined.
2. `MarketplacePageRowsStep.cs` (`IIndexStateEvaluationStep`, Order 150): insert the missing row for every displayed marketplace (`/marketplaces/{slug}/`, page type `Marketplace`) and every configured pair whose two slugs exist (`/marketplaces/{a}-vs-{b}/`, page type `MarketplaceComparison`, `entity_identifier` = the first marketplace); a pair not in alphabetical order is a configuration error.
3. `MarketplacePageRule.cs` (`IPageDataQualityRule`): at least `MinimumPricedItems` items with a current price on the marketplace; `Fees:VerifiedOnDate` set and at most `MaximumFeeAgeDays` old; a published `MarketplaceProfile` content page whose Markdown body has at least `MinimumReviewWords` words.
4. `MarketplaceComparisonPageRule.cs`: both profile pages are `Indexable`; at least `MinimumSharedItems` items with a current price on both; at least `MinimumSharedIndexConstituents` current index constituents priced on both; both have `price_rollups_daily` rows on at least `MinimumHistoryDays` days.
5. States need no code here: step 900 of ING-040 covers every page type with a registered rule. Registration through `MarketplaceRulesServiceCollectionExtensions.cs` and `MarketplaceRulesModule.cs`; nothing in `Jobs/IndexStateEvaluationJob/` is edited.
6. Tests: each condition of both rules on each side of its threshold; a marketplace with `DisplayEnabled` false gets no new row; an unordered pair is rejected; affiliate status is never read (MON-5).

**Acceptance.**
- [ ] No rule reads `AffiliateEnabled` or `AffiliateUrlTemplate`.
- [ ] Every threshold is an `IndexationGate:Rules:*` key.
- [ ] Rule 9 commands pass.

**Out of scope.** The pages themselves (workstream WEB). Choosing the pairs and writing the reviews (CNT). Cohort entry (ING-050).

### ING-059 ByMykel catalogue: merge records that share a market hash name

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: ING-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Catalogue/CounterStrike2/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Catalogue/CounterStrike2/`
- Read first: `docs/01-decisions.md` DATA-8; `docs/tasks/done/ING-005.md`; `docs/07-data-model.md` section 2.1 (`item_variants`); this file, "Rules for every task in this file"

**Goal.** The live ByMykel files validate and produce one snapshot variant per `market_hash_name` (decision DATA-8), so `CatalogueImportJob` can import them. ING-005 found 1,322 names that occur on more than one record of `skins_not_grouped.json`; its rule "no duplicate `market_hash_name`" rejects every live download.

**Steps.**
1. Remove "no duplicate `market_hash_name`" from the validation of `ByMykelCatalogueClient`. Every other validation rule stays.
2. When the snapshot is built, keep the first record in file order for each non-null `market_hash_name` and drop the later records with the same name from the variant list. Records with a null `market_hash_name` are never merged. Skins whose variants were all dropped stay in the skin list.
3. Log at Information, once per snapshot, the number of names that had duplicates and the number of records dropped.
4. Tests in the existing test folder, with a fixture variant of `skins_not_grouped.json` (a copy of the existing cut plus three records: two that repeat an existing name, one of them under another skin, and one with a null name): the snapshot validates; each name occurs once; the first record wins; the null-name record is kept; the content hash still covers the raw file bytes.
5. Update the folder's `README.md`: duplicates are merged per DATA-8.

**Acceptance.**
- [ ] No two snapshot variants share a non-null `market_hash_name` (test).
- [ ] A file with duplicate names no longer falls back to the last good copy (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Database writes (ING-020). Separate Doppler phase pages.

### ING-060 Connector contract: complete snapshots prepared over several steps

- Phase: 1
- Size: L
- Model: senior
- Provides: contract:ISnapshotPreparingConnector
- Depends on: ING-002, ING-018, ING-019, contract:DatabaseFixture
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Shared/Snapshots/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.ConnectorStorage.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Shared/Snapshots/`, `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Polling/`, `site/src/VirtualEconomyIndex.Worker/Jobs/ConnectorPollingJob/Health/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ConnectorPollingJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Polling/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ConnectorPollingJob/Health/`
- Read first: `docs/01-decisions.md` DATA-9, TECH-4 and TECH-13; `docs/06-architecture.md` sections 4.1, 4.2 (row `ConnectorPollingJob`), 5.1 (including "Snapshots prepared in steps"), 5.2, 8 (`Storage:*`, `ConnectorPolling:*`) and 9.2 ("Folders the application writes"); `docs/07-data-model.md` section 2.6 (`connector_health`); tasks ING-002, ING-018 and ING-019 and their completion notes; this file, "Rules for every task in this file" and "Connector procedure" (rule C6)

**Goal.** A complete-snapshot connector can prepare its snapshot over several `/jobs/run` calls: it downloads into its own folder under `App_Data/` and reads the file there, saving its position as its resume cursor, while the polling job neither fails nor writes nor delists; the job applies the snapshot, delisting included, only in the step that finds it complete (decision DATA-9). Connectors that do not opt in behave exactly as before. The first user is the Scryfall pilot connector (EXP-042), whose `default_cards` file of about 462 MB cannot be downloaded and read inside one 45-second step on the 2-core host.

**Steps.**
1. Contract, folder `Ingestion/Shared/Snapshots/` (namespace `VirtualEconomyIndex.Ingestion.Shared`; one type per file): `ISnapshotPreparingConnector.cs`, `SnapshotPreparationStatus.cs` and `SnapshotPreparation.cs`, member for member as in architecture section 5.1. `SnapshotPreparation` throws `ArgumentException` when `ResumeCursor` is longer than 500 characters (`connector_health.resume_cursor`) or `CompletedUnits` is negative. The interface comment states the rules of the section "Snapshots prepared in steps": return before `deadlineUtc`; the same cursor gives the same result; `Ready` also when the source is unchanged since the last staged snapshot; after `Ready`, `FetchAsync` emits the whole staged snapshot from the local file.
2. Connector folder: `ConnectorStorageOptions.cs` bound from `Storage` with `ConnectorDataDirectory` (`[Required]`, default `App_Data/connector-data`), fragment `Configuration/Ingestion.ConnectorStorage.json`. `IConnectorDataDirectory.cs` with `string GetDirectory(string connectorName)` and `ConnectorDataDirectory.cs`: a relative setting is combined with `IHostEnvironment.ContentRootPath` (the rule of `ByMykelCatalogueClient`), then the connector name is appended and the directory created; a connector name that is empty or contains a path separator, `..` or an invalid file name character throws `ArgumentException`. `ConnectorSnapshotsServiceCollectionExtensions.cs` (`AddConnectorSnapshots`, singleton) and `ConnectorSnapshotsModule.cs`.
3. Health: add to `IConnectorHealthRecorder` the method `Task RecordInProgressAsync(string connectorName, DateTime attemptedAtUtc, string? resumeCursor, CancellationToken cancellationToken)` and implement it in `ConnectorHealthRecorder` as one `INSERT … ON DUPLICATE KEY UPDATE` by `connector_name` that sets `last_attempt_at_utc`, `resume_cursor = COALESCE(@resumeCursor, resume_cursor)` and `circuit_state` (as ING-018 step 3), and leaves `last_success_at_utc`, `last_status_code`, `consecutive_failure_count`, `last_error` and the five counts unchanged; a first row is inserted with `last_success_at_utc` null, `consecutive_failure_count` 0 and counts 0. Update the test doubles `RecordingHealthRecorder` and `OfflineServices` in the polling test folder.
4. Options: add `MinimumSnapshotApplySeconds` (`[Range(0, 600)]`, default 20) to `ConnectorPollingOptions` and to the fragment `Worker.ConnectorPollingJob.json`.
5. `ConnectorPollingJob`: after the kill switch, the game, the marketplace row and the stored cursor (unchanged steps (a) to (c) of ING-019), when the connector implements `ISnapshotPreparingConnector`:
   - when `Capabilities.ReturnsCompleteSnapshot` is false, throw `InvalidOperationException` naming the connector (a preparing connector must return a complete snapshot);
   - call `PrepareSnapshotAsync(fetchContext, context.DeadlineUtc, cancellationToken)`. A `ConnectorPausedException` is handled as today. Any other exception is a failed poll under the existing failure rule: nothing written, outcome recorded as failed with no cursor (the stored cursor stays), exception rethrown;
   - `InProgress`: call `RecordInProgressAsync` with the returned cursor; do not call `FetchAsync` or `IObservationChangeWriter`; log at `Information` the connector, `Summary`, `CompletedUnits` and `TotalUnits`; return `JobStepResult.Continue` with saved state `{"snapshotInPreparation":true}`, processed 0, failed 0, remaining `TotalUnits - CompletedUnits` cut to `int` (null when `TotalUnits` is null) and a summary that starts with `snapshot in preparation`;
   - `Ready` with less than `MinimumSnapshotApplySeconds` left before `context.DeadlineUtc`: call `RecordInProgressAsync` with the returned cursor and return `Continue` with the summary `snapshot ready; applied at the next step`;
   - `Ready` otherwise: rebuild the fetch context with the returned cursor and continue with the unchanged steps (d) to (g): enumerate, match, write with `IsCompleteSnapshot` as today, record the outcome. The outcome's cursor is the last non-null `NextResumeCursor` of the emitted observations, else the cursor returned by the preparation, whether the emission succeeds or fails, because the preparation itself succeeded. An emission that does not finish before the deadline is a failed complete snapshot exactly as today (nothing written, nothing delisted); the next step starts again from `Ready`.
   A connector that does not implement the interface follows the existing code path unchanged; the saved state of a step is not read by the job (the cursor in `connector_health` is the only position).
6. Update the class comment of `ConnectorPollingJob` to describe the prepared-snapshot path. Do not change `Writing/` or `Matching/`: delisting stays the rule of ING-017 (a listed variant absent from the batch of a complete snapshot), which is correct because the whole snapshot is emitted in one step.
7. Tests, never using the network (rule 8):
   - Unit (polling test folder, a scripted fake that implements `ISnapshotPreparingConnector`): three `InProgress` answers then `Ready` — the first three steps return `Continue`, never call `FetchAsync` or the writer, and pass each returned cursor to `RecordInProgressAsync`, and the next step receives that cursor in its fetch context; the `Ready` step calls the writer once with `IsCompleteSnapshot` true; `Ready` with too little time left returns `Continue` without calling `FetchAsync`; a throwing preparation calls neither the writer nor `RecordInProgressAsync` and rethrows; `ReturnsCompleteSnapshot` false fails with the connector name; with the kill switch off `PrepareSnapshotAsync` is never called; an emission stopped by the step deadline writes nothing and still stores the preparation's cursor; the existing tests of a connector without the interface pass unchanged.
   - Integration (`[Trait("Category", "Integration")]`, `DatabaseFixture`, `FakeTimeProvider`): a test connector in the test folder prepares from the fixture file `Fixtures/stepped-snapshot-2026-12-19.jsonl` (one observation per line in the shape of `MarketplaceObservation`, made from market hash names of the sample data and one name the sample data lists for the marketplace but the file leaves out) by copying a fixed number of lines per step into a staged file in a temporary `IConnectorDataDirectory`, with the line position as its cursor. While it is in preparation, `price_observations` and `marketplace_listing_summaries` of the marketplace are unchanged and no delisting observation exists; after the `Ready` step the changed rows are written and the left-out variant is delisted exactly once; a second complete run with the same file changes no row (rule 13 b).
   - Health (integration): `RecordInProgressAsync` after a success keeps `last_success_at_utc`, the counts and `consecutive_failure_count` and sets the cursor and the attempt time; after a failure it keeps the failure count; on a new connector it inserts a row with null `last_success_at_utc`.
   - `ConnectorDataDirectory` (unit): relative and absolute settings, the directory is created, a name with `..` or a separator throws.

**Acceptance.**
- [ ] No file in `Ingestion/Shared/Snapshots/` references Entity Framework Core or `MySqlConnector` (rule 4).
- [ ] A connector without `ISnapshotPreparingConnector` produces the same writes, outcomes and step results as before (the existing polling tests pass unchanged).
- [ ] While a snapshot is in preparation no `price_observations` row is written and no variant is delisted (integration test).
- [ ] Rule 9 commands pass.

**Out of scope.** The Scryfall connector and its download and parse logic (EXP-042). Changing the delisting rule or the writer (ING-017). Deleting old files in a connector's folder (each connector manages its own folder). A limit on how long a preparation may take: `/owner/status/` already warns when a job has pending work for more than one hour and when a connector has no success for 3 intervals (architecture section 9.7).

### ING-061 Source history contract and Skinport sales history client

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:ISourceHistoryClient, connector:SkinportSalesHistory
- Depends on: ING-003, ING-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/History/Contract/`, `site/src/VirtualEconomyIndex.Ingestion/History/SkinportSalesHistory/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SkinportSalesHistory.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/Contract/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/SkinportSalesHistory/`
- Read first: `docs/01-decisions.md` DATA-1, DATA-4, DATA-10; `docs/08-data-sources-and-compliance.md` section 2.2; https://docs.skinport.com/sales/history; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** One contract for every history source, and its first implementation: Skinport's sales statistics for every Counter-Strike 2 item in one call, which fill the 30-day and 90-day tiles on launch day.

**Steps.**
1. `History/Contract/`: `ISourceHistoryClient` (`string SourceName { get; }`, `bool SupportsPerItemSeries { get; }`, `Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)`, `Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken)`); records `SourceDailyPoint(DateOnly Date, string PriceKind, decimal Price, string CurrencyCode, int? Volume)` and `SourceWindowStatistic(string MarketHashName, short WindowDays, decimal? Minimum, decimal? Maximum, decimal? Average, decimal? Median, int Volume, string CurrencyCode)`; `AddSourceHistoryClient<TClient>(this IServiceCollection services, IConfiguration configuration)` that calls `AddConnectorHttpClient` (ING-003) and registers the client as `ISourceHistoryClient`. A client that has no per-item series throws `NotSupportedException` from `GetDailySeriesAsync`.
2. `History/SkinportSalesHistory/SkinportSalesHistoryClient.cs`: `GET /v1/sales/history?app_id=730&currency=USD` with `Accept-Encoding: br`. Map `last_24_hours`, `last_7_days`, `last_30_days`, `last_90_days` to windows 1, 7, 30, 90; skip a window whose `volume` is 0. `SupportsPerItemSeries` false.
3. Fragment `Ingestion.SkinportSalesHistory.json` by procedure C4 with `Enabled` **true**, `BaseAddress` `https://api.skinport.com/`, `RateLimit` 1 token per 300 seconds (the 8 requests per 5 minutes are shared with the Skinport price connector), `AttributionText` `Sales statistics from Skinport`.
4. Procedure C1 to C3 (fixture of at most 50 items, including one with a zero-volume window and one with null prices).

**Acceptance.**
- [ ] The client sends `Accept-Encoding: br` and parses the fixture into four windows per item (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Storing (ING-062). The Skinport price connector (ING-005), which is not changed.

### ING-062 Source history import job

- Phase: 0
- Size: L
- Model: senior
- Provides: job:SourceHistoryImportJob
- Depends on: ING-061, contract:ISourceHistoryWriter, contract:DatabaseFixture, table:catalogue, table:urls-indexation-search-content, table:source-history
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/SourceHistoryImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.SourceHistoryImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/SourceHistoryImportJob/`
- Read first: `docs/01-decisions.md` TECH-4, DATA-10; `docs/07-data-model.md` sections 2.1, 2.4 (`page_index_states`, `release_cohorts`); this file, "Rules for every task in this file"

**Goal.** Every registered `ISourceHistoryClient` is imported into `source_price_daily` and `source_sales_statistics` in 45-second steps, cohort pages first, so pages have history from launch day.

**Steps.**
1. Rule 3 files. Fragment: `Jobs:SourceHistoryImportJob` with `Enabled` true, `IntervalSeconds` 300, `RunAtStartup` true; `SourceHistoryImport` with `StatisticsRefreshHours` 6, `SeriesRefreshDays` 30, `VariantsPerStep` 50. Also set `Jobs:SourceHistoryImportJob:TimeoutSeconds` 45, so that a long import returns to the back of the runner's queue after each step and never holds a whole call.
2. Step A, window statistics: for each client, at most once per `StatisticsRefreshHours`, call `GetWindowStatisticsAsync`, map names to variants with `GetVariantIdentifiersAsync`, and upsert. Log matched and unmatched counts.
3. Step B, daily series: for each client with `SupportsPerItemSeries`, walk variants in this order and save the position in `SavedState` per client: variants of pages in the open cohort, then the next cohort (both highest `release_priority` first, as in the data model), then all other variants by `market_capitalisation` descending. A variant is skipped when its series from that source was imported less than `SeriesRefreshDays` ago. Each client is limited by its own rate limiter (ING-003). Fetch from all clients **at the same time** within the step (one task per client) and write their results one after the other through one database context: the Steam client may send one request per 12 seconds, so clients that run in turn would let Steam use the whole step and CSFloat would never start. Before waiting for a permit that cannot be granted before `context.DeadlineUtc`, a client's task ends and keeps its position. A variant whose first import succeeded is refreshed only after every variant has been imported once.
4. A `ConnectorPausedException` or a 404 for one variant skips that variant (logged) and continues; any other exception fails the step (rule 13 d).
5. Rule 13 tests, plus: cohort variants are imported before others; a paused source does not stop another source; a second run within `SeriesRefreshDays` makes no request; a client that waits on its limiter does not delay the other client (stub client with a delay, both make progress in one step).

**Acceptance.**
- [ ] No request is sent from a test (stub clients only).
- [ ] Rule 9 commands pass.

**Out of scope.** The clients themselves (ING-061, ING-063, ING-064). The backcast (ING-066).

### ING-063 Steam Community Market listing-page history client

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:SteamListingHistory
- Depends on: ING-061
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/History/SteamListingHistory/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamListingHistory.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/SteamListingHistory/`
- Read first: `docs/01-decisions.md` DATA-4, DATA-7, DATA-10; this file, "Rules for every task in this file" and "Connector procedure" (C1's stop rule for logged-in endpoints applies; an undocumented public page is allowed by DATA-4)

**Goal.** The full daily median sale price and sale count of each Counter-Strike 2 variant since its release, read from the public listing page that any visitor sees without logging in.

**Steps.**
1. `SteamListingHistoryClient.cs`: `GET /market/listings/730/{Uri.EscapeDataString(marketHashName)}`. The page embeds its data in the serialised query state; find the `prices` array of objects with `time` (Unix seconds), `price_median` and `purchases`, and the currency of the page (`eCurrency`, where 3 is euro and 1 is United States dollar; map others by the Steam currency list and record it in the README). Points are daily, and hourly for about the last 30 days: aggregate hourly points to one point per day (volume-weighted median of `price_median`, sum of `purchases`). Price kind `MedianSale`.
2. Fragment by C4 with `Enabled` **true**, `BaseAddress` `https://steamcommunity.com/`, `RateLimit` 1 token per 12 seconds, `Backoff:InitialPauseSeconds` 600, `AttributionText` `Steam Community Market median sale prices. Not affiliated with Valve Corporation.`
3. C3 fixture: if the host cannot be reached, build one page by hand containing the documented shape above (one item with daily and hourly points, one item with no sales) and say so in the completion note.
4. Tests: the fixture gives one point per day; hourly points of one day are aggregated; a page without a `prices` array returns an empty list; a 429 pauses (ING-003).

**Acceptance.**
- [ ] The client never sends a cookie (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The live Steam price connector (ING-014). Logged-in `pricehistory` (DATA-4).

### ING-064 CSFloat public history graph client

- Phase: 0
- Size: S
- Model: fast
- Provides: connector:CsFloatHistory
- Depends on: ING-061
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/History/CsFloatHistory/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.CsFloatHistory.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/CsFloatHistory/`
- Read first: `docs/01-decisions.md` MIN-4, DATA-4, DATA-10; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** About one year of daily average sale price and sale count per variant from CSFloat's keyless history graph.

**Steps.**
1. `CsFloatHistoryClient.cs`: `GET /api/v1/history/{Uri.EscapeDataString(marketHashName)}/graph`; each element has a day, `count` and `avg_price` in United States cents (verify field names and unit by C1; record them in the README). Price kind `AverageSale`, currency `USD`, price in dollars.
2. Fragment by C4 with `Enabled` **true**, `BaseAddress` `https://csfloat.com/`, `RateLimit` 1 token per 3 seconds (verify a tolerated rate; lower it if the first production hour shows 429), `AttributionText` `CSFloat sale history`.
3. C3 fixture and tests: parse, empty array, 429 pause.

**Acceptance.**
- [ ] Prices are stored in dollars, not cents (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The keyed CSFloat price connector (phase 2).

### ING-065 European Central Bank history import and switch-on

- Phase: 0
- Size: S
- Model: fast
- Provides: job:ExchangeRateHistoryImport
- Depends on: ING-011, contract:DatabaseFixture, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/ExchangeRates/`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/ExchangeRates/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.EuropeanCentralBank.json`, `site/src/VirtualEconomyIndex.Worker/Jobs/ExchangeRateHistoryImportJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.ExchangeRateHistoryImportJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/ExchangeRateHistoryImportJob/`
- Read first: `docs/01-decisions.md` DATA-7, DATA-10; `docs/08-data-sources-and-compliance.md` section 2.11; this file, "Rules for every task in this file"

**Goal.** Every day's euro reference rate since 1999 is in the exchange rate table, so euro-priced history converts to dollars at its own day's rate.

**Steps.**
1. Rule 3 files; `DailyAtUtc` `16:30`, `RunAtStartup` true. The job downloads `eurofxref-hist.xml` through the European Central Bank client of ING-011 (add no second client). That client has no full-history method yet: add `GetFullHistoryAsync` (file `eurofxref-hist.xml`, configured like the two existing file names) to `IExchangeRateSource` and `EuropeanCentralBankClient`, with a fixture test; change nothing else in ING-011's files, parses it in steps and upserts the rates the daily connector stores, then on later runs only the last 90 days (`eurofxref-hist-90d.xml`).
2. Set `Connectors:EuropeanCentralBank:Enabled` true in `Ingestion.EuropeanCentralBank.json` (owner approved all data sources, 2026-12-18).
3. Rule 13 tests with a cut fixture of the history file.

**Acceptance.**
- [ ] A rate for 2020-03-16 is read from the fixture (test).
- [ ] Rule 9 commands pass.

**Out of scope.** The currency selector.

### ING-066 History backcast job

- Phase: 0
- Size: M
- Model: senior
- Provides: job:HistoryBackcastJob
- Depends on: ING-062, ING-065, ING-030, contract:DatabaseFixture, table:source-history, table:marketplaces-and-prices
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/HistoryBackcastJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.HistoryBackcastJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/HistoryBackcastJob/`
- Read first: `docs/01-decisions.md` DATA-10, PROD-5; `docs/07-data-model.md` section 2.2 (`reference_price_daily`); `docs/02-product-specification.md` section 2.7 and section 4; this file, "Rules for every task in this file"

**Goal.** Every day before our archive's first daily close has a `reference_price_daily` row with `history_basis` `Backcast`, so charts, changes, highs and lows, liquidity and the index gate work on launch day.

**Steps.**
1. Rule 3 files; `IntervalSeconds` 3600; `HistoryBackcast:SourcePriority` `["SteamListingHistory", "CsFloatHistory"]`, `MaximumDays` 3650.
2. Per variant (batched, saved position): the first `Archive` day is the earliest `reference_price_daily` row with basis `Archive` (or tomorrow if none). For each earlier day with a point in `source_price_daily`, take the first source in `SourcePriority` that has a point, convert to dollars with that day's rate (or the most recent earlier rate), and upsert `open_price`, `high_price`, `low_price`, `close_price` = that price, `marketplace_count` 1, `total_quantity` = volume, `history_basis` `Backcast`. Days with no point are carried forward as `reference_price_daily` already does.
3. Never update or delete a row with basis `Archive` (the upsert's `ON DUPLICATE KEY UPDATE` applies only `WHERE history_basis = 'Backcast'`, written as `IF(history_basis = 'Backcast', incoming.x, x)`).
4. Rule 13 tests, plus: an `Archive` row is never changed; a euro point is converted at its own day's rate; Steam wins over CSFloat on a day both have.

**Acceptance.**
- [ ] No `Archive` row changes in any test.
- [ ] Rule 9 commands pass.

**Out of scope.** Index values for backcast days (ING-067). Labelling on pages (WEB-059).

### ING-067 Index backcast and the window-statistics history rule

- Phase: 0
- Size: M
- Model: senior
- Provides: job:IndexBackcastJob, rule:history-from-source-statistics
- Depends on: ING-066, ING-035, ING-040, contract:DatabaseFixture, table:source-history
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexBackcastJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexBackcastJob.json`, `site/src/VirtualEconomyIndex.Worker/Jobs/IndexStateEvaluationJob/Rules/SourceStatisticsHistory/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexBackcastJob/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexStateEvaluationJob/Rules/SourceStatisticsHistory/`
- Read first: `docs/01-decisions.md` PROD-3, PROD-5, DATA-10; `docs/tasks/done/ING-035.md`; `docs/tasks/done/ING-040.md`; this file, "Rules for every task in this file"

**Goal.** Index charts show history on launch day, and a variant with a source's 30-day window statistics counts as having 30 days of history before its daily series arrives.

**Steps.**
1. `IndexBackcastJob`: for each index, compute the daily close for each day before the first `Daily` `index_values` row, using `reference_price_daily` rows of either basis and the index calculator ING-035 uses (call it; never re-implement it, rule 10). Write `is_final` 1. If ING-035 exposes no way to compute a past day, stop and report.
2. History rule: if ING-040 exposes the shared definition "N days of history" as an extension point, add one that also accepts a `source_sales_statistics` row with `window_days` at least `IndexationGate:Rules:*:MinimumHistoryDays` and `volume` above 0. If it does not, stop and report the exact change ING-040's code needs.
3. Rule 13 tests.

**Acceptance.**
- [ ] A variant with only Skinport 30-day statistics passes the history part of the item gate (test).
- [ ] Rule 9 commands pass.

**Out of scope.** Changing ING-035's formula.

### ING-068 Steam Community Market live price from the price overview endpoint

- Phase: 0
- Size: M
- Model: standard
- Provides: connector:SteamCommunityMarketPriceOverview
- Depends on: ING-014, ING-063
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Ingestion/Connectors/SteamCommunityMarket/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.SteamCommunityMarket.json`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/SteamCommunityMarket/`
- Read first: `docs/08-data-sources-and-compliance.md` section 2.10; `docs/01-decisions.md` DATA-4, DATA-7, PROD-2; `docs/tasks/done/ING-014.md`; `docs/tasks/done/ING-063.md`; this file, "Rules for every task in this file" and "Connector procedure"

**Goal.** The most valuable Counter-Strike 2 variants have a live Steam price. The endpoint of ING-014, `market/search/render`, answers 404 since December 2026 (seen on 2026-12-16, and reported on 2026-12-10 at https://github.com/St0pfen/Steam-Market-REST-API-server/issues/30, which also reports that the price overview endpoint still works).

**Source facts.** `GET https://steamcommunity.com/market/priceoverview/?appid=730&currency=1&market_hash_name=<name>`. Undocumented, public, no login (allowed by DATA-4). One item per call. Believed answer: `{ "success": true, "lowest_price": "$1,234.56", "volume": "1,234", "median_price": "$1,230.00" }`; `lowest_price` or `volume` can be missing. Community reports put the limit near 20 requests per minute per address, shared with the history client of ING-063 (5 per minute), so this client sends at most 10 per minute.

**Steps.**
1. Replace the search crawl: `ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true)`; one request per name of `context.RequestedMarketHashNames`, starting after `context.ResumeCursor`. The cursor is `<index of the last completed name>|<pass start, ISO 8601>`; keep the `done|<pass start>` behaviour of ING-014.
2. Parser: remove the leading `$` and the thousands separators and parse with the invariant culture. Any other currency sign or format is a parse failure, counted and skipped, never guessed. `lowest_price` to `LowestPrice`, `CurrencyCode` `USD`, `Quantity` null (`volume` is sales in 24 hours, not listings). `success` false skips the name; the stored price stays. A skipped name still moves the cursor, so it can never hold up a pass. `success` true without `lowest_price` means nothing is listed, and stores a null price. Status 500 with `success` false is an unknown name: it is skipped and never retried.
3. Fragment: `Enabled` **true**, `RateLimit` 1 token per 6 seconds, `MaximumItemsPerCycle` 200, `PollingIntervalSeconds` 14400 (at about 7 requests a step, 500 names take longer than the 6 hours of PROD-5), `Backoff:InitialPauseSeconds` 1800, `IncludeInReferencePrice` true (PROD-2), `Jobs:ConnectorPollingJob:SteamCommunityMarket` `IntervalSeconds` 300 and `TimeoutSeconds` 45. Remove `PageSize`. Delete the search parser, its classes and its fixtures.
4. Fixtures by C3, built by hand from the shape above when the host cannot be reached; say so in the completion note.
5. Tests: dollar text with and without thousands separators; a euro text is rejected; a missing `lowest_price` gives a null price; a failed or unreadable answer is skipped and the pass moves on; unknown names cause no retry; the pass resumes after the cursor; a finished pass sends nothing until the interval has passed; HTTP 429 ends the run and keeps the cursor; no cookie is ever sent.

**Acceptance.**
- [ ] No reference to `search/render` remains in the folder outside the README's history note.
- [ ] No request is sent from a test.
- [ ] Rule 9 commands pass.

**Out of scope.** Daily history (ING-063). `itemordershistogram`, `pricehistory`, inventory calls and any logged-in endpoint.

## Added on 2026-12-22

What was built without a task of its own, and the gaps that are known.

### ING-069 Imported history: scaled to our own prices and without false jumps

- Phase: 1
- Size: M
- Model: standard
- Provides: feature:history-smoothing
- Depends on: ING-062, ING-063, ING-064, ING-066
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/HistoryBackcastJob/HistoryBackcastSeries.cs`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/HistoryBackcastJob/HistoryBackcastSeriesTests.cs`
- Read first: `docs/01-decisions.md` DATA; tasks ING-062 to ING-066

**Goal.** Added 2026-12-22 (project manager), after it was built. The graph of an item goes back further than our own prices, and a single odd sale does not look like a crash.

**Steps.**
1. A day is the median of the days around it, over more days for a source of averages.
2. The series is scaled to our own first close; a source far from it gives way to the next.
3. The averages of a game's own exchange keep every move and are not scaled.

**Acceptance.**
- [ ] The recorded series of a sticker has no false jump.
- [ ] A second run changes no row, and an archive row never changes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Naming the source under the graph (WEB-059).

### ING-070 A missed daily close is made up for the same day

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:late-daily-close
- Depends on: ING-036, ING-037
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/IndexDailyCloseJob/IndexDailyCloseJobIntegrationTests.cs`
- Read first: `docs/06-architecture.md` (jobs); task ING-036

**Goal.** Added 2026-12-22 (project manager), after it was built. When the site was down in the morning, the day still gets its index value.

**Steps.**
1. After the morning window the job writes a close that is missing and leaves an existing one alone.
2. The daily prices of that day are made up for in the same way, and the listing counts of the day stay current.

**Acceptance.**
- [ ] Before the window the job writes nothing; after it a missing close is written once.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Closes that stay provisional (ING-073).

### ING-071 One far-off listing never sets a price

- Phase: 1
- Size: S
- Model: standard
- Provides: feature:outlier-protection
- Depends on: calculator:ReferencePrice, ING-030
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Domain.Tests/Pricing/ReferencePriceCalculation/ReferencePriceCalculatorTests.cs`
- Read first: `docs/01-decisions.md` DATA; task ING-030

**Goal.** Added 2026-12-22 (project manager), after it was built. A single listing at a fantasy price no longer becomes the price of an item.

**Steps.**
1. Of two asks more than three times apart the lower one counts; an ask below the last close is never refused.
2. Only a price that two marketplaces agree on may refuse new observations.

**Acceptance.**
- [ ] One ask far above the last close gives no price.
- [ ] Two asks that agree outweigh the last close.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Prices of games with one official exchange.

### ING-072 A game shows itself once its prices are good

- Phase: 1
- Size: M
- Model: standard
- Provides: job:GameReleaseJob
- Depends on: read-model:GameListQuery, ING-030, ING-040
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/GameReleaseJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.GameReleaseJob.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/GameReleaseJob/`
- Read first: `docs/expansion/how-to-add-a-game.md`

**Goal.** Added 2026-12-22 (project manager), after it was built. A new game appears without a new build: a job checks its prices and switches it on.

**Steps.**
1. Per game the settings name how many items need a fresh price and a few known items with a plausible range.
2. The job shows the game when all of that is true.

**Acceptance.**
- [ ] A game stays hidden while a check fails, and once shown it stays shown.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Hiding a game again.

### ING-073 Index closes that stay provisional after a real large move

- Phase: 1
- Size: M
- Model: senior
- Provides: none
- Depends on: ING-036, ING-037
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/IndexDailyCloseJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.IndexDailyCloseJob.json`
- Read first: `docs/01-decisions.md` (indexes); `docs/06-architecture.md` (jobs); tasks ING-036 and ING-070

**Goal.** Added 2026-12-22 (project manager). A close is final only when it lies within 8 percent of the last final close (`QualityGate:MaximumAbsoluteDailyChangePercent`). After a real larger move no later close can ever become final again. There must be a way to accept such a move. **The project manager decides the rule before anyone starts**: for example an owner action, or acceptance when several closes in a row agree.

**Steps.**
1. Write the decided rule into the settings and the job.
2. The owner status page names every index whose close has been provisional for more than a day.
3. Tests: a real move, a single wrong day, a repeated run.

**Acceptance.**
- [ ] After a real move of 12 percent the closes become final again by the decided rule.
- [ ] One wrong day never becomes final by itself.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Changing the limit of 8 percent.

### ING-074 Collected history travels with a release

- Phase: 1
- Size: M
- Model: standard
- Provides: job:CollectedHistoryLoadJob
- Depends on: ING-062, ING-064, ING-066, ING-069, TLS-021
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Jobs/CollectedHistoryLoadJob/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.CollectedHistoryLoadJob.json`, `site/src/VirtualEconomyIndex.Worker/Jobs/HistoryBackcastJob/`, `site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.CsFloatHistory.json`, `site/src/VirtualEconomyIndex.Ingestion/History/CsFloatHistory/README.md`, `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/CsFloatHistory/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Jobs/CollectedHistoryLoadJob/`, `infrastructure/collected_history.py`, `docs/tasks/ING-ingestion-and-calculation.md`, `docs/tasks/index.md`
- Read first: `docs/01-decisions.md` DATA-5 and DATA-10; tasks ING-062 and ING-066

**Goal.** Added 2026-12-23 (owner: "Why do we still only have a couple of days of data"). The sources give history one item at a time, so the server needs days to fill the graphs. The history is collected before a release, travels with it as files, and fills the graphs in the first job calls.

**Steps.**
1. `infrastructure/collected_history.py` writes the history that the import jobs collected in a local database into compressed files, one source per item, the best-known items first.
2. The files go into `App_Data/collected-history` of the published site. They are never committed: the repository is public and holds no source's own series (DATA-5).
3. `CollectedHistoryLoadJob` stores each batch as the import jobs do and draws its graphs at once, with the calculation of `HistoryBackcastJob`.
4. A file whose game is not in the catalogue yet waits. Import jobs and this job pass what the other has stored.

**Acceptance.**
- [ ] Loading twice changes no row, and a step ends at its deadline and goes on where it stopped.
- [ ] Without files the job does nothing.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** New history sources.
