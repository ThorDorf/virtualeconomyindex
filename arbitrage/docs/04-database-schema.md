# 04. Database schema

MySQL 8.4, one database used only by the arbitrage area, starting empty. Character set `utf8mb4`, storage engine InnoDB. Created only through Entity Framework Core migrations in `Arbitrage.Infrastructure/Persistence/Migrations`. Table names are singular PascalCase. Every table has `Id bigint` auto-increment primary key unless stated. `Id` is the one permitted short form (key columns and foreign keys); identifiers issued by a venue are always spelled `…Identifier`.

Type names in the tables below are logical. Mapping: text → `varchar(n)` with an explicit length per column (255 unless a name suggests longer; `Description`, `Details`, `ErrorSummary`, `Payload`, `Result` are `text`), boolean → `tinyint(1)`, bytes → `varbinary(4096)`, uuid → `char(36)`.

Conventions:

- Money columns are `bigint` cents and their names end in `EuroCents` or `UnitedStatesDollarCents`. Where one column can hold either, it is named `...MinorUnits` and a `Currency` column (`Euro`, `UnitedStatesDollar`) sits beside it.
- Times are `datetime(6)` holding UTC, mapped to `DateTimeOffset` with a value converter that always reads and writes UTC. Names end in `Utc`.
- Enumerations are stored as text (`HasConversion<string>()`), so the data stays readable.
- Rows that are updated concurrently (`InventoryUnit`, `VenueOrder`, `PairedTrade`, `SteamTradeOffer`) carry a `RowVersion bigint` concurrency token (`IsConcurrencyToken`), incremented by the repository on every update.
- MySQL has no partial indexes. Where this document says "unique among open rows", use a nullable stored generated column that holds the key only while the row is open, with a unique index on it (unique indexes ignore nulls). Each such column is named below.
- Nothing is deleted. Rows end in a terminal state.

## Reference data

### Case

| Column | Type | Notes |
|---|---|---|
| `Id` | bigint | |
| `MarketHashName` | text, unique | Exact Steam name, for example `Kilowatt Case` |
| `SteamItemNameIdentifier` | bigint, null | Needed for the Steam order book. Filled by the price feed when discoverable (V1) |
| `IsEnabled` | boolean | Price feed collects only enabled cases |
| `Role` | text | `None`, `Outbound`, `Inbound` |
| `InventoryTargetCount` | integer | Invariant 2 target. Zero means hold none |
| `MaximumExposureUnitedStatesDollarCents` | bigint | Per-case exposure limit |
| `PublisherFeeRateOverride` | numeric(6,4), null | Per-item Steam publisher fee when it differs from the default |

Seed: the 40 cases of the 2026-12-16 scan (`scans/case-scan-2026-12-16.csv` in the project files), all `IsEnabled = true`, `Role = None`, target 0. Roles and targets are set by the administrator. The recommended allocation in the brief (Fracture outbound; Hydra, Gamma, eSports 2014 Summer, Shadow, eSports 2013 Winter, Breakout inbound) is documentation, not a seed.

## Price feed

### PriceFeedRun

`Id`, `StartedUtc`, `CompletedUtc` null, `Outcome` (`Running`, `Completed`, `CompletedWithErrors`, `Failed`, `Abandoned`), `CasesAttempted`, `CasesSucceeded`, `ErrorSummary` text null.

### OrderBookSnapshot

One per case, venue and run.

`Id`, `PriceFeedRunId`, `CaseId`, `Venue` (`Steam`, `CsFloat`), `CapturedUtc`, `Currency`, `BestBidMinorUnits` null, `BestAskMinorUnits` null, `BidLevelCount`, `AskLevelCount`. Unique (`PriceFeedRunId`, `CaseId`, `Venue`).

### OrderBookLevel

`Id`, `OrderBookSnapshotId`, `Side` (`Bid`, `Ask`), `PriceMinorUnits`, `Quantity` integer, `LevelIndex` integer (0 is best). Index on `OrderBookSnapshotId`.

Per-level quantity, not cumulative. Steam levels are in euro, CSFloat levels in US dollars.

Retention: full levels for 90 days. Older snapshots keep the snapshot row and the best 5 levels per side (a monthly maintenance job, work package L3).

