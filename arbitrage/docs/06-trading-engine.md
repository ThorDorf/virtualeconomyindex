# 06. Trading engine

How the scheduled work turns prices into reconciled fills. Each section names the use case class from [02-target-architecture.md](02-target-architecture.md). Option keys are defined in the options table of that document. Bug numbers (T1, A1, …) refer to [09-legacy-mapping-and-bug-register.md](09-legacy-mapping-and-bug-register.md).

## Rule zero: venue writes need `Live`

Every request that changes anything on a venue (place, cancel, re-price, list, buy, accept a sale, accept a confirmation, send a trade offer) goes through `IVenueWriteGate.EnsureAllowed()`, which throws unless `Trading:Mode = Live`. The kill switch additionally blocks everything except cancelling Steam buy orders.

In `Observe` and `DryRun` the system only reads and records. Orders, listings and inventory changes it did not cause (for example by the legacy application, which keeps trading until cutover) are **adopted**: recorded with severity `Information`, never cancelled or corrected.

## Invariants and where each is enforced

| Number | Invariant (brief section 6) | Enforced by | Test |
|---|---|---|---|
| 1 | Never sell a unit that is locked or already reserved by a CSFloat listing | `IInventoryLedger.ReserveUnlockedUnits` is the only producer of `ReservedInventoryUnit` values (internal constructor). The sell methods of the venue ports accept only `ReservedInventoryUnit`. Units unlock only when the date has passed and Steam reports them marketable and tradable | Concurrency test in C3: two parallel reservations for the last unit, exactly one succeeds. Architecture test in A5: no public constructor on `ReservedInventoryUnit`; sell port methods take no raw asset identifier |
| 2 | Each case's inventory count stays at its target, plus or minus units in flight | See "Inventory target" below | Reconciler check `InventoryCountOffTarget` |
| 3 | Log every fill with venue, price, fee, exchange rate, lock-until date and profit in CSFloat dollars | `Fill` table columns. Fills are written only through `IFillRepository.RecordFill`, only from a venue response or report, never from an intention | Database constraint tests in C4 |
| 4 | Track Steam balance and pending CSFloat proceeds separately from available capital | `BalanceSnapshot` stores them separately. `CapitalBudget` is the only spending gate and has no input for pending amounts | Unit tests in B6 |
| 5 | All fees, steamEuroValue, exchange rates and margins live in configuration | Options classes with validation | Architecture test in A5 (numeric literal scan) |

A design that breaks one of these must be rejected in review.

### Inventory target (invariant 2)

Definitions per case, from unit states:

- `effectiveCount` = units in `Expected`, `Locked`, `Unlocked` or `Reserved`. Units in `ListedOnSteam`, `ListedOnCsFloat` or `InTrade` are committed to leave and are not counted.
- `target` = `Case.InventoryTargetCount`.

A paired trade buys `q` units and commits `q` units to sale, so it leaves `effectiveCount` unchanged. The count leaves the target only through events outside a clean swap: a listing is cancelled and its unit returns (+1), a purchase never arrives (−1), a rollback, or a manual action.

Rules:

1. The engine never plans a sale without a matching purchase, and never a purchase without a matching sale.
2. `InventoryChecker` raises `InventoryCountOffTarget` (`Warning`) when `effectiveCount ≠ target`, stating the difference. Correcting a surplus or deficit is a manual administrator decision in the first release.
3. Bootstrap: the owner buys the initial inventory by hand. the Seed inventory button records it. The administrator then sets each `InventoryTargetCount` to the seeded count. A case with target 0 is never traded.
4. `Case.Role` is `None`, `Outbound` or `Inbound`. A case has one role, so outbound sells and inbound buy orders never compete for the same units.

## One trading cycle

A cycle is a sequence of steps stored in the `EngineCycle` row, advanced by ticks ([02-target-architecture.md](02-target-architecture.md) "Scheduled work"). A tick runs as many steps as fit in its time budget; the next tick continues. One cycle is open at a time.

