# 10. Work packages

Build order for the arbitrage area. One package is one pull request. Read [README.md](README.md) rules first.

## How to execute a package

1. Read the package, then the documents it references. Do not read ahead and build more than the package asks.
2. Create a branch `arbitrage/<package id>-<short-name>`.
3. Write the tests named in the acceptance criteria first where they are pure logic.
4. Run, from `arbitrage/`: `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test`. All must pass.
5. Open a pull request titled `Arbitrage <package id>: <title>`. Copy the acceptance criteria as a checklist and tick each with one line of evidence.
6. Never weaken or delete an existing test to make a package pass. If an earlier decision looks wrong, stop and report.

**The owner decides when to start each package.** [00-owner-guide.md](00-owner-guide.md) says, stage by stage, which packages to hand to agents and what the owner must have done first.

Complexity guides which model to use: **Low** and **Medium** suit fast, inexpensive models. **High** needs a stronger model or a human review of the pull request, because a mistake costs money or locks an account. Packages marked **Owner** need the account owner.

## Dependency overview

```
A1 → A2 → A3 → A4 → A5
A3 → I1                                              (hello page on the subdomain; owner deploys it)
A2 → B1 → B2 → B3 → B4 → B5 → B6 → B7 → B8
A2 → C1 → C2 → C3 → C4 → C5 → C6                    (C3 also needs B8)
C5 → D1 → D2                                         (public reads)
D1 → D3 → D4 → D5 → D9                               (Steam account: session, Steam Guard, account reads and writes, trades)
D1 → D6 → D7                                         (CSFloat)
D1 → D8                                              (exchange rate, alerts)
C5 → H1 → H2 → H3 → H4 → H5 → H6                     (H4 also needs D8; H6 also needs D4)
C2, C6, D2, D6 → E1 → E2 → I2                        (E2 also needs H1)
E2, C4, D5, D6, D8 → F1 → F2 → F3 → F4 → F5 → F6 → F7 → F8     (F8 also needs B7, D9)
F8 → G0 → G2 → G1 → G3 → G4 → G5                     (G1 also needs D7; G5 also needs D9)
G5 → I3
L2–L6 after go-live
```

Groups B and C can run in parallel until C3, which needs B8. Group H can run in parallel with D once C5 is merged. Within a group, keep the order.

---

## Group 0: owner tasks

These are the owner's, not an agent's. They are explained step by step, in the order they are needed, in [00-owner-guide.md](00-owner-guide.md). Summary:

- Rotate the leaked legacy secrets ([07-security-and-secrets.md](07-security-and-secrets.md) "Step 0").
- Create the subdomain and an empty MySQL database at simply.com; add seven GitHub secrets.
- Deploy with the GitHub button when a stage says so; set up the simply.com scheduler.
- Open decisions O3 to O6 in [01-scope-and-decisions.md](01-scope-and-decisions.md).
- The manual checks in [11-manual-verification-checklist.md](11-manual-verification-checklist.md). V1 blocks D5, V7 blocks the refresh-token half of D3, V8 blocks D6. The rest only block the switches named beside them.

---

## Group A: foundation

### A1 Solution skeleton — Low
**Depends on:** nothing.
**Create:** `arbitrage/Arbitrage.slnx`, `global.json` (software development kit `10.0.x`, `rollForward: latestFeature`), the four projects under `source/` and four under `tests/` exactly as named in [02-target-architecture.md](02-target-architecture.md), `.gitignore` (standard .NET plus `.env`, `*.user`, `secrets*.json`), `.dockerignore`, `CONTRIBUTING.md`.
**Steps:**
1. `dotnet new sln --name Arbitrage` (creates `.slnx`).
2. `dotnet new classlib` for Domain, Application, Infrastructure; `dotnet new webapp` (Razor Pages) for Web; `dotnet new xunit3` for each test project (install the xUnit version 3 templates if missing).
3. Add project references exactly per the dependency list. Add each test project's reference to its target.
4. Delete template sample files (`Class1.cs`, sample pages except `Index` and `Error`).
5. One placeholder test per test project asserting `true`.
6. `CONTRIBUTING.md`: prerequisites, the four commands to build, test, start the development database, run the application.
**Acceptance:** `dotnet build` and `dotnet test` succeed from `arbitrage/`. No project references a project it must not. No file exists outside `arbitrage/`.

### A2 Shared build settings — Low
**Depends on:** A1.
**Create:** `Directory.Build.props` (`TargetFramework net10.0`, `LangVersion 14`, `Nullable enable`, `ImplicitUsings enable`, `TreatWarningsAsErrors true`, `AnalysisLevel latest-recommended`, `EnforceCodeStyleInBuild true`, `RestorePackagesWithLockFile true`, `InvariantGlobalization false`), `Directory.Packages.props` (`ManagePackageVersionsCentrally true`, every package version here), `.editorconfig`.
**Steps:** move all versions out of project files. `.editorconfig`: file-scoped namespaces required, `var` when type is apparent, PascalCase for types and members, camelCase for locals and parameters, no single-letter identifiers (use `index`, `level`, `unit`), and analyzer rule CA2211 (no non-constant static fields) as error.
**Acceptance:** build passes with zero warnings. `dotnet format --verify-no-changes` passes. `packages.lock.json` files are committed. A deliberately added `public static int Counter;` fails the build (then remove it).