### ExchangeRateObservation

`Id`, `ObservedUtc`, `RateDate` date, `UnitedStatesDollarsPerEuro` numeric(12,6), `Source` text. Reporting only.

## Inventory ledger

### InventoryUnit

One row per physical case item that the account holds or has held.

| Column | Type | Notes |
|---|---|---|
| `Id` | bigint | |
| `CaseId` | bigint | |
| `SteamAssetIdentifier` | text, null | Current asset identifier in the Steam inventory. Changes whenever the item changes owner. Unique among open units through generated column `OpenSteamAssetIdentifier` (the identifier while `State` is not terminal, else null) |
| `State` | text | See state machine |
| `LockedUntilUtc` | datetime, null | Set when `State = Locked` |
| `AcquisitionSource` | text | `InitialSeed`, `CsFloatPurchase`, `SteamMarketPurchase`, `ReversalReturn`, `Unexplained` |
| `AcquisitionFillId` | bigint, null | The fill that brought it in |
| `AcquiredUtc` | datetime | |
| `AcquisitionCostMinorUnits`, `AcquisitionCurrency` | | For exposure and reporting |
| `ReservedForPairedTradeId` | bigint, null | Set by the reservation, in states `Reserved`, `ListedOnSteam`, `ListedOnCsFloat`, `InTrade` |
| `ListingVenueOrderId` | bigint, null | The sell listing that carries this unit, in states `ListedOnSteam`, `ListedOnCsFloat`, `InTrade` |
| `ConsecutiveAbsences` | integer | Inventory readings in a row that did not contain the unit |
| `DisposalFillId` | bigint, null | The fill that sold it |
| `LastSeenInInventoryUtc` | datetime, null | Updated by inventory synchronisation |
| `StateChangedUtc` | datetime | |
| `RowVersion` | bigint | Concurrency token |

Indexes: (`CaseId`, `State`, `AcquiredUtc`), unique on `OpenSteamAssetIdentifier`.

### InventoryUnitState machine

```
Expected ──arrives──> Locked ──lock expires──> Unlocked
Unlocked ──reserve──> Reserved ──listing created──> ListedOnSteam | ListedOnCsFloat
Reserved ──order failed──> Unlocked
ListedOnSteam ──sold──> Sold                    ListedOnSteam ──cancelled──> Unlocked
ListedOnCsFloat ──buyer found──> InTrade        ListedOnCsFloat ──cancelled──> Unlocked
InTrade ──trade accepted──> Sold                InTrade ──trade failed or cancelled──> Unlocked
Sold ──trade rolled back──> Locked (new unit row with AcquisitionSource = ReversalReturn; the old row stays Sold and gets a discrepancy)
Locked | Unlocked | Reserved | ListedOnCsFloat ──absent from inventory for the configured number of readings──> Missing
(Expected, ListedOnSteam and InTrade are never marked Missing by absence: such units are legitimately not in the inventory)
Expected ──never arrives within tolerance──> NeverArrived
Locked/Unlocked received by trade ──sender rolled back──> ReversedAway
```

Terminal states: `Sold`, `Missing`, `NeverArrived`, `ReversedAway`.

- `Expected`: a purchase fill exists but the item is not yet visible in the inventory (CSFloat seller has not sent the trade, or a Steam Market purchase has not appeared).
- `Locked`: in inventory, not sellable. `LockedUntilUtc = arrival time + lock days + LockSafetyMarginHours`. Lock days come from `InventoryOptions`: `SteamTradeProtectionDays` for items received by trade, `SteamMarketPurchaseHoldDays` for Steam Market purchases (unverified, V2).
- A unit becomes `Unlocked` only when **both** hold: `LockedUntilUtc` has passed, and the latest Steam inventory reading reports it marketable and tradable. Steam is the authority. The date alone is not enough.

`InventoryUnitTransitions` in the domain holds the single table of allowed transitions. Any other transition throws. Every transition writes an `InventoryUnitEvent`.

