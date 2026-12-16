# 09. Legacy mapping and bug register

Legacy names come from the code base explanation of legacy pull request 25. The legacy code was not read for this plan. Before porting any wire format, the implementer reads the named legacy file for request details only (headers, form fields), never for logic, and never copies credentials or personal data.

## Component mapping

| Legacy | New | What changes |
|---|---|---|
| `ApiController.Index` (public URL with token, starts a whole run) | `/internal/tick` with a secret key, advancing `RunScheduledWorkUseCase` | Bounded slices that resume, single-run lock, cannot change settings |
| `PriceFetcher.FetchAndInsertCasePrices` | `CollectPricesUseCase`, `CaptureBalancesUseCase` | Collect all cases first, decide afterwards. A failed case does not stop the run. No history recomputation |
| `SteamApi.GetSteamMarketPrice` | `SteamMarketClient.GetOrderBook` | Euro, listing page parser, bounded retries, shared rate limiter |
| `SteamApi.GetSteamInventory` | `SteamAccountClient.GetInventory` | Paging without duplicates, unknown assets not sellable |
| `SteamApi.CreateBuyOrderAsync`, sell and wallet methods | `SteamMarketClient` write methods, `GetWallet` | Currency from configuration, seller proceeds from the exact function, no hardcoded cookies or billing data |
| `CsFloatApi` | `CsFloatClient` | API key authentication, integer cent comparisons, buy at listing price |
| `CsFloatApi.AcceptAllSales` | `DeliverCsFloatSalesUseCase` | Tracks each sale as a `SteamTradeOffer` with a deadline, optional automatic sending |
| `Services/API/SteamGuard` (vendored SteamAuth) | `Infrastructure/Steam/SteamGuard*` | Ported, matched by creator identifier, secrets encrypted with keys outside the database |
| `AnalysisService` order book walk, `NetProceeds`, `DirectionalOpportunity` | `RateCalculator`, `CycleEvaluator`, `OutboundQuote`, `InboundQuote` | Exact fees, typed money, no rounding before comparison, no in-place mutation of order books |
| `AnalysisService.CalculateMinPercentageForSteamWithProfit` | `InboundBuyOrderPricer` | Same algebra, expressed as a maximum buy price in cents |
| `TradeExecutor.DiscoverExceptionalOpportunities` | `PlanTradesUseCase`, `OpportunitySizer`, `CapitalBudget` | Budget decremented per grant, no added phantom capital, configured Steam balance band instead of 0.14 and 0.091 |
| `TradeExecutor.ExecuteTrade`, `TradeExecution` | `ExecuteOutboundTradeUseCase`, `MaintainInboundBuyOrdersUseCase`, `ListFilledInboundUnitsUseCase` | Orders persisted before submission, fills only from venue reports, maker inbound |
| `PassSafetyChecks` (200 dollar cap, 50% and −30% floors) | `RiskEvaluator` with `RiskOptions` | All limits configurable, plus exposure, balance band, kill switch |
| `MainDatabase` (ADO.NET on SQL Server, schema in a comment) | `ArbitrageDatabaseContext` with migrations on an empty MySQL database. No data is carried over | See [04-database-schema.md](04-database-schema.md) |
| `tradeExecutions` table | `PairedTrade`, `VenueOrder`, `Fill` | Intent, placement and fill are separate records |
| `portfolioUpdates` | `BalanceSnapshot` | Native currencies, pending amounts separate |
| `baselineInventory` (unused) | `Case.InventoryTargetCount` | Actually enforced |
| `executor`, `requiredMargin` tables | `RuntimeSetting`, `KillSwitchEvent` | Audited, validated |
| `sessionKey`, `steamLoginSecure`, `steamSessionId`, `SDASetup` | `VenueCredential` | Encrypted, never displayed |
| `mainLog`, `requestLog` | Redacted `LogEntry` rows with retention, `AuditLogEntry` | No venue response bodies with credentials in the database |
| `ExchangeRateService` (Frankfurter) | `FrankfurterExchangeRateProvider` | Reporting only |
| `EmailService` | `SmtpAlertSender` | Digest, correct subjects |
| `SettingsController` (GET changes state) | Settings and Credentials pages | POST with anti-forgery |
| `AuthenticatorController` | Pending confirmations section of the Reconciliation page; accept and deny become `AdministratorCommand` rows | |
| `AnalysisController` pages | Opportunities page (first release: rates table and cycle matrix; charts later, group L) | |
| `PortfolioController` | Overview and Fills pages | |
| `SimulationService`, `SimulatorController` | Not ported in the first release | |
| `AccountController` register, `HomeController`, `CasesController` public pages, `SitemapController` | Dropped | Public content belongs to the main site |
| `AdminOnlyAttribute` | Global authorization policy | |
| FTP publish profile from Visual Studio | GitHub Actions FTPS deployment, out-of-process `web.config`, settings from GitHub secrets | |