### A3 Continuous integration workflow — Low
**Depends on:** A2.
**Create:** `.github/workflows/arbitrage-continuous-integration.yml` per [08-hosting-and-deployment.md](08-hosting-and-deployment.md), steps 1 to 6 (image build step is added in I1, gitleaks in A4).
**Acceptance:** the workflow runs green on the pull request. A pull request that changes only a file outside `arbitrage/` does not trigger it.

### A4 Secret scanning — Low
**Depends on:** A3.
**Create:** `arbitrage/.gitleaks.toml` (default rules plus custom rules for `steamLoginSecure`, 17-digit Steam identifiers starting `7656119`, and the text `shared_secret`, `identity_secret`), a gitleaks step in the workflow scanning the pull request commit range, `arbitrage/.pre-commit-config.yaml` with the gitleaks hook, a paragraph in `CONTRIBUTING.md`.
**Acceptance:** a test branch with a fake `steamLoginSecure=76561190000000000%7C%7Cabc` in a file fails the workflow. The allow-list contains only the documented fake identifier `76561190000000000`.

### A5 Architecture tests — Medium
**Depends on:** A4.
**Create:** `tests/Arbitrage.Application.Tests/Architecture/` with tests (use the `NetArchTest.Rules` package or reflection):
1. Domain references no assembly outside the base class library.
2. Application references no `Microsoft.EntityFrameworkCore*`, `System.Net.Http`, `MySql*`.
3. No type in Domain or Application uses `double` or `float` (reflect over fields, properties, parameters, return types).
4. No type in Domain or Application calls `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow` (scan method bodies with `Mono.Cecil` or a Roslyn source scan of the `source/` folder).
5. Source scan: numeric literals other than 0, 1, 2, 100 in `Arbitrage.Domain` and `Arbitrage.Application` appear only in files under `Options/` or in `const` declarations named in an allow-list file `architecture-literal-allowlist.txt` (initially empty).
6. Source scan: identifiers from a deny-list of abbreviations (`Qty`, `Fx`, `Opp`, `Cfg`, `Mgr`, `Svc`, `Calc`, `Num`, `Amt`, `Tmp`, `Usd`, `Eur`, `Db`) do not appear as whole words within identifiers.
7. `ReportingConverter` is referenced only from types whose namespace contains `Reporting` (bug T11).
8. `ReservedInventoryUnit` has no public constructor, and no method on a venue port interface whose name starts with `CreateSellListing`, `CreateListing` or `SendTradeOffer` has a `string` or `long` parameter for an asset (invariant 1). This test is added empty here and completed in C3 and D5.
9. No class under `Application/Decisions` has a constructor parameter whose type is a venue port.
**Acceptance:** all pass on the empty projects. Each test has a negative self-check (a fixture string that must be caught).

---

## Group B: domain (pure logic)

All in `source/Arbitrage.Domain`, tests in `tests/Arbitrage.Domain.Tests`. No package references. Specification: [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md).

### B1 Money types — Low
**Depends on:** A2.
**Create:** `Money/EuroCents.cs`, `Money/UnitedStatesDollarCents.cs`, `Money/Currency.cs`, `Money/ReportingConverter.cs`.
**Steps:** readonly record structs with `Value` (long); operators `+`, `−`, comparison, `* int`; static `Zero`; `ToString` as `€0.25` and `$0.17` with invariant formatting; no implicit conversions. `ReportingConverter.ToUnitedStatesDollarCents(EuroCents, decimal rate)` rounds half away from zero and throws if rate ≤ 0.
**Acceptance:** tests for arithmetic, overflow (checked arithmetic throws), formatting, and that `EuroCents + UnitedStatesDollarCents` does not compile (documented by a comment; verified by absence of operator).

### B2 Steam Market fee calculator — Medium
**Depends on:** B1.
**Create:** `Fees/SteamMarketFeeSchedule.cs` (record with the five values and validation: rates in [0, 1), minimums ≥ 0), `Fees/SteamMarketFeeBreakdown.cs`, `Fees/SteamMarketFeeCalculator.cs`.
**Steps:** implement exactly the three functions of the specification with `decimal` floor. Return `EuroCents?` from `SellerProceedsForBuyerPrice`.
**Tests:** every row of the vector table as a theory; the three property tests over 1 to 100,000; the cross-check against a test-only port of Steam's iterative `double` algorithm; a non-default schedule (publisher rate 0.05): price 100 → proceeds 92 (fees 4 + 4, buyer price exactly 100), price 99 → 91, price 3 → 1.
**Acceptance:** all tests pass. No literal `0.05`, `0.10`, `0.13`, `0.87` or `1.15` exists in `source/` outside `Options` defaults (the test-only cross-check may use them).