**Invariant 1** is enforced here: the only way to get a unit to sell is `IInventoryLedger.ReserveUnlockedUnits(caseId, quantity, venueOrderId)`, `IInventoryLedger.ReserveUnlockedUnits(caseId, quantity, pairedTradeId)`. Inside one transaction it runs `SELECT … WHERE CaseId = … AND State = 'Unlocked' ORDER BY AcquiredUtc LIMIT … FOR UPDATE SKIP LOCKED`, updates exactly those rows to `Reserved`, and returns them as `ReservedInventoryUnit` values. That type has an internal constructor, and the sell methods of the venue ports accept nothing else.

### InventoryUnitEvent

`Id`, `InventoryUnitId`, `FromState`, `ToState`, `OccurredUtc`, `Reason` text, `RelatedVenueOrderId` null, `RelatedFillId` null. Append only.

## Orders, trades and fills

### PairedTrade

One planned swap: a buy on one venue and the matching sell on the other.

`Id`, `Direction` (`CsFloatToSteam`, `SteamToCsFloat`), `CaseId`, `PlannedQuantity`, `PlannedBuyPriceMinorUnits`, `PlannedSellPriceMinorUnits`, `ExpectedCycleMultiplier` numeric(10,6), `ReferenceRate` numeric(10,6), `PriceFeedRunId` null, `Mode` (`DryRun`, `Live`), `State` (`Planned`, `BuyPlaced`, `BuyFilled`, `SellPlaced`, `Completed`, `PartiallyCompleted`, `Failed`, `Cancelled`), `MinimumSellerProceedsEuroCents` null (outbound floor), `MinimumSellPriceUnitedStatesDollarCents` null (inbound floor), `CreatedUtc`, `CompletedUtc` null, `FailureReason` null, `RowVersion`.

Terminal states: `Completed`, `PartiallyCompleted`, `Failed`, `Cancelled`.

Outbound paired trades are created by `PlanTradesUseCase`. Inbound paired trades are created by `SteamBuyOrderChecker` when a buy order fills, in state `BuyFilled`.

### VenueOrder

Every order or listing this system places on a venue.

| Column | Notes |
|---|---|
| `Id` | |
| `PairedTradeId` | null for Steam buy orders (their fills carry the paired trade) and for adopted orders |
| `Mode` | `DryRun`, `Live` |
| `IsAdopted` | true when the reconciler found it on the venue without having placed it |
| `IdempotencyKey` | uuid, unique. Generated before submission |
| `Venue` | `Steam`, `CsFloat` |
| `Kind` | `SteamBuyOrder`, `SteamSellListing`, `CsFloatPurchase`, `CsFloatSellListing` |
| `CaseId` | |
| `Currency`, `UnitPriceMinorUnits` | For `SteamSellListing` this is the **buyer** price; `SellerProceedsMinorUnits` holds what was sent to Steam |
| `SellerProceedsMinorUnits` | null for buys |
| `Quantity`, `FilledQuantity` | |
| `State` | `Planned`, `Simulated`, `Submitted`, `AwaitingConfirmation`, `Open`, `PartiallyFilled`, `Filled`, `Cancelled`, `Rejected`, `OutcomeUnknown`, `Expired`. Terminal: `Filled`, `Cancelled`, `Rejected`, `Expired` |
| `ExternalIdentifier` | Steam buy order id, Steam listing id, CSFloat listing id or purchase reference |
| `SubmittedUtc`, `LastCheckedUtc`, `ClosedUtc` | |
| `FailureReason` | |

A `SteamSellListing` and a `CsFloatSellListing` cover exactly one inventory unit each (`Quantity = 1`), because each asset is listed separately. A `SteamBuyOrder` can cover many.

At most one open `SteamBuyOrder` per case (Steam allows one buy order per item): generated column `OpenSteamBuyOrderCaseId` = `CaseId` when `Kind = 'SteamBuyOrder'` and `Mode = 'Live'` and `State` is not terminal, else null, with a unique index.

### VenueOrderListing

The CSFloat listings a `CsFloatPurchase` order selected. `Id`, `VenueOrderId`, `CsFloatListingIdentifier`, `PriceUnitedStatesDollarCents`, `Outcome` (`Selected`, `Bought`, `Dropped`, `Failed`).

### Fill

A confirmed execution reported by a venue. Invariant 3.