1. **Collect** (`CollectPricesUseCase`), one case per step: trading cases first, then the other enabled cases while the cycle is younger than `Schedule:PriceFeedIntervalSeconds`.
2. **Reconcile** (`ReconcileUseCase`, starting with `CaptureBalancesUseCase`), unless a reconciliation completed within the last `Schedule:ReconciliationIntervalSeconds`. If it fails, the cycle ends here: the engine never plans on unreconciled state.
3. `EvaluateKillSwitchUseCase`.
4. `PlanTradesUseCase` (outbound plan).
5. `ExecuteOutboundTradeUseCase`, one planned trade per step (does nothing unless `Live`). Before each, if the plan is older than `Trading:MaximumPriceAgeSeconds`, the remaining planned trades are cancelled.
6. `MaintainInboundBuyOrdersUseCase`, one case per step.
7. `MaintainSellListingsUseCase` (re-pricing of own unsold listings on both venues).
8. Write the run summary and close the cycle.

Reconciliation and administrator commands also run as their own jobs between cycles. All jobs share one lock, so nothing runs concurrently.

## Collecting prices (`CollectPricesUseCase`)

Runs inside the `Engine` lock held by the tick (bug T8), one case per step.

1. At the first step of a cycle: insert `PriceFeedRun` with outcome `Running` and mark any older `Running` row as `Abandoned`.
3. Read the CSFloat price list once.
4. For the next case without a book in this run: trading cases first, then other enabled cases in order of last collection time (oldest first, so a rate-limited run does not starve the same cases every time). If the venue's stored next-allowed time is in the future, end the step and let the tick decide whether time remains to wait:
   1. CSFloat ask book, then CSFloat bid book.
   2. Steam order book in euro.
   3. Save both `OrderBookSnapshot` rows and their levels in one transaction.
   4. On failure of a case: record it, continue with the next case (bug A1). On HTTP 429 from a venue: stop requesting that venue for this run.
5. When every trading case has a book, or the cycle's collection window has passed: complete the run row with counts.

No derived statistics are recomputed over the whole history (bug A7).

## Balances (`CaptureBalancesUseCase`)

Reads the Steam wallet and the CSFloat account and writes a `BalanceSnapshot`. If either read fails, no snapshot is written and the caller is told.

## Outbound planning (`PlanTradesUseCase`)

Input: fresh order books, the balance snapshot just captured, open orders, ledger counts, runtime settings. Output: `PairedTrade` rows in state `Planned`. No venue port is injected into this class.

1. **Guards.** Return an empty plan with a reason when: mode is `Observe`; the kill switch is engaged; the exchange rate table is empty.
2. **Fresh books only.** Ignore books older than `Trading:MaximumPriceAgeSeconds` (bug T5).
3. **Quotes.** For each case with role `Outbound`, build `OutboundQuote` levels by walking the CSFloat ask book against the Steam bid book.
4. **Candidates.** A level is a candidate when `outboundRate × Trading:SteamEuroValue > 1 + Trading:MinimumCycleMargin`. The configured `SteamEuroValue` is the single reference inbound rate for outbound decisions.
5. **Steam balance throttle.** `projectedSteamBalance = steamWalletBalance + seller proceeds of all open own Steam sell listings + seller proceeds of trades already granted in this plan`. A candidate is sized so that `projectedSteamBalance + its proceeds ≤ Risk:MaximumSteamBalanceEuroCents`. (Replaces the legacy hardcoded 0.091 ratio and 0.14 margin base.)
6. **Sizing.** One `CapitalBudget`. Walk candidates in descending `outboundRate`; size each with `OpportunitySizer`. The budget shrinks with every grant (bug T1).
7. **Risk check.** `RiskEvaluator` per planned trade. Rejections are logged with the reason. The planner needs a book for every trading case; a trading case whose book could not be read in this cycle is simply left out of the plan.
8. **Persist.** Each `PairedTrade` stores `MinimumSellerProceedsEuroCents`: the smallest Steam seller proceeds per unit with `proceeds / averageCsFloatBuyPrice × SteamEuroValue > 1 + MinimumCycleMargin`. In `DryRun` trades are saved with `Mode = DryRun` and go no further.

## Outbound execution (`ExecuteOutboundTradeUseCase`)

CSFloat to Steam, for one `PairedTrade` of planned quantity `n`.