## Bug register

Every known defect of the legacy application, the design element that removes it, and the test that proves it. "Work package" refers to [10-work-packages.md](10-work-packages.md).

### Affecting real trades

| Number | Legacy bug | Fixed by | Proof | Work package |
|---|---|---|---|---|
| T1 | Wallet never decremented while sizing; each opportunity sized against the full wallet; hardcoded +500 and +1,000 dollars of capital | `CapitalBudget.TryReserve` reduces the budget; budget starts from real balance minus open commitments minus reserve | Property test "reserved never exceeds available"; regression test with three 6-dollar opportunities and a 10-dollar wallet | B6 |
| T2 | Integer division `listing.Price / 100` lets listings up to 0.99 dollars too expensive pass; purchase sent at the opportunity price | Integer cent comparison; `total_price` is the sum of selected listing prices | Unit test with listings at 17, 18, 99 cents and a maximum of 17 | D7, G1 |
| T3 | A Steam buy order counts as bought when placed; inventory listed on CSFloat at once | Buy orders are `VenueOrder` rows; fills come from `SteamBuyOrderChecker`; CSFloat listing only for the filled quantity | Use case test: place order, no fill reported, assert no unit reserved and no listing | F2, G3, G4 |
| T4 | A sale counts when the listing is created; confirmation matched by a dot-decimal euro string | Fills from Market history; confirmation matched by creator identifier; culture-aware money parser | Parser tests for `0,25€`; checker test | D1, D4, F3 |
| T5 | Earlier cases re-evaluated with stale prices and mutated quantities | Decide once after collection, maximum price age, immutable order books | Test: book older than the limit is ignored | C2, G0 |
| T6 | Exception in the batch loop skips the database insert of executions already sent | Order row saved before submission, updated after | Test: client throws after submit; row exists as `OutcomeUnknown` | G1 |
| T7 | Steam to CSFloat modelled as selling into the CSFloat bid but executed as a listing at the bid price; unit not reserved | Listing style explicit; unit state `ListedOnCsFloat` with reservation | Ledger test | G4 |
| T8 | No guard against overlapping runs | `ISingleRunLock` with a MySQL named lock (`GET_LOCK`) | Integration test with two simultaneous ticks | C6, E2 |
| T9 | Missing other-venue inventory item used without null check | Reservation returns zero units; trade cancelled cleanly | Test | G1 |
| T10 | Steam listing sends `round(bid × 0.87)`: 87 instead of 88 at a 100-cent bid | `SellerProceedsForBuyerPrice` | Fee vectors | B2 |
| T11 | Steam prices read in US dollars, orders placed in euro at the central bank rate | Euro end to end (decision D11) | Architecture test: `ReportingConverter` is referenced only from types in a `Reporting` namespace | A5, B1, D2 |
| T12 | Margin rounded to whole percent before the threshold test | Unrounded `decimal` comparison | Test: 1.0349 with margin 0.03 is accepted, 1.0299 rejected | B4 |
| T13 | Flat 13% Steam fee: wrong by up to about 1 point either way above 15 cents (for example 22 exact against 21.75 at 25 cents), and up to 2.6 times too optimistic below 15 cents | Exact fee function | Fee vectors and property tests | B2 |
| T14 | `CreateBuyOrderAsync` ignores its currency argument and overwrites session arguments | Currency and session come from one provider | Contract test on the request body | D5 |