### B3 CSFloat fee calculator and order book types — Low
**Depends on:** B2.
**Create:** `Fees/CsFloatFeeSchedule.cs`, `Fees/CsFloatFeeCalculator.cs`, `Fees/FeeRounding.cs`, `Markets/Venue.cs`, `Markets/OrderBookSide.cs`, `Markets/SteamOrderBookLevel.cs` (price in `EuroCents`), `Markets/CsFloatOrderBookLevel.cs` (price in `UnitedStatesDollarCents`), `Markets/SteamOrderBook.cs`, `Markets/CsFloatOrderBook.cs`. Two concrete pairs, no generics.
**Steps:** order books are immutable (`ImmutableArray`), validate sorted levels (bids descending, asks ascending), positive quantity and price, expose `BestBid`, `BestAsk` as nullable, `CapturedUtc`. A `Walk(quantity)` method returns the levels consumed as a new list and never mutates.
**Acceptance:** CSFloat vectors from the specification for all three rounding modes; empty book yields null best prices and an empty walk; constructing an unsorted book throws.

### B4 Rates and cycle evaluation — Medium
**Depends on:** B3.
**Create:** `Pricing/OutboundQuote.cs`, `Pricing/InboundQuote.cs`, `Pricing/RateCalculator.cs`, `Pricing/CycleEvaluator.cs`.
**Steps:**
1. `RateCalculator.OutboundLevels(csFloatBook, steamBook, feeCalculators)`: walk CSFloat asks against Steam bids level by level, producing quotes `(quantity, csFloatBuyPrice, steamSellPrice, sellerProceeds, outboundRate)` until either book ends. Skip Steam bids where proceeds are null.
2. `RateCalculator.InboundRate(steamBuyPrice, floatSellPrice)`.
3. `CycleEvaluator.IsProfitable(outboundRate, inboundRate, minimumCycleMargin)` returns `outboundRate × inboundRate > 1 + margin`, no rounding.
**Acceptance:** worked example (17 cents, 25 cents → 1.2941…; × 0.812 → 1.0508…, profitable at margin 0.03, not at 0.06); boundary tests 1.0349 vs 1.0299 products against margin 0.03; multi-level walk with partial level consumption, hand-computed.

### B5 Inbound buy order pricer and steamEuroValue estimator — Medium
**Depends on:** B4.
**Create:** `Pricing/InboundBuyOrderPricer.cs`, `Pricing/InboundBuyOrderDecision.cs`, `Pricing/SteamEuroValueEstimator.cs`.
**Steps:** `MaximumBuyPrice` and `TargetOrderPrice` per the specification, including: subtract 1 cent when the division is exact (strict inequality); never at or above the lowest Steam ask; return `NoOrder` with a reason enum (`BelowCompetitionDistance`, `NoCsFloatPrice`, `NonPositivePrice`). Estimator: volume-weighted average of `(proceeds, cost)` pairs, null under 20 fills.
**Acceptance:** worked number (82 cents → 100 euro cents); property test over random inputs: the resulting maximum price always satisfies `IsProfitable` and maximum + 1 cent never does; an exact-division case (proceeds 103, reference rate 1.00, margin 0.03 → 99, not 100); ask-collision test; estimator tests.

### B6 Capital budget and opportunity sizer — High
**Depends on:** B5.
**Create:** `Trading/CapitalBudget.cs`, `Trading/OpportunitySizer.cs`, `Trading/SizingInput.cs`, `Trading/SizingResult.cs`, `Trading/TradeDirection.cs`, `Trading/TradeIntent.cs`.
**Steps:** per "Sizing and the capital budget". `CapitalBudget` is a class with private mutable remaining amounts and no public setter; constructed through a static factory taking balances, open commitments and reserves. `SizingResult` states the binding constraint (`Depth`, `Inventory`, `Exposure`, `OrderLimit`, `Budget`, `SteamBalanceMaximum`).
**Acceptance:** the three required tests of the specification, with the exact numbers given there; the Steam balance cap formula of the specification; a property test with random opportunities (use a seeded random generator, 1,000 cases); test that pending CSFloat proceeds cannot be passed in (the factory has no such parameter). This package closes bug T1; the pull request must say so and name the tests.

### B7 Risk limits — Medium
**Depends on:** B6.
**Create:** `Trading/RiskLimits.cs` (record mirroring `RiskOptions`), `Trading/RiskEvaluator.cs`, `Trading/RiskDecision.cs`, `Trading/KillSwitchReason.cs`, `Trading/KillSwitchEvaluator.cs`.
**Steps:** `RiskEvaluator.Evaluate(intent, exposure snapshot, limits)` returns allowed or a rejection reason. `KillSwitchEvaluator.Evaluate(inputs)` returns the list of triggered reasons per the trigger table in [06-trading-engine.md](06-trading-engine.md).
**Acceptance:** one test per limit and per trigger, at, below and above the threshold.