1. In one transaction: reserve `n` unlocked units of the case for this paired trade. Insert the `CsFloatPurchase` `VenueOrder` (`Planned`) with one `VenueOrderListing` row per selected CSFloat listing (listing identifier and exact price). If fewer than `n` units can be reserved, reduce `n`. If zero, cancel the trade (bug T9).
2. If the CSFloat book is older than `Trading:MaximumExecutionPriceAgeSeconds`, re-read the selected listings and drop those whose price rose above the plan.
3. Submit the CSFloat purchase with `total_price` equal to the sum of the selected listing prices (bug T2).
   - Success: for each bought listing, `RecordFill` (source `CsFloatPurchaseResponse`, identifier = the CSFloat trade identifier) and create one `Expected` unit.
   - Rejected: release the reserved units, mark the trade `Failed`.
   - Unknown outcome (timeout): mark the order `OutcomeUnknown`, keep the units reserved, sell nothing. `CsFloatPurchaseChecker` resolves it (bug T6).
4. Re-read the Steam order book for the case now.
5. For each unit bought, take the next unconsumed Steam bid level and compute `proceeds = SellerProceedsForBuyerPrice(levelPrice)`. The listing's seller proceeds are `max(proceeds, PairedTrade.MinimumSellerProceedsEuroCents)`. Insert a `SteamSellListing` `VenueOrder` (`Planned`) for one reserved unit, submit, then accept the mobile confirmation matched by creator identifier. Unit state `ListedOnSteam`.
   - So every bought unit is listed: at the bid when the bid still clears the minimum (fills at once), otherwise at the minimum (waits as a maker listing).
   - A listing that cannot be created (technical failure): the unit returns to `Unlocked`, the trade becomes `PartiallyCompleted`, discrepancy `UnhedgedPurchase` (`Warning`).
6. The Steam sale becomes a fill only when `SteamListingChecker` sees it in the Market history.

Order of the two sides: buy first, then sell. If the sell fails the account holds one extra case (bounded, visible). The reverse order could sell inventory that is never replaced.

## Inbound buy orders (`MaintainInboundBuyOrdersUseCase`)

Steam to CSFloat, maker style. For each case with role `Inbound`, target above 0:

1. Compute the planned CSFloat listing price `csFloatSellPrice = lowest CSFloat listing − Trading:CsFloatListingUndercutCents`, then `maximumBuyPrice` and the target order price per [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md).
2. Desired quantity = minimum of:
   - unlocked units of the case (each buy fill needs one unit to list),
   - remaining per-case exposure,
   - `floor(euro budget / target price)`, where the budget is computed **excluding this case's own open buy order**,
   - `floor((Risk:MaximumOpenBuyOrderValueEuroCents − value of other cases' open buy orders) / target price)`.
3. Compare with the existing open order for the case:
   - None, and desired quantity > 0: save a `VenueOrder` (`Planned`, `Mode` = current mode). In `DryRun` set it to `Simulated` and stop. In `Live` submit it; state `AwaitingConfirmation`, accept a mobile confirmation if one appears (V3), and set `Open` only when the order is visible in own listings.
   - Exists, and its price is above `maximumBuyPrice`, or the kill switch is engaged, or desired quantity is 0: cancel.
   - Exists, and the target price differs by at least `Trading:InboundBuyOrderIncrementCents`, or the desired quantity differs from the remaining quantity by more than `Trading:InboundBuyOrderQuantityTolerance`: cancel now; place the replacement on the next tick, after the reconciler has confirmed the cancellation. Never two orders for one case.
   - Otherwise: leave it.
4. Placing a buy order creates no fill and reserves or lists no unit (bug T3).

`Simulated` orders are closed (`Expired`) on the next tick and re-evaluated, so `DryRun` produces a history of the orders the strategy would have held.

## When a buy order fills (`SteamBuyOrderChecker` then `ListFilledInboundUnitsUseCase`)

`SteamBuyOrderChecker` is the only writer of Steam purchase fills. When an order's filled quantity rises from `a` to `b`:

1. `RecordFill` once (source `SteamBuyOrderStatus`, identifier `{buyOrderIdentifier}:{b}`, quantity `b − a`, lock-until from `Inventory:SteamMarketPurchaseHoldDays`).
2. Create a `PairedTrade` (direction `SteamToCsFloat`, quantity `b − a`, state `BuyFilled`) and set `Fill.PairedTradeId`.
3. Create `b − a` units in `Expected`.
4. Call `IInboundFillHandler.OnInboundFill(pairedTradeId)`.

