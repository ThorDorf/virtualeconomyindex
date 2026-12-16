# 02. Target architecture

## Folder layout

Everything is under `arbitrage/`. Nothing outside it references anything inside it.

```
arbitrage/
  docs/                                  this plan
  Arbitrage.slnx                         solution file
  Directory.Build.props                  shared compiler settings
  Directory.Packages.props               all package versions
  global.json                            pins the .NET software development kit
  .editorconfig                          formatting and analyzer rules
  .gitignore
  source/
    Arbitrage.Domain/                    pure logic, no input or output
    Arbitrage.Application/               use cases and interfaces to the outside world
    Arbitrage.Infrastructure/            database, venue clients, email
    Arbitrage.Web/                       the one deployable application: administrator pages and the tick endpoint
  tests/
    Arbitrage.Domain.Tests/
    Arbitrage.Application.Tests/
    Arbitrage.Infrastructure.Tests/      uses Testcontainers and recorded venue responses
    Arbitrage.Web.Tests/
  deployment/
    compose.development.yaml             local MySQL for development and tests only
    web.config.template                  out-of-process settings for simply.com
    app_offline.htm
```

Workflow files live at the repository root because GitHub requires it: `.github/workflows/arbitrage-continuous-integration.yml` and `.github/workflows/arbitrage-deploy.yml`. Continuous integration uses a path filter on `arbitrage/**` so site changes never trigger it. Deployment is manual.

## Project dependencies

```
Arbitrage.Domain          (references nothing)
Arbitrage.Application  -> Domain
Arbitrage.Infrastructure -> Application, Domain
Arbitrage.Web          -> Infrastructure, Application, Domain
```

Rules, enforced by an architecture test in `Arbitrage.Application.Tests` (work package A5):

- `Arbitrage.Domain` references no package except the base class library. No database types, no HTTP, no `DateTime.UtcNow` (time is passed in), no configuration types.
- `Arbitrage.Application` defines interfaces (ports) and orchestrates. It references no Entity Framework Core, no `HttpClient`.
- `Arbitrage.Infrastructure` implements the ports.
- Razor Pages in `Arbitrage.Web` never call a venue. They read the database and write settings and `AdministratorCommand` rows. The scheduled work (the tick endpoint) acts on them.

## What goes where

### Arbitrage.Domain

| Folder | Types |
|---|---|
| `Money/` | `EuroCents`, `UnitedStatesDollarCents`, `Currency` |
| `Fees/` | `SteamMarketFeeSchedule`, `SteamMarketFeeCalculator`, `CsFloatFeeSchedule`, `CsFloatFeeCalculator` |
| `Markets/` | `Venue` (Steam, CsFloat), `SteamOrderBook`, `CsFloatOrderBook`, `SteamOrderBookLevel`, `CsFloatOrderBookLevel`, `OrderBookSide` |
| `Pricing/` | `OutboundQuote`, `InboundQuote`, `RateCalculator`, `CycleEvaluator`, `InboundBuyOrderPricer`, `SteamEuroValueEstimator` |
| `Inventory/` | `InventoryUnitState`, `InventoryUnitTransitions`, `AcquisitionSource`, `LockCalculator`, `InventoryTargetPolicy`, `ReservedInventoryUnit` |
| `Trading/` | `TradeDirection`, `TradeIntent`, `CapitalBudget`, `OpportunitySizer`, `RiskLimits`, `RiskEvaluator`, `KillSwitchReason` |
| `Reconciliation/` | `DiscrepancyKind`, `DiscrepancySeverity`, pure comparison functions |

### Arbitrage.Application

| Folder | Content |
|---|---|
| `Ports/` | `ISteamMarketClient`, `ISteamAccountClient`, `ISteamTradeOfferClient`, `ISteamSessionProvider`, `ISteamGuardConfirmationClient`, `ICsFloatClient`, `IExchangeRateProvider`, `IAlertSender`, `ISingleRunLock`, `IVenueWriteGate`, `IInboundFillHandler`, `IInventoryLedger` and the repository interfaces named in group C of the work packages. Time comes from `System.TimeProvider`; there is no custom clock interface |
| `PriceFeed/` | `CollectPricesUseCase` |
| `Balances/` | `CaptureBalancesUseCase` |
| `Ledger/` | `SeedInventoryUseCase`. Ongoing inventory synchronisation and lock release are done by `InventoryChecker` in `Reconciliation/` |
| `Decisions/` | `PlanTradesUseCase` |
| `Execution/` | `ExecuteOutboundTradeUseCase`, `MaintainInboundBuyOrdersUseCase`, `ListFilledInboundUnitsUseCase`, `MaintainSellListingsUseCase`, `DeliverCsFloatSalesUseCase` |
| `Administration/` | `ProcessAdministratorCommandsUseCase` |
| `Engine/` | `RunScheduledWorkUseCase` (one tick: runs due jobs within the slice budget), `ScheduledJobKind` |
| `Reconciliation/` | `ReconcileUseCase` and one checker per source of truth |
| `Risk/` | `EvaluateKillSwitchUseCase` |
| `Options/` | options classes listed below |