### B8 Inventory unit state machine and target policy — Medium
**Depends on:** B7.
**Create:** `Inventory/InventoryUnitState.cs`, `Inventory/InventoryUnitTransitions.cs`, `Inventory/AcquisitionSource.cs`, `Inventory/LockCalculator.cs`, `Inventory/InventoryTargetPolicy.cs`, `Inventory/ReservedInventoryUnit.cs` (record with unit id, case id, Steam asset identifier; `internal` constructor; `InternalsVisibleTo` for `Arbitrage.Infrastructure` and the test projects only).
**Steps:** transition table exactly as the diagram in [04-database-schema.md](04-database-schema.md); `CanTransition(from, to)`, `EnsureTransition` throws `InvalidInventoryTransitionException`. `LockCalculator.LockedUntil(arrivalUtc, source, options)`. `InventoryTargetPolicy.EffectiveCount(countsByState)` and `Difference(countsByState, target)` per "Inventory target" in [06-trading-engine.md](06-trading-engine.md).
**Acceptance:** a test enumerating all state pairs against an expected matrix written out in the test; lock date tests for both sources; effective count excludes `ListedOnSteam`, `ListedOnCsFloat`, `InTrade` and terminal states; target 0.

---

## Group C: persistence

Specification: [04-database-schema.md](04-database-schema.md). All in `Arbitrage.Infrastructure/Persistence`. Tests in `Arbitrage.Infrastructure.Tests` use Testcontainers MySQL 8.4 through one shared fixture that applies migrations to an empty database. Provider package: `MySql.EntityFrameworkCore` 10.x. If it turns out not to support something this plan needs, stop and report rather than switching provider silently.

### C1 Database context and Case table — Medium
**Depends on:** A2.
**Create:** `ArbitrageDatabaseContext`, `Entities/CaseEntity` plus configuration class, migration `InitialReferenceData` with the 40-case seed (names from `scans/case-scan-2026-12-16.csv`; the implementer is given that file), design-time factory, `deployment/compose.development.yaml` (MySQL 8.4, `utf8mb4`, time zone UTC), the UTC `DateTimeOffset` converter, `DependencyInjection.AddArbitragePersistence(configuration)`.
**Acceptance:** integration test applies migrations to an empty MySQL database and reads 40 cases; a `DateTimeOffset` with a non-zero offset round-trips to the same instant. `dotnet ef migrations has-pending-model-changes` reports none. Money and enumeration conventions are applied through `ConfigureConventions`, not per property.

### C2 Price feed tables — Low
**Depends on:** C1. **Create:** entities, configurations, migration `PriceFeed`, `IPriceFeedRepository` (port in Application) and implementation: `StartRun`, `SaveSnapshots`, `CompleteRun`, `GetLatestFreshBooks(maximumAge, now)`.
**Acceptance:** round-trip test preserving level order and currency; freshness filter test; unique constraint test; saving a pass of 40 cases with 2 books of 50 levels each issues at most 10 database commands (counted with a command interceptor), because production queries cross the internet.

### C3 Inventory ledger tables and reservation — High
**Depends on:** C2, B8. **Create:** `InventoryUnitEntity`, `InventoryUnitEventEntity`, migration `InventoryLedger`, port `IInventoryLedger` with `ReserveUnlockedUnits(caseId, quantity, pairedTradeId)` returning `ReservedInventoryUnit` values, `Transition(unitId, toState, reason, …)`, `CreateExpectedUnits`, `BindAsset`, `GetCountsByState(caseId)`, `ReleaseReservation`; generated column `OpenSteamAssetIdentifier` with its unique index.
**Steps:** every state change goes through `Transition`, which calls `InventoryUnitTransitions.EnsureTransition` and writes the event in the same transaction. Reservation uses `SELECT … FOR UPDATE SKIP LOCKED` (raw SQL through `FromSql`), oldest `AcquiredUtc` first, then updates those rows in the same transaction. Complete architecture test 8 for the ledger side.
**Acceptance:** concurrency test: 1 unlocked unit, 10 parallel reservations of 1, exactly one succeeds and 9 return zero rows. Invalid transition throws and writes nothing. Reserving never returns a `Locked` or `ListedOnCsFloat` unit (invariant 1).

### C4 Orders, fills, balances, reconciliation tables — Medium
**Depends on:** C3. **Create:** entities and migrations `OrdersAndFills`, `BalancesAndReconciliation`; repositories `IVenueOrderRepository`, `IFillRepository` (`RecordFill` is idempotent on `Venue` + `ExternalIdentifier`), `IBalanceRepository`, `IReconciliationRepository`, `IKillSwitchRepository`.
**Acceptance:** recording the same fill twice stores one row; the generated column `OpenSteamBuyOrderCaseId` rejects a second open live Steam buy order for a case and allows one again after the first is closed; `VenueOrderListing` round-trip; non-null constraint tests for the invariant 3 columns.