`ListFilledInboundUnitsUseCase` implements that handler:

1. Reserve `b − a` unlocked units of the case for the paired trade. If fewer are available, raise `InboundFillWithoutSellableUnit` (`Critical`) for the shortfall.
2. `minimumAcceptablePrice` = the lowest CSFloat price with `csFloatSellerProceeds(price) × referenceOutboundRate / steamBuyFillPrice > 1 + MinimumCycleMargin`, where `referenceOutboundRate` is defined in [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md). Stored on the paired trade as `MinimumSellPriceUnitedStatesDollarCents`.
3. List each reserved unit on CSFloat at `max(lowest CSFloat listing − CsFloatListingUndercutCents, minimumAcceptablePrice)`. One `CsFloatSellListing` `VenueOrder` per unit. Unit state `ListedOnCsFloat` (bug T7).

## Re-pricing own listings (`MaintainSellListingsUseCase`)

- CSFloat listings unsold after `Trading:CsFloatListingRepriceMinutes`: re-price to the current lowest listing minus the undercut, never below the paired trade's minimum. At the floor for `Trading:CsFloatListingStaleHours`: `StaleListing` (`Warning`).
- Steam listings unsold after `Trading:SteamListingRepriceMinutes`: if the current best bid gives proceeds at or above the paired trade's minimum, re-price to it (remove and re-list, or the in-place re-price if V1 confirms it). Otherwise leave. At the floor for `Trading:SteamListingStaleHours`: `StaleListing` (`Warning`).

## Delivering CSFloat sales (`DeliverCsFloatSalesUseCase`)

Called by `CsFloatSaleChecker` when a new sale of one of our listings appears:

1. Accept the sale on CSFloat. Unit state `InTrade`. Insert `SteamTradeOffer` with `SendDeadlineUtc`.
2. If `Venues:Steam:AutomaticTradeOffers` is true: send the Steam trade offer with exactly the reserved unit, accept the mobile confirmation matched by offer identifier. If false: alert "send the trade for sale X before the deadline"; the administrator sends it with the CSFloat extension or mobile application.
3. Alert `Warning` at `Alerts:TradeOfferDeadlineWarningFraction` of the deadline and `Critical` at `Alerts:TradeOfferDeadlineCriticalFraction` if the offer is not sent.

`CsFloatSaleChecker` is the only writer of CSFloat sale fills: when CSFloat reports the trade verified it calls `RecordFill` (source `CsFloatTrade`, identifier = trade identifier, fee, lock-until = verified time + `Inventory:CsFloatPayoutDelayDays`), sets the unit `Sold` and the paired trade `Completed`. When the trade fails or is cancelled: unit back to `Unlocked` if still in inventory, discrepancy `CsFloatSaleFailed`.

## Reconciler (`ReconcileUseCase`)

Checkers run in this order. Each compares one venue source of truth with the database, records fills and state changes, and raises discrepancies. "Unknown" objects are adopted with `Information` severity unless mode is `Live`.