### Arbitrage.Infrastructure

| Folder | Content |
|---|---|
| `Persistence/` | `ArbitrageDatabaseContext`, entity configurations, `Migrations/`, repositories, `MySqlSingleRunLock` |
| `Steam/` | HTTP clients, response models, page parsers, session renewal, Steam Guard code and confirmation logic |
| `CsFloat/` | HTTP client, response models |
| `ExchangeRates/` | Frankfurter client |
| `Alerts/` | email sender |
| `Security/` | credential protector built on Data Protection |
| `Http/` | per-venue rate limiting handler whose state (next allowed request, back-off) is stored in the `VenueRateState` table so it survives between ticks, logging handler that redacts secrets |

### Scheduled work (inside Arbitrage.Web)

There are no background services in production. `GET /internal/tick?key=…` is called by a scheduler every few minutes ([08-hosting-and-deployment.md](08-hosting-and-deployment.md)). It:

1. Compares `key` with `Engine:TickKey` in constant time. Wrong or missing key: HTTP 404, nothing logged except a counter.
2. Answers `503 database update pending` if migrations are pending.
3. Takes the single-run lock `Engine`. If it is held (a previous tick is still running), answers `200 busy` at once.
4. Calls `RunScheduledWorkUseCase` with a deadline of now + `Schedule:SliceBudgetSeconds`. It runs the due jobs below in this order, each in resumable steps, and stops starting new steps when fewer than `Schedule:StepReserveSeconds` remain:

| Job | Due when | Does |
|---|---|---|
| Administrator commands | any `Pending` row | `ProcessAdministratorCommandsUseCase` |
| Reconciliation | `Schedule:ReconciliationIntervalSeconds` since the last completed run | Balances, reconcile, kill switch |
| Trading cycle | an unfinished cycle exists, or `Schedule:PriceFeedIntervalSeconds` since the last cycle started | The cycle of [06-trading-engine.md](06-trading-engine.md): collect prices case by case, then plan, execute, maintain orders and listings. Progress is stored in `EngineCycle` |
| Session maintenance | `Schedule:SessionMaintenanceIntervalSeconds` since the last run | Renew the Steam access token, check the CSFloat key, fetch the daily exchange rate |

5. Updates `ScheduledJob` (last start, last completion, outcome, duration per job) and answers `200` with one line, for example `ok reconciliation=done cycle=step3 cases=4/7`.

Order book collection is the only long step. It is split per case: each Steam order book read is its own step, so a tick that runs out of time stops between cases.

In development only, a hosted timer calls the same use case every 60 seconds, so no scheduler is needed locally. It is registered only when the environment is `Development`.

Decisions use only order books younger than `Trading:MaximumPriceAgeSeconds`. A cycle plans only after every trading case (role not `None`) has a fresh book.

### Arbitrage.Web

Razor Pages. Pages:

| Page | Purpose |
|---|---|
| `/Setup` | First run only: applies migrations to the empty database, then creates the administrator login after the setup code is entered. Disabled forever once an administrator exists |
| `/Login`, `/Logout` | Cookie authentication with password and one-time code |
| `/` (Overview) | Mode, kill switch state, balances, last run times, open discrepancies |
| `/Cases` | Enable or disable, role (outbound, inbound, none), inventory target, exposure limit |
| `/Inventory` | Units per case and state, lock-until dates |
| `/Orders` | Open and recent venue orders |
| `/Fills` | Fill log with fee, exchange rate, lock-until, profit |
| `/Opportunities` | Latest rates per case and the cycle matrix |
| `/Reconciliation` | Discrepancies, acknowledge action |
| `/Settings` | Runtime settings (margins, limits, mode) with audit trail |
| `/Credentials` | Enter or replace venue credentials. Values are never displayed back |
| `/Health` | Unauthenticated liveness endpoint returning only `ok` |

Every state-changing action is an HTTP POST with anti-forgery validation. No GET changes state.

## Configuration