| Column | Notes |
|---|---|
| `Id` | |
| `VenueOrderId` | |
| `PairedTradeId` | null only for adopted activity |
| `Venue`, `Side` (`Buy`, `Sell`), `CaseId` | |
| `Quantity` | |
| `Currency`, `UnitPriceMinorUnits` | Price actually executed |
| `FeeMinorUnits` | Fee paid by this account (Steam seller fees, CSFloat seller fee; 0 for buys) |
| `NetAmountMinorUnits` | Signed. Negative for buys |
| `UnitedStatesDollarsPerEuro` | The latest stored `ExchangeRateObservation` at fill time. The application does not leave `Observe` while that table is empty, so a value always exists |
| `SteamEuroValue` | Configured value at fill time |
| `LockUntilUtc` | Nullable. Steam purchase: purchase time plus hold days. CSFloat purchase: null until the item arrives, then set by `InventoryChecker` (the only update ever made to a fill). CSFloat sale: when proceeds become available. Steam sale: null |
| `ProfitUnitedStatesDollarCents` | Signed, per [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md) |
| `OccurredUtc`, `RecordedUtc` | |
| `ExternalIdentifier` | Unique with `Source`. Makes recording idempotent. Scheme per source: `SteamBuyOrderStatus` = `{buy order identifier}:{cumulative filled quantity}`; `SteamMarketHistory` = the history row identifier; `CsFloatPurchaseResponse` and `CsFloatTrade` = the CSFloat trade identifier (both sources share one namespace, so the unique index is on `Venue` + `ExternalIdentifier`) |
| `Source` | `SteamMarketHistory`, `SteamBuyOrderStatus`, `CsFloatTrade`, `CsFloatPurchaseResponse`, `ManualCorrection` |

### SteamTradeOffer

Outgoing trade offers that deliver CSFloat sales, and incoming trades that deliver CSFloat purchases.

`Id`, `Direction` (`Outgoing`, `Incoming`), `CsFloatTradeIdentifier`, `SteamTradeOfferIdentifier` null, `SteamTradeIdentifier` null, `CounterpartySteamIdentifier`, `State` (`AwaitingSend`, `AwaitingConfirmation`, `Sent`, `Accepted`, `Declined`, `Cancelled`, `Expired`, `RolledBack`), `SendDeadlineUtc`, `SentUtc`, `AcceptedUtc`, `ProtectionEndsUtc`, `RolledBackUtc`, `VenueOrderId`.

Join table `SteamTradeOfferUnit` (`SteamTradeOfferId`, `InventoryUnitId`).

## Balances

### BalanceSnapshot

`Id`, `CapturedUtc`, `SteamWalletEuroCents`, `SteamWalletPendingEuroCents` (0 if Steam reports none), `CsFloatAvailableUnitedStatesDollarCents`, `CsFloatPendingUnitedStatesDollarCents`, `OpenSteamBuyOrderValueEuroCents`, `InventoryValueUnitedStatesDollarCents` (units × current CSFloat best ask), `Source` (`Scheduled`, `BeforeExecution`, `AfterExecution`).

Available capital is always computed by `CapitalBudget` from the latest snapshot and open orders. Pending amounts are stored but never spent. Invariant 4.

## Reconciliation and risk

### ReconciliationRun

`Id`, `StartedUtc`, `CompletedUtc`, `Outcome`, `ChecksRun`, `DiscrepanciesFound`.

### ReconciliationDiscrepancy

`Id`, `ReconciliationRunId`, `Kind`, `Severity` (`Information`, `Warning`, `Critical`), `CaseId` null, `InventoryUnitId` null, `VenueOrderId` null, `Description`, `ExpectedValue`, `ActualValue`, `DetectedUtc`, `ResolvedUtc` null, `Resolution` (`AutomaticallyCorrected`, `AcknowledgedByAdministrator`, null), `ResolvedBy` null.

Kinds are listed in [06-trading-engine.md](06-trading-engine.md).

### KillSwitchEvent

`Id`, `OccurredUtc`, `Action` (`Engaged`, `Released`), `Reason`, `TriggeredBy` (`Automatic`, administrator name), `Details`.

### AdministratorCommand