### C5 Settings, credentials, audit — High
**Depends on:** C4. **Create:** migration `SettingsAndAudit` (including `AdministratorCommand`, `ScheduledJob`, `EngineCycle`, `VenueRateState`, `Administrator` and `LogEntry`, with `IAdministratorCommandRepository`, `IScheduledJobRepository`, `IEngineCycleRepository`, `IVenueRateStateRepository`, `IAdministratorRepository`, and a database logger provider for warnings and above); `IVenueWriteGate` and its implementation (throws unless mode is `Live`; when the kill switch is engaged allows only buy order cancellation); `IRuntimeSettingsReader` and `IRuntimeSettingsWriter` (validates through the options validators, writes audit); `Security/VenueCredentialProtector` using `IDataProtectionProvider` with purpose `Arbitrage.VenueCredentials.v1`; `IVenueCredentialStore` (`Set`, `Get`, `GetMetadata`); Data Protection configured with `PersistKeysToFileSystem(HostingOptions.DataProtectionKeyDirectory)` and application name `Arbitrage` in both hosts; all options classes of [02-target-architecture.md](02-target-architecture.md) with data annotations and `ValidateOnStart`.
**Acceptance:** stored bytes do not contain the plain text; a second service provider with a different key directory fails to decrypt; an invalid setting value is rejected and not audited as changed; start-up fails with a clear message when `MinimumCycleMargin` is negative; the write gate test covers each mode and the kill switch.

### C6 Single-run lock — Medium
**Depends on:** C5. **Create:** port `ISingleRunLock.TryAcquire(name)` returning an async-disposable handle or null; `MySqlSingleRunLock` using `SELECT GET_LOCK(@name, 0)` on a dedicated connection held for the handle's life, released with `RELEASE_LOCK` on dispose. Lock names are prefixed `arbitrage:`.
**Acceptance:** two contexts, same name: second returns null until the first disposes. Connection loss releases the lock (kill the connection in the test), and the handle's `IsStillHeld()` then returns false; `IVenueWriteGate` checks it before every write.

---

## Group D: venue clients

Specification: [05-venue-integrations.md](05-venue-integrations.md). Requires verification items V1, V7, V8 from the owner, who also supplies scrubbed sample responses when a model cannot reach the venues. Every parser is developed against fixtures.

### D1 HTTP foundation — Medium
**Depends on:** C5. **Create:** `Http/VenueRateLimitingHandler` (one permit per configured interval, FIFO queue, `BlockUntil(time)` for 429 back-off; next-allowed and blocked-until times are read from and written to `VenueRateState`, so they survive between ticks and restarts), `Http/RedactingLoggingHandler`, `Http/VenueResult<T>`, `Http/MoneyTextParser` (euro and dollar formats to cents), typed client registrations with read-only retry policy (maximum 2, exponential), no retry for POST, PATCH, DELETE.
**Acceptance:** limiter spacing test with a fake `TimeProvider`; a new service provider (simulated restart) still honours a stored back-off; 429 triggers the block and a `VenueResult` failure `RateLimited`; redaction test proves a cookie value never reaches the log sink; parser theory with `0,25€`, `€0.25`, `1.234,56€`, `$1,234.56`, `--`, empty.

### D2 Steam public read client — Medium
**Depends on:** D1. No login needed. **Create:** `ISteamMarketClient.GetOrderBook` and `GetPriceOverview`; `Steam/ListingPageParser` (embedded order book; euro check `eCurrency == 3`, else failure).
**Acceptance:** fixture tests: a listing page with bids and asks gives the exact levels in euro cents; a page in the wrong currency fails; a page without the embedded block fails with reason `OrderBookNotFound`; `priceoverview` fixture parsed.

### D3 Steam session provider — High
**Depends on:** D1. The pasted-cookie half needs nothing else. The refresh-token half needs V7. **Create:** `ISteamSessionProvider` (`GetSession()` returns cookies and session identifier, `Renew()`), `PastedCookieSteamSessionProvider`, `RefreshTokenSteamSessionProvider` (SteamKit2 authentication), selection by `Venues:Steam:SessionSource`, `MaintainSessionsUseCase`, registered as the session maintenance job of `RunScheduledWorkUseCase` when E2 exists (if E2 is not merged yet, E2 registers it).
**Acceptance:** unit tests with a faked authentication interface: token renewal persists the new refresh token before use; expiry warning at `Alerts:RefreshTokenExpiryWarningDays`; an invalid session yields `VenueResult` failure `SessionInvalid` and never a silent retry loop. A manual test by the owner against the real account is recorded in the pull request.

### D4 Steam Guard codes and confirmations — High
**Depends on:** D3. **Create:** `Steam/SteamGuardCodeGenerator`, `ISteamGuardConfirmationClient` (`GetPending`, `Accept(confirmation)`, `Deny`), matching by creator identifier.
**Acceptance:** code generator matches a published test vector for a known secret and time; confirmation list fixture parsed; `Accept` for an identifier not in the list returns failure and accepts nothing; every write goes through `IVenueWriteGate`; credits and licence notes for ported code in `THIRD-PARTY-NOTICES.md`.