Static configuration comes from `appsettings.json` (defaults, committed, no secrets) overridden by environment variables. Each options class is registered with `AddOptions<T>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()`, so the process refuses to start on an invalid value.

Runtime settings that the administrator changes without a restart (marked "runtime" below) live in the `RuntimeSetting` table, seeded from the static defaults on first start, read through `IRuntimeSettingsReader` with a 30-second cache.

| Options class (section) | Key | Default | Kind |
|---|---|---|---|
| `SteamMarketFeeOptions` (`Fees:SteamMarket`) | `SteamFeeRate` | 0.05 | static |
| | `PublisherFeeRate` | 0.10 | static |
| | `MinimumSteamFeeCents`, `MinimumPublisherFeeCents` | 1, 1 | static |
| | `BaseFeeCents` | 0 | static |
| `CsFloatFeeOptions` (`Fees:CsFloat`) | `SellerFeeRate` | 0.02 | static |
| | `SellerFeeRounding` (`Up`, `Down`, `Nearest`) | `Up` | static |
| | `CardDepositFeeRate`, `WithdrawalFeeRate` | 0.028, 0.025 | static |
| `TradingOptions` (`Trading`) | `Mode` (`Observe`, `DryRun`, `Live`) | `Observe` | runtime |
| | `MinimumCycleMargin` | 0.03 | runtime |
| | `SteamEuroValue` | 0.812 | runtime |
| | `SteamEuroValueEstimateDays`, `SteamEuroValueEstimateMinimumFills` | 14, 20 | static |
| | `MaximumPriceAgeSeconds` | 1200 | runtime |
| | `MaximumExecutionPriceAgeSeconds` | 60 | runtime |
| | `InboundBuyOrderIncrementCents` | 1 | runtime |
| | `InboundBuyOrderMaximumDistanceCents` (no order when the maximum buy price is further than this below the best competing bid) | 3 | runtime |
| | `InboundBuyOrderQuantityTolerance` | 0 | runtime |
| | `CsFloatListingUndercutCents` | 1 | runtime |
| | `CsFloatListingRepriceMinutes`, `CsFloatListingStaleHours` | 60, 48 | runtime |
| | `SteamListingRepriceMinutes`, `SteamListingStaleHours` | 60, 48 | runtime |
| `RiskOptions` (`Risk`) | `MaximumOrderCostUnitedStatesDollarCents`, `MaximumOrderCostEuroCents` | 500, 500 | runtime |
| | `MaximumSteamBalanceEuroCents`, `MinimumSteamBalanceEuroCents` | 30000, 2000 | runtime |
| | `MinimumCsFloatBalanceUnitedStatesDollarCents` | 2000 | runtime |
| | `MaximumOpenBuyOrderValueEuroCents` | 10000 | runtime |
| | `MaximumDailyLossUnitedStatesDollarCents` | 1000 | runtime |
| | `MaximumUnreconciledMinutes` | 30 | runtime |
| | `MaximumCriticalDiscrepancies` | 0 | runtime |
| | `MaximumConsecutiveOrderFailures` | 3 | runtime |
| `InventoryOptions` (`Inventory`) | `SteamTradeProtectionDays`, `SteamMarketPurchaseHoldDays` | 7, 7 | static |
| | `LockSafetyMarginHours` | 2 | static |
| | `CsFloatPayoutDelayDays` | 8 | static |
| `ReconciliationOptions` (`Reconciliation`) | `BalanceToleranceCentsPerFill` | 1 | static |
| | `ConfirmationRetryMinutes` | 10 | static |
| | `TradeHistoryLookbackDays` | 8 | static |
| | `MissingAfterConsecutiveAbsences` | 2 | static |
| `ScheduleOptions` (`Schedule`) | `PriceFeedIntervalSeconds` (minimum time between trading cycle starts) | 600 | static |
| | `ReconciliationIntervalSeconds` | 300 | static |
| | `SessionMaintenanceIntervalSeconds` | 21600 | static |
| `LoggingOptions` (`Logging`) | `RetentionDays` | 14 | static |
| | `SliceBudgetSeconds` (25 when an external scheduler with a 30-second timeout is used) | 50 | runtime |
| | `StepReserveSeconds` | 15 | static |
| `EngineOptions` (`Engine`) | `TickKey` | none, required | static, secret |
| `SteamClientOptions` (`Venues:Steam`) | `MinimumSecondsBetweenListingPageRequests`, `MinimumSecondsBetweenOtherRequests` | 12, 3 | static |
| | `BackoffSecondsAfterTooManyRequests` | 420 | static |
| | `CountryCode`, `WalletCurrencyCode` (3 is euro) | `DK`, 3 | static |
| | `ApplicationIdentifier`, `ContextIdentifier` | 730, 2 | static |
| | `SessionSource` (`RefreshToken`, `PastedCookie`) | `PastedCookie` | static |
| | `AutomaticTradeOffers` | false | static |
| `CsFloatClientOptions` (`Venues:CsFloat`) | `BaseAddress` | `https://csfloat.com/api/v1/` | static |
| | `MinimumSecondsBetweenRequests`, `BackoffSecondsAfterTooManyRequests` | 5, 300 | static |
| `VenueOptions` (`Venues`) | `UseRealVenues` (false replaces every venue client with fixture-backed fakes; production sets true) | false | static |
| | `UserAgent` | `VirtualEconomyIndexArbitrage/1.0` | static |
| `AlertOptions` (`Alerts`) | `RecipientAddress`, `SenderAddress`, `SmtpHost`, `SmtpPort`, `SmtpUserName`, `SmtpPassword` | none | static, secret |
| | `TradeOfferDeadlineWarningFraction`, `TradeOfferDeadlineCriticalFraction` | 0.5, 0.8 | static |
| | `RefreshTokenExpiryWarningDays` | 14 | static |
| `AdministratorOptions` (`Administrator`) | `SetupCode` (only used while no administrator exists) | none, required | static, secret |
| | `LoginAttemptLimit`, `LoginAttemptWindowMinutes`, `SessionHours` | 5, 15, 12 | static |
| `DatabaseOptions` (`Database`) | `MaximumPoolSize` | 5 | static |
| | `RequireEncryptedConnection` (production must be true) | true | static |
| `HostingOptions` (`Hosting`) | `PublicHostName` | `arbitrage.virtualeconomyindex.com` | static |
| | `DataProtectionKeyDirectory` (relative to the application folder) | `App_Data/keys` | static |