Work the administrator pages ask the scheduled work to do (pages never call a venue themselves). `Id`, `Kind` (`AcceptConfirmation`, `DenyConfirmation`, `CancelVenueOrder`, `RemoveListing`, `ReconcileNow`, `SeedInventory`, `ResynchronizeInventory`), `Payload` (JSON), `RequestedUtc`, `RequestedBy`, `State` (`Pending`, `Completed`, `Failed`), `CompletedUtc` null, `Result` null.

### ScheduledJob

`Kind` text primary key (`AdministratorCommands`, `Reconciliation`, `TradingCycle`, `SessionMaintenance`), `LastStartedUtc`, `LastCompletedUtc`, `LastOutcome`, `LastDurationMilliseconds`. Not audited. `/health` reads it.

### EngineCycle

One trading cycle in progress or finished. `Id`, `StartedUtc`, `CompletedUtc` null, `CurrentStep` (`Collect`, `Reconcile`, `KillSwitch`, `Plan`, `Execute`, `MaintainBuyOrders`, `MaintainListings`, `Summary`, `Done`, `Abandoned`), `PriceFeedRunId`, `StepCursor` text null (the next case or paired trade to handle), `LastProgressUtc`. A cycle with no progress for 3 × `Schedule:PriceFeedIntervalSeconds` is set `Abandoned` and a new one starts.

### VenueRateState

`Venue` primary key (`SteamListingPage`, `SteamOther`, `CsFloat`), `NextAllowedUtc`, `BlockedUntilUtc` null, `LastStatusCode`. Updated by the rate limiting handler so spacing and back-off survive between ticks and application restarts.

### Administrator

`Id`, `UserName`, `PasswordHash` (ASP.NET Core `PasswordHasher`), `ProtectedOneTimePasswordSecret` (Data Protection), `CreatedUtc`, `LastLoginUtc`. At most one row. Created only by the setup page.

### LogEntry

`Id`, `OccurredUtc`, `Level` (`Warning`, `Error`, `Critical`), `Category`, `Message`, `Exception` null. Messages pass through the same redaction as HTTP logs. Rows older than `Logging:RetentionDays` are deleted by the reconciliation job (the one exception to "nothing is deleted").

The current kill switch state is the latest row. Engaged means the executor places nothing and inbound order maintenance cancels all open Steam buy orders.

## Settings, credentials, audit

### RuntimeSetting

`Key` text primary key (for example `Trading:MinimumCycleMargin`), `Value` text, `ChangedUtc`, `ChangedBy`. Every change also writes `AuditLogEntry`. Values are validated by the same options validators before saving.

### VenueCredential

`Name` text primary key (allowed names: `CsFloatApiKey`, `SteamRefreshToken`, `SteamAccountName`, `SteamPassword`, `SteamGuardSharedSecret`, `SteamGuardIdentitySecret`, `SteamGuardDeviceIdentifier`, `SteamIdentifier`, `SteamWebApiAccessToken`), `ProtectedValue` bytes (Data Protection output), `UpdatedUtc`, `ExpiresUtc` null. Never selected by the web project except to show `UpdatedUtc` and `ExpiresUtc`.

### AuditLogEntry

`Id`, `OccurredUtc`, `Actor`, `Action`, `Target`, `OldValue` null, `NewValue` null, `RemoteAddress`. Secrets are recorded as `changed`, never by value.

### DataProtectionKey

Not used. The key ring is in `App_Data/keys` in the application folder, so that a database copy alone cannot decrypt credentials.

## Migration list

| Migration | Tables |
|---|---|
| `InitialReferenceData` | `Case` with seed |
| `PriceFeed` | `PriceFeedRun`, `OrderBookSnapshot`, `OrderBookLevel`, `ExchangeRateObservation` |
| `InventoryLedger` | `InventoryUnit`, `InventoryUnitEvent` |
| `OrdersAndFills` | `PairedTrade`, `VenueOrder`, `VenueOrderListing`, `Fill`, `SteamTradeOffer`, `SteamTradeOfferUnit` |
| `BalancesAndReconciliation` | `BalanceSnapshot`, `ReconciliationRun`, `ReconciliationDiscrepancy`, `KillSwitchEvent` |
| `SettingsAndAudit` | `RuntimeSetting`, `VenueCredential`, `AuditLogEntry`, `AdministratorCommand`, `ScheduledJob`, `EngineCycle`, `VenueRateState`, `Administrator`, `LogEntry` |
