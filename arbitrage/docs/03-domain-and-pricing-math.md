# 03. Domain and pricing math

All of this is implemented in `Arbitrage.Domain` as pure functions and tested with the vectors in this document. Depends on venue facts: Steam fee rule (third-party confirmed mirror of Steam's own script), CSFloat seller fee 2% (third-party confirmed), CSFloat fee rounding (**unverified**, configurable).

## Money types

```
readonly record struct EuroCents(long Value)
readonly record struct UnitedStatesDollarCents(long Value)
```

- Only same-type addition, subtraction, comparison, and multiplication by an integer quantity.
- No implicit conversion between the two, and none to or from `decimal`.
- Conversion between currencies exists in exactly one place, `ReportingConverter`, takes an explicit rate and is used only for reporting and profit valuation, never for trade decisions.
- Parsing venue text into cents happens in the infrastructure parsers, with tests for `0,25€`, `0.25`, `1.234,56€` and `--`.

## Steam Market fee

Inputs from `SteamMarketFeeSchedule`: `SteamFeeRate` (0.05), `PublisherFeeRate` (0.10), `MinimumSteamFeeCents` (1), `MinimumPublisherFeeCents` (1), `BaseFeeCents` (0). The publisher rate can differ per item since a November 2026 Steam update (third-party report), so the schedule is resolved per case: `Case.PublisherFeeRateOverride` if set, else the default.

For seller proceeds `r` in cents, `r ≥ 1`:

```
steamFee(r)     = max(MinimumSteamFeeCents,     floor(SteamFeeRate     × r)) + BaseFeeCents
publisherFee(r) = max(MinimumPublisherFeeCents, floor(PublisherFeeRate × r))
buyerPrice(r)   = r + steamFee(r) + publisherFee(r)
```

`floor(rate × r)` is computed with `decimal`, never `double`.

```
steamSellerProceeds(price) = the largest r ≥ 1 with buyerPrice(r) ≤ price, or none if buyerPrice(1) > price
```

`buyerPrice` is strictly increasing in `r`, so implement it as: start at `r = floor(price / (1 + SteamFeeRate + PublisherFeeRate)) + 2`, decrease while `buyerPrice(r) > price`. Return a nullable result. Never approximate with a flat 13% or `price / 1.15`.

Functions on `SteamMarketFeeCalculator`:

| Function | Meaning |
|---|---|
| `BuyerPriceForSellerProceeds(EuroCents proceeds)` | `buyerPrice(r)` |
| `SellerProceedsForBuyerPrice(EuroCents price)` | `steamSellerProceeds(price)`, nullable |
| `FeeForSellerProceeds(EuroCents proceeds)` | `steamFee + publisherFee`, with both parts available separately for the fill log |

When listing on Steam, the request carries **seller proceeds**, not the buyer price. To sell into a bid of `b` cents, send `SellerProceedsForBuyerPrice(b)`. The legacy code sent `round(b × 0.87)`, which loses 1 cent at `b = 100` (sends 87, exact is 88).

### Test vectors (default schedule)

| Buyer price (cents) | Seller proceeds | Steam fee | Publisher fee |
|---|---|---|---|
| 1 | none | | |
| 2 | none | | |
| 3 | 1 | 1 | 1 |
| 4 | 2 | 1 | 1 |
| 5 | 3 | 1 | 1 |
| 10 | 8 | 1 | 1 |
| 17 | 15 | 1 | 1 |
| 21 | 19 | 1 | 1 |
| 22 | 19 (buyer price 22 is unreachable, 1 cent unused) | 1 | 1 |
| 23 | 20 | 1 | 2 |
| 25 | 22 | 1 | 2 |
| 100 | 88 | 4 | 8 |
| 115 | 100 | 5 | 10 |
| 150 | 131 | 6 | 13 |
| 300 | 261 | 13 | 26 |

Property tests (all `price` from 1 to 100,000 cents):

1. If `r = SellerProceedsForBuyerPrice(price)` exists then `buyerPrice(r) ≤ price < buyerPrice(r + 1)`.
2. `SellerProceedsForBuyerPrice(buyerPrice(r)) = r` for all `r` from 1 to 100,000.
3. `SellerProceedsForBuyerPrice` is non-decreasing in `price`.

Cross-check (work package B2): a second test implementation ports Steam's own iterative script algorithm (start at `trunc(amount / 1.15)`, compute forward, step up or down at most 10 times) using `double` as the script does, and asserts that seller proceeds equal the search implementation for every price from 3 to 100,000 cents. A mismatch must be reported to the owner, not silenced.

## CSFloat fee

```
csFloatSellerFee(price)      = round(SellerFeeRate × price) using SellerFeeRounding   (default Up, unverified, see V9)
csFloatSellerProceeds(price) = price − csFloatSellerFee(price)
```

Per item, in US dollar cents. No buyer fee. Vectors with rounding `Up`: 17 → fee 1, proceeds 16. 82 → fee 2, proceeds 80. 100 → 2, 98. 1 → 1, 0.

Note the consequence for cheap cases: with rounding up, a 17-cent case pays 5.9%, not 2%. The brief's formula `floatPrice × (1 − 0.02)` is the limit for expensive items. The code uses the per-item function. If verification item V9 shows CSFloat does not round per item, set `SellerFeeRounding` accordingly.

Deposit fee and withdrawal fee are not part of the cycle. They are applied in reporting: `withdrawableValue = balance × (1 − WithdrawalFeeRate)`.

## Rates

For one case, with `steamPrice` in euro cents and `csFloatPrice` in US dollar cents:

```
outboundRate = steamSellerProceeds(steamSellPrice) / csFloatBuyPrice        euro gained per dollar spent
inboundRate  = csFloatSellerProceeds(csFloatSellPrice) / steamBuyPrice      dollars gained per euro spent
cycleMultiplier(outboundCase, inboundCase) = outboundRate × inboundRate
```

Which price is used depends on the execution style:

| Quantity | `SellIntoBid` / taker | Maker |
|---|---|---|
| `csFloatBuyPrice` (outbound) | lowest CSFloat listing, walking the book for quantity | not used in first release |
| `steamSellPrice` (outbound) | highest Steam buy order, walking the book | lowest Steam listing minus 1 cent (`ListBelowAsk`) |
| `steamBuyPrice` (inbound) | never taker, it loses money | own buy order price, see below |
| `csFloatSellPrice` (inbound) | highest CSFloat buy order (instant; not in the first release) | lowest CSFloat listing minus `Trading:CsFloatListingUndercutCents` (listing waits for a buyer; first release) |

Rates are `decimal`, never rounded before comparison. Rounding is for display only. (Bug T12: margins were rounded to whole percent before the threshold test.)

Trade only when `cycleMultiplier > 1 + MinimumCycleMargin`.

### Worked example (2026-12-16)

- Recoil Case outbound: CSFloat 17 cents, Steam bid 25 euro cents. `steamSellerProceeds(25) = 22`. `outboundRate = 22 / 17 = 1.2941`.
- Dreams & Nightmares inbound: `inboundRate = 0.812`.
- `cycleMultiplier = 1.2941 × 0.812 = 1.0508`, so +5.1% per cycle before the withdrawal fee.
- The legacy flat fee gives `0.2175 / 0.17 = 1.279`, 1.5 points too low.

## steamEuroValue

Value of one Steam euro in CSFloat dollars: the best `inboundRate` that is actually achievable at meaningful volume. It cancels out of `cycleMultiplier`. It is used for:

1. valuing the Steam balance and leftover Steam euro in reports,
2. splitting profit per direction in the fill log,
3. the outbound decision: it is the single reference inbound rate. An outbound trade is taken only when `outboundRate × steamEuroValue > 1 + MinimumCycleMargin`.

`SteamEuroValueEstimator` computes a suggested value: the volume-weighted average `inboundRate` of realised inbound fills over the last `Trading:SteamEuroValueEstimateDays`. With fewer than `Trading:SteamEuroValueEstimateMinimumFills` fills it returns no suggestion. The configured `Trading:SteamEuroValue` (0.812 measured 2026-12-16) is what the code uses. The Overview page shows the suggestion beside it. It is never updated automatically.

## Inbound buy order price

For an inbound case, the highest Steam buy order price worth placing, given `referenceOutboundRate`, written `R` below: the best `outboundRate` at the first book level among enabled outbound cases with fresh books, or `1 / steamEuroValue` if there is none. `csFloatSellPrice` is the planned listing price, the lowest CSFloat listing minus `Trading:CsFloatListingUndercutCents`:

```
maximumBuyPrice = floor( csFloatSellerProceeds(csFloatSellPrice) × R / (1 + MinimumCycleMargin) )     in euro cents
```

Derivation: `cycleMultiplier = R × proceeds / steamBuyPrice > 1 + margin`. The inequality is strict: when the division is exact (the floor changes nothing), subtract 1 cent.

The order price is `min(maximumBuyPrice, highestCompetingBid + InboundBuyOrderIncrementCents)`, and never at or above the lowest Steam listing. If `maximumBuyPrice` is below the highest competing bid minus `Trading:InboundBuyOrderMaximumDistanceCents`, no order is placed.

Worked number: CSFloat sell price 82 cents, proceeds 80. `R = 1.2941`, margin 0.03. `maximumBuyPrice = floor(80 × 1.2941 / 1.03) = floor(100.51) = 100` euro cents.

## Sizing and the capital budget

This replaces the legacy sizing, which never reduced the wallet between opportunities and added a hardcoded 500 and 1,000 dollars to capital.

`CapitalBudget` is created once per planning pass:

```
availableUnitedStatesDollarCents = csFloatAvailableBalance
                                 − sum(cost of own CSFloat purchases in state Planned, Submitted or OutcomeUnknown)
                                 − MinimumCsFloatBalance
availableEuroCents               = steamWalletBalance
                                 − sum(remaining quantity × price of own open Steam buy orders)
                                 − MinimumSteamBalance
```

Negative values clamp to zero. Pending CSFloat proceeds are never included (invariant 4).

- `TryReserve(amount)` succeeds only if `amount ≤ available`, and then **reduces** `available`. There is no other way to obtain spending permission.
- The opportunity sizer walks opportunities in descending `cycleMultiplier`. For each, the quantity is the minimum of: book depth at acceptable prices, unlocked unreserved inventory units of the case to sell, remaining per-case exposure, per-order cost limit, and what `TryReserve` grants.
- Steam balance band: outbound trades add Steam euro. Outbound quantity is also capped so that `steamWalletBalance + seller proceeds of open own Steam sell listings + proceeds of trades already granted in this plan + proceeds of this trade ≤ MaximumSteamBalanceEuroCents`.
- `TryReserve` is all or nothing. The sizer first shrinks the quantity to the largest whole number of units whose cost fits the remaining budget, then calls `TryReserve` for that cost.

Required tests:

1. Property: for any list of opportunities, the sum of reserved amounts never exceeds the starting available amount, per currency.
2. Regression for bug T1: CSFloat balance 1,000 cents, minimum balance 0, no open commitments. Three opportunities, each 3 units at 200 cents per unit (600 cents). Result: first granted 3 units (600), second reduced to 2 units (400), third granted 0. Total reserved 1,000.
3. Open buy orders reduce the euro budget.

## Profit per fill

Stored on every fill, in CSFloat US dollar cents, using the `steamEuroValue` and exchange rate in force at the time of the fill (both stored on the row):

| Fill | Profit contribution |
|---|---|
| CSFloat purchase (outbound buy) | `− price` |
| Steam sale (outbound sell) | `+ sellerProceedsEuro × steamEuroValue` |
| Steam purchase (inbound buy) | `− priceEuro × steamEuroValue` |
| CSFloat sale (inbound sell) | `+ csFloatSellerProceeds(price)` |

The sum over the two fills of a paired trade is that trade's profit. Realised cycle profit, independent of `steamEuroValue`, is reported separately on the Overview page as the change in total CSFloat dollars at constant inventory counts.