| Checker | Source | Actions | Discrepancy kinds |
|---|---|---|---|
| `BalanceChecker` | New balance snapshot and fills since the previous one | Compare expected and actual change, tolerance `Reconciliation:BalanceToleranceCentsPerFill` | `SteamBalanceMismatch`, `CsFloatBalanceMismatch` |
| `FeeScheduleChecker` | Steam wallet block | Compare fee constants with configuration | `FeeScheduleMismatch` (`Critical`) |
| `SteamBuyOrderChecker` | Buy order status, own listings page | Fills and paired trades as described above; close finished orders; resolve `AwaitingConfirmation` | `UnknownSteamBuyOrder` (in `Live`: `Warning`, and the order is cancelled), `BuyOrderVanished` |
| `SteamListingChecker` | Own listings, Market history | Listing gone and in history as sold: `RecordFill` (source `SteamMarketHistory`, identifier = history row identifier), unit `Sold`, outbound paired trade `Completed` when all its units are sold. Listing gone and not sold: unit `Unlocked`. Awaiting confirmation longer than `Reconciliation:ConfirmationRetryMinutes`: retry once, then warn (bug T4) | `UnconfirmedSteamListing`, `UnknownSteamListing` |
| `CsFloatPurchaseChecker` | CSFloat buyer trades | Resolve `OutcomeUnknown` purchases (same `RecordFill` identifier as the executor, so no duplicate). Purchase cancelled or failed: unit `NeverArrived`, refund recorded | `PurchaseNotDelivered` (past the seller deadline) |
| `CsFloatSaleChecker` | CSFloat seller trades, own listings | As described above | `UnknownCsFloatListing`, `CsFloatSaleFailed` |
| `TradeRollbackChecker` | Steam trade history for the last `Reconciliation:TradeHistoryLookbackDays` | Incoming trade rolled back: units `ReversedAway`. Outgoing trade rolled back: new `Locked` unit with `AcquisitionSource = ReversalReturn` | `TradeRolledBack` (`Critical`) |
| `InventoryChecker` | Steam inventory | The only writer of `Expected → Locked`: a new asset of a case binds to the oldest `Expected` unit of that case, sets `LockedUntilUtc`, and fills in the purchase fill's `LockUntilUtc`. New asset with no expected unit: new unit `AcquisitionSource = Unexplained`. Release locks that have expired **and** that Steam reports marketable and tradable. A unit in `Locked`, `Unlocked`, `Reserved` or `ListedOnCsFloat` that is absent for `Reconciliation:MissingAfterConsecutiveAbsences` readings becomes `Missing`. Units in `Expected`, `ListedOnSteam` and `InTrade` are never marked missing by absence (V18) | `UnexplainedInventoryUnit`, `InventoryUnitMissing` (`Critical` in `Live`), `InventoryCountOffTarget` |
| `FillPriceChecker` | Fills against their orders | Executed price worse than the order price, or Steam proceeds different from `SellerProceedsForBuyerPrice` | `UnexpectedFillPrice` |

Other kinds raised by use cases: `UnhedgedPurchase`, `InboundFillWithoutSellableUnit`, `StaleListing`.

First start: the **Seed inventory** button on the Inventory page (work package F6) reads the Steam inventory and creates units with `AcquisitionSource = InitialSeed`. While the legacy application still trades, the ledger drifts and the checker adopts the differences as `Information`. At cutover the **Resynchronize inventory** button rebuilds the ledger from Steam before `Live` is enabled.

## Risk limits and kill switch (`EvaluateKillSwitchUseCase`)

Limits checked by `RiskEvaluator` before each order: per-order cost, per-case exposure (units counted in `effectiveCount` plus listed units × current CSFloat best ask, plus open buy order value), maximum Steam balance, minimum balances, maximum total open buy order value.

The kill switch engages automatically when any of these holds, and stays engaged until an administrator releases it:

| Trigger | Threshold |
|---|---|
| Unresolved `Critical` discrepancies | more than `Risk:MaximumCriticalDiscrepancies` |
| A trade rollback is detected | any |
| Realised loss over 24 hours: the sum of `ProfitUnitedStatesDollarCents` over the fills of paired trades that reached `Completed` in the last 24 hours | below `−Risk:MaximumDailyLossUnitedStatesDollarCents` |
| Reconciliation has not completed successfully | for `Risk:MaximumUnreconciledMinutes` |
| A venue session is invalid | any |
| Consecutive order submissions ending `Rejected` or `OutcomeUnknown` | `Risk:MaximumConsecutiveOrderFailures` |

Engaged means: no new orders, all open Steam buy orders cancelled, existing sell listings left in place (they reduce exposure), reconciliation continues, an alert is sent. The switch never engages automatically in `Observe`.

The manual switch is a POST with anti-forgery validation and an audit entry (bug S3).

## Administrator commands (`ProcessAdministratorCommandsUseCase`)

The web application never calls a venue. Actions that need one (accept or deny a pending mobile confirmation, cancel an order, remove a listing, run reconciliation now) are rows in `AdministratorCommand`. The tick executes pending commands first, before any other job, through the same write gate, and stores the result.

## Run summary

After each cycle the application stores, and the Overview page shows: cases collected and failed, best outbound rate, trades planned, orders placed, fills recorded since the last tick, open discrepancies, balances. One daily email digest contains the same. A per-cycle email is sent only when something was executed or failed (bug A9).