### D5 Steam account client: reads and writes — High
**Depends on:** D4, V1 (V3 only decides whether a confirmation step is exercised). **Create:** `ISteamAccountClient` with reads `GetInventory`, `GetWallet`, `GetBuyOrderStatus`, `GetMyListings`, `GetMyHistory`, and writes `CreateBuyOrder`, `CancelBuyOrder`, `CreateSellListing(ReservedInventoryUnit, EuroCents sellerProceeds)`, `RemoveListing`; `Steam/InventoryResponseParser`, `Steam/WalletParser`, history and listings parsers.
**Acceptance:** a three-page inventory fixture yields no duplicates (bug A3); an asset without description is flagged unknown and not marketable; wallet parser returns balance and fee constants; contract tests assert exact form fields against a fake handler: currency equals the configured wallet currency (bug T14), `price_total = price × quantity`, sell `price` equals seller proceeds; history fixture parsed into purchases and sales with cents and times; no write call is retried (handler call count is 1 after a simulated timeout, result `OutcomeUnknown`); every write goes through `IVenueWriteGate`; architecture test 8 completed for the port side.

### D6 CSFloat read client — Medium
**Depends on:** D1, V8. **Create:** `ICsFloatClient` read methods, response models with explicit `JsonPropertyName`, API key header from `IVenueCredentialStore`.
**Acceptance:** fixtures for listings, buy orders, price list, account, trades in each state; distinct-price aggregation into ask levels; a 429 maps to `RateLimited`.

### D7 CSFloat write client — High
**Depends on:** D6. **Create:** `BuyListings`, `CreateListing`, `UpdateListingPrice`, `RemoveListing`, `AcceptSales`.
**Acceptance:** `BuyListings` sends `total_price` equal to the sum of the given listing prices (bug T2); `CreateListing` takes a `ReservedInventoryUnit`; contract tests per method; no retries on writes; every write goes through `IVenueWriteGate`.

### D8 Exchange rate provider and alert sender — Low
**Depends on:** D1. **Create:** `FrankfurterExchangeRateProvider`, `SmtpAlertSender` (MailKit), `LoggingAlertSender` fallback, alert throttling.
**Acceptance:** missing rate returns the last stored observation with its date and never 1.0 (bug A4); throttle test; no credential in message bodies (test scans rendered messages for configured secret values).

### D9 Steam trade offers and trade history — High
**Depends on:** D5. V6 confirms the rollback status value; V4 only decides the `AutomaticTradeOffers` switch and blocks nothing. **Create:** `ISteamTradeOfferClient` (`SendOffer(tradeUrl, ReservedInventoryUnit[])`, `GetOffer`, `GetTradeHistory`), rollback status mapping with the status number in one named constant.
**Acceptance:** contract test of the send form; history fixture including a rolled-back trade maps to `RolledBack`; sending is refused when `AutomaticTradeOffers` is false.

---

## Group E: price feed and the tick endpoint

### E1 Collect prices use case — Medium
**Depends on:** C2, C6, D2, D6. **Create:** `CollectPricesUseCase` per "Collecting prices" in [06-trading-engine.md](06-trading-engine.md). One call handles one case (one step). It only collects. It does not call the decision engine.
**Acceptance (with fake clients):** one failing case does not stop the others (bug A1); a 429 from Steam stops Steam requests but CSFloat continues; trading cases first, then oldest-first; abandoned `Running` rows are closed.

### E2 Tick endpoint and scheduled work — High
**Depends on:** E1, H1. **Create:** `GET /internal/tick` per "Scheduled work" in [02-target-architecture.md](02-target-architecture.md); `RunScheduledWorkUseCase` with the job table and the slice deadline; `EngineCycle` stepping with only the Collect step for now; `ScheduledJob` updates; the development-only timer. Later packages add their step or job: F1 adds the administrator command and reconciliation jobs and cycle steps 2 and 3, G0 step 4, G1 step 5, G3 step 6, G4 step 7, F7 step 8, D3 the session maintenance job.
**Acceptance:** a wrong or missing key gives 404 and does no work, and the key never appears in a log (bug S7); pending migrations give 503; two simultaneous ticks: the second answers `busy` at once (bug T8); with a fake clock and a 12-second Steam spacing, a 50-second budget handles at most 4 Steam cases and stops starting steps when less than `StepReserveSeconds` remain; 7 trading cases are completed across consecutive ticks and the cycle resumes where it stopped; a cycle with no progress for 3 intervals is abandoned and a new one starts; the timer is registered only in `Development`.

**Milestone: Observe mode in production.** Needs E2, H1 to H5 (setup page and credentials page) and I2 merged and deployed, and the scheduler set up by the owner (owner guide stage 6). Real prices are collected in production from here on.

---

## Group F: balances, reconciliation, ledger sync

Specification: [06-trading-engine.md](06-trading-engine.md) "Reconciler". Each checker is a class implementing `IReconciliationChecker` with one `Check(context)` method, tested with fake ports and the real database.