### Affecting data and analysis

| Number | Legacy bug | Fixed by | Work package |
|---|---|---|---|
| A1 | One CSFloat failure aborts all remaining cases | Per-case error handling, per-venue stop only on 429 | E1 |
| A2 | Steam retry counter reset on each recursion, endless retry every 70 seconds | Bounded retries in the resilience pipeline, back-off through the rate limiter | D1 |
| A3 | Inventory descriptions added again per page, double counting above 750 items | One description lookup across pages | D5 |
| A4 | Wallet update written with unconverted totals when the exchange rate is missing | Balances stored in native currency; exchange rate for reporting only; last stored rate reused | D8, F1 |
| A5 | Simulator "hack" sets the last CSFloat level to 100 million units | No fake depth; simulator not ported | not applicable |
| A6 | Simulator `IsRunning` never reset; static shared state | Simulator not ported. No static mutable state anywhere (analyzer rule) | A2 |
| A7 | History recomputed on every run | Removed | E1 |
| A8 | `PortfolioController.GetPortfolioValue` serialises a dictionary keyed by date, which fails | New pages return typed lists | H3 |
| A9 | Email subject direction from the first trade; email sent with no executions; asset table with two headers and one cell | New digest | F7 |
| A10 | Unreachable routes; redirect to a missing action; view posting to a missing action | New Razor Pages; link checker test over all pages | H6 |
| A11 | Methods throw on empty data (`First`, `Min`, division by zero) | Result types; empty books yield no quote | B3 |

### Security

| Number | Legacy problem | Fixed by | Work package |
|---|---|---|---|
| S1 | Database, SMTP passwords and the run token in `Web.config` and git history | Environment variables, clean history, gitleaks | A4, I2 |
| S2 | Steam cookies, session identifier, Steam identifier, billing name and address in source | `VenueCredential`, scrubbed fixtures | D3, H5 |
| S3 | Settings changes, including the trading switch, are GET without anti-forgery | POST, anti-forgery, audit, alert | H4 |
| S4 | Open registration | No registration | H1 |
| S5 | Steam Guard file stored beside its own key | Data Protection with the key ring outside the database | C5 |
| S6 | Full venue responses in `requestLog`; settings page displays stored session values | Redacting log handler; write-only credentials page | D1, H5 |
| S7 | Run trigger reachable from the internet, starting an unbounded run | Key compared in constant time, 404 on a wrong key, bounded slice, lock, no settings changes possible | E2 |

### Missing capabilities (brief "known gaps")

| Gap | Delivered by | Work package |
|---|---|---|
| No persisted inventory ledger | `InventoryUnit`, `InventoryUnitEvent`, `IInventoryLedger` | C3, F5, F6 |
| No reconciler | `ReconcileUseCase` and its checkers | F1 to F8 |
| CSFloat inventory not filtered on tradable status | Sell requests take units only from the ledger, which follows Steam's marketable and tradable flags; CSFloat's own inventory view is cross-checked | F5 |
| Steam fee flat 13% | `SteamMarketFeeCalculator` | B2 |
| No maker pricing for the Steam to CSFloat direction | `InboundBuyOrderPricer`, `MaintainInboundBuyOrdersUseCase` | B5, G3 |
| No per-case exposure, Steam balance maximum or automatic kill switch | `RiskEvaluator`, `EvaluateKillSwitchUseCase` | B7, F8 |
| Schema existed only as a code comment | Entity Framework Core migrations on an empty MySQL database | C1 to C5 |
| Outgoing CSFloat trade offers not created by the application | `DeliverCsFloatSalesUseCase` with optional automatic sending | G5 |