Any number that appears in these documents as a threshold, delay or count is one of the keys above. If a work package needs a number that has no key, add a key here in the same pull request; never inline it.

Per-case values (`InventoryTargetCount`, `MaximumExposureUnitedStatesDollarCents`, `Role` (`None`, `Outbound`, `Inbound`), `IsEnabled`) are columns of the `Case` table, edited on the Cases page.

The default risk limits are deliberately tiny (5 dollars, 5 euro per order). Raising them is an administrator action in phase 8.

## Cross-cutting rules

- **Time:** inject `TimeProvider`. All stored times are UTC, typed `DateTimeOffset`, column names end in `Utc`.
- **Logging:** `ILogger` with structured properties. Shared hosting keeps no console output, so warnings and errors are also written to the `LogEntry` table (kept `Logging:RetentionDays`, default 14) and shown on a Logs page. Never log a cookie, token, key, password or full venue response that contains one. A redaction handler (work package D1) strips `Authorization`, `Cookie` and `Set-Cookie`.
- **HTTP:** one typed `HttpClient` per venue through `IHttpClientFactory`. Each has a rate limiting handler (`System.Threading.RateLimiting`, one token per configured interval, queue in order) and a resilience handler with retry on transient errors. Requests that place, change or cancel an order are **never** retried automatically: on an unknown outcome the order is marked `OutcomeUnknown` and the reconciler resolves it.
- **Idempotency:** every order the executor intends to place is first saved as a `VenueOrder` row in state `Planned` with a unique key, then submitted, then updated. A crash between the steps leaves a row the reconciler can resolve.
- **Cancellation and time budget:** every step honours the request's cancellation token and the tick deadline. The host can stop the application at any moment (idle shutdown, deployment); a tick interrupted that way leaves only `Planned` or `OutcomeUnknown` rows, never lost orders, and the next tick resumes the cycle.
- **Errors:** a failure on one case never stops the other cases (bug A1). It is logged, counted and reported in the run summary.
- **Naming:** see rule 4 of [README.md](README.md). Projects, namespaces and database objects use PascalCase. JSON for the user interface uses camelCase (the framework default).
- **Language features:** file-scoped namespaces, nullable reference types enabled, `TreatWarningsAsErrors` true, records for value types, primary constructors allowed.

## Relationship to the public site

None at run time. Both run on the same simply.com plan and MySQL user (simply.com allows only one), so the boundary is a rule, not a permission: the site's code never references the arbitrage database or its tables. If the site later wants case price data as content, the arbitrage application writes a read-only export (work package group L): a file with case names, timestamps and order book summaries, with no balances, inventory, orders or fills. The export format is agreed with the site plan when that need exists.