| Package | Title | Complexity | Depends on | Acceptance highlights |
|---|---|---|---|---|
| F1 | `CaptureBalancesUseCase`, `BalanceChecker`, `ReconcileUseCase` shell running checkers in order, the reconciliation and administrator command jobs, `ProcessAdministratorCommandsUseCase`, cycle steps 2 and 3 | Medium | E2, C5, D5, D6, D8 | Snapshot in native currencies; failed read writes no snapshot and reports failure; mismatch above tolerance raises the discrepancy; a tick whose reconciliation fails plans nothing |
| F2 | `SteamBuyOrderChecker`, port `IInboundFillHandler` with a no-operation implementation (replaced in G4) | High | F1 | A rise in filled quantity creates exactly one fill, one inbound `PairedTrade` and the `Expected` units, and is idempotent across repeated runs; an unknown order is adopted as `Information` outside `Live` and cancelled with a `Warning` in `Live`; a placed, unfilled order creates no fill (bug T3) |
| F3 | `SteamListingChecker` | High | F2 | Sold listing becomes a fill with fee split and proceeds; removed listing returns the unit to `Unlocked`; unconfirmed listing is retried once (bug T4) |
| F4 | `CsFloatPurchaseChecker`, `CsFloatSaleChecker` (calls a no-operation `DeliverCsFloatSalesUseCase` port until G5) | High | F3 | `OutcomeUnknown` purchase resolved both ways without a duplicate fill; undelivered purchase past deadline flagged; verified sale writes the fill and completes the paired trade; unknown listing adopted or flagged by mode |
| F5 | `InventoryChecker` and lock release | High | F4 | Binding of new assets to `Expected` units and setting the purchase fill's lock-until; unlock requires date **and** Steam marketable and tradable flags; only `Locked`, `Unlocked`, `Reserved`, `ListedOnCsFloat` units can become `Missing`; an `Expected` or `ListedOnSteam` unit absent for many readings stays as it is; count-off-target check |
| F6 | `SeedInventoryUseCase`, run through the `SeedInventory` and `ResynchronizeInventory` administrator commands (buttons on the Inventory page) | Medium | F5, H3 | Creates units from a Steam inventory fixture with correct states; running twice creates nothing new; resynchronize closes units no longer present and adds new ones, and refuses to run in `Live` |
| F7 | Run summary (cycle step 8), daily digest, alert routing | Low | F6 | Digest content test; no email when nothing happened (bug A9) |
| F8 | `TradeRollbackChecker`, `FeeScheduleChecker`, `FillPriceChecker`, `EvaluateKillSwitchUseCase` | High | F7, B7, D9 | Rollback engages the kill switch; each automatic trigger tested, including that buy fills of incomplete paired trades do not count as loss; never engages in `Observe`; engaged switch persists across restart; release requires an administrator action record |

**Milestone:** with F8 deployed in `Observe` and the inventory seeded once, the system runs 3 days with zero `Critical` discrepancies and with every `Information` discrepancy explained by legacy activity, before group G is switched to `DryRun`.

---

## Group G: decisions and execution

### G0 Plan trades use case — High
**Depends on:** F8. **Create:** `PlanTradesUseCase` exactly per the eight steps of "Outbound planning"; append cycle step 4.
**Acceptance:** each guard returns an empty plan with its reason; stale books ignored (bug T5); Steam balance throttle test at, below, above the maximum; plan is deterministic for identical input; no venue port is injected into this class (architecture test 9); every paired trade carries `MinimumSellerProceedsEuroCents`.

### G2 Dry-run recording and comparison report — Medium
**Depends on:** G0. **Create:** persistence of `DryRun` outbound trades and `Simulated` inbound buy orders (the latter are produced once G3 exists; this package builds the report for both); a query and page section "what would have happened": for each dry-run outbound trade, whether the books one tick later still supported it; for each simulated buy order, whether the Steam best ask or the lowest sale in the following ticks reached the order price.
**Acceptance:** in `DryRun` no write method of any venue port is called (fakes assert zero calls) across a full simulated pass.

### G1 Outbound execution — High
**Depends on:** G2, D7. **Create:** `ExecuteOutboundTradeUseCase` per its six steps; append cycle step 5, one planned trade per step.
**Acceptance:** happy path ends with fills only for the CSFloat side and `ListedOnSteam` units; CSFloat failure releases units; timeout leaves `OutcomeUnknown` and sells nothing (bug T6); fewer units than planned reduces the trade (bug T9); listings above the maximum are not bought (bug T2); the Steam book is re-read before listing and each unit is priced from its own bid level; a bid below the floor lists at `MinimumSellerProceedsEuroCents`; the Steam request carries seller proceeds (bug T10); in `Live` mode with the kill switch engaged nothing is submitted.

### G3 Inbound buy order maintenance — High
**Depends on:** G1. **Create:** `MaintainInboundBuyOrdersUseCase`; append cycle step 6, one case per step.
**Acceptance:** never two open orders per case; an unchanged market leaves the existing order untouched across 5 consecutive ticks (the case's own order is excluded from its budget); a submitted order is `AwaitingConfirmation` until seen in own listings; `DryRun` produces `Simulated` orders and no venue call; cancel when price exceeds the maximum; quantity never exceeds unlocked unreserved units; total open value never exceeds the budget or the configured maximum; kill switch cancels all; placing creates no fill and reserves no unit (bug T3).

### G4 List filled inbound units — High
**Depends on:** G3. **Create:** `ListFilledInboundUnitsUseCase` (replaces the no-operation `IInboundFillHandler`), `MaintainSellListingsUseCase` for both venues; append cycle step 7.
**Acceptance:** a fill of 3 gives exactly 3 listings; floor price respected in re-pricing on both venues; stale listing warning; a shortfall of unlocked units raises the `Critical` discrepancy; units are `ListedOnCsFloat` with reservation (bug T7).

### G5 Deliver CSFloat sales — High
**Depends on:** G4, D9. **Create:** `DeliverCsFloatSalesUseCase` (replaces the no-operation port from F4).
**Acceptance:** deadline alerts at the two configured fractions; manual mode sends no offer; automatic mode sends exactly the reserved unit; the fill itself is written by `CsFloatSaleChecker` (F4), not here.

**Milestone:** `DryRun` for 7 days, then `Live` with default tiny limits on one outbound and one inbound case.

---

## Group H: administrator web application

Can start as soon as C5 is merged. Pages read through query services in Application, never through venue ports. Tests use `WebApplicationFactory` with the test database.

| Package | Title | Complexity | Depends on | Acceptance highlights |
|---|---|---|---|---|
| H1 | Host; `/Setup` (applies migrations to an empty database, asks for the setup code, creates the one administrator with password and authenticator QR code, then disables itself); "Apply database update" button for pending migrations; cookie login with password and one-time code; global authorization; login and setup rate limit; security headers | High | C5 | On an empty database `/Setup` creates all tables and the administrator; a wrong setup code is rejected; once an administrator exists `/Setup` answers 404; unauthenticated request to any page redirects to `/Login`; wrong code rejected; attempts beyond `Administrator:LoginAttemptLimit` in the window get 429; headers present; no registration route exists (bug S4) |
| H2 | Overview page, Logs page | Low | H1 | Shows mode, kill switch, balances, last run of each scheduled job, discrepancy counts, and "database update needed" when migrations are pending |
| H3 | Cases, Inventory, Orders, Fills, Opportunities pages (read, plus case editing) | Medium | H2 | Case edit is POST with anti-forgery and audit; role offers only `None`, `Outbound`, `Inbound`; pagination; money rendered from cents with the right currency symbol (bug A8) |
| H4 | Settings page, mode switch, kill switch engage and release | High | H3, D8 | GET never changes state (test issues GET to every handler and asserts no audit row and no change) (bug S3); invalid values rejected; every change audited and alerted |
| H5 | Credentials page | High | H4 | Values never rendered (response body scan for the stored secret); only metadata shown (bugs S2, S6) |
| H6 | Reconciliation page with acknowledge; pending Steam confirmations section whose accept and deny buttons insert `AdministratorCommand` rows; "reconcile now" button; link checker test over all pages; `robots.txt` | Medium | H5, D4 | Every internal link resolves (bug A10); a command row is created and the page shows its result after the next tick processes it |

---

## Group I: deployment to simply.com

Specification: [08-hosting-and-deployment.md](08-hosting-and-deployment.md).

| Package | Title | Complexity | Depends on | Acceptance highlights |
|---|---|---|---|---|
| I1 | `arbitrage-deploy.yml` (manual button, FTPS upload with `app_offline.htm`, never touching `App_Data/`), `deployment/web.config.template` (out of process), generation of `appsettings.Production.json` from secrets, a hello page at `/` until H1 replaces it, `/health`, and `/internal/diagnostics` | Medium | A3 | Workflow passes `actionlint`; a dry-run mode lists the files it would upload; the owner runs it once and the subdomain shows the hello page; diagnostics shows runtime 10, 32-bit, out of process, outbound HTTPS results; no secret in any committed file |
| I2 | Production checks: start-up refuses an unencrypted database connection or a missing tick key; `/health` reports tick freshness; uptime monitor and scheduler instructions in `docs/runbook-simply.md` | Low | E2 | `/health` answers 503 when the last completed tick is older than three intervals; start-up validation tests |
| I3 | Go-live runbook `docs/runbook-go-live.md`: stage 9 of the owner guide as a detailed checklist | Owner + Low | G5 | Reviewed by the owner |

---

## Group L: later

| Package | Title |
|---|---|
| L2 | Read-only public data export for the main site (format agreed with the site plan) |
| L3 | Order book retention job |
| L4 | Charts on the Opportunities page (time series of rates per case) |
| L5 | Simulator rebuilt on the new domain functions and stored order books, with buy order fill modelling |
| L6 | Outbound maker style (`ListBelowAsk`) and CSFloat buy orders |

## Definition of done for the whole migration

- Every row of the bug register in [09-legacy-mapping-and-bug-register.md](09-legacy-mapping-and-bug-register.md) that names a work package has a passing test named in a merged pull request.
- The five invariants each have their test from [06-trading-engine.md](06-trading-engine.md).
- 14 consecutive days in `Live` with zero unresolved `Critical` discrepancies.
- The legacy application is offline and its repository archived.
