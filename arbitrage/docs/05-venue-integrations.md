# 05. Venue integrations

Verification marks used here:

- **Confirmed**: read in an official source, or measured by this project on 2026-12-16.
- **Third party**: reported by a community source or library, not by the venue.
- **Unverified**: must be checked by hand. The matching item number in [11-manual-verification-checklist.md](11-manual-verification-checklist.md) is given as `V<number>`.

Neither venue could be reached from the planning environment. Every request shape below must be confirmed against live responses in work package group D, and a recorded response saved as a test fixture (with secrets and personal data removed).

## General client rules

1. One typed client class per venue area, each behind a port interface from `Arbitrage.Application/Ports`.
2. All calls go through the per-venue rate limiter. On HTTP 429 the limiter blocks that venue for `BackoffSecondsAfterTooManyRequests` and the current run skips the remaining cases for that venue, recording them as not collected. It never sleeps and retries in an unbounded loop (bug A2).
3. Parsers return a result type (`Success` with data, or `Failure` with reason). A missing field is a failure, never a zero.
4. Read calls retry at most 2 times on network errors and 5xx responses. Write calls never retry (see [02-target-architecture.md](02-target-architecture.md)).
5. Every client has contract tests against recorded fixtures in `tests/Arbitrage.Infrastructure.Tests/Fixtures/<Venue>/`.

## Steam

### Facts

| Fact | Mark |
|---|---|
| Fee rule as in [03-domain-and-pricing-math.md](03-domain-and-pricing-math.md) | Third party (mirror of Steam's script). The brief states the same rule |
| The sell request takes seller proceeds in cents, not the buyer price | Third party |
| Items received by trade are locked 7 days: cannot be sold on the Market or traded. The sender can reverse in that window | Third party quoting Valve |
| A reversal undoes **all** protected trades of the reversing account in the window and restricts that account for 30 days | Third party |
| Trade Protection started July 2025 | Third party |
| Items bought on the Market carry a hold of about 7 days from the purchase time | Third party. Whether they can be re-listed on the Market during the hold: **unverified, V2** |
| Every sell listing needs a mobile confirmation | Third party |
| Market purchases may ask for a mobile confirmation. Whether creating a buy order does: **unverified, V3** |
| Total buy order value limited to 10 times the wallet balance; wallet balance cap | **Unverified, V5** |
| The Market frontend was rebuilt in 2026. The old search endpoint returns 404. The listing page no longer contains `item_nameid`. It embeds the order book (`amtMaxBuyOrder`, `amtMinSellOrder`, `rgCompactBuyOrders`, `rgCompactSellOrders` as price and quantity pairs, `eCurrency` 3 for euro) and the median sale history | Confirmed by this project 2026-12-16 |
| Listing pages return 429 after about 7 requests at 4-second spacing; the block lasted about 6 minutes; 12-second spacing worked for 40 pages | Confirmed by this project 2026-12-16 |
| `priceoverview` with `currency=3` has a separate, looser limit | Confirmed by this project |
| Legacy endpoints `itemordershistogram`, `createbuyorder`, `getbuyorderstatus`, `cancelbuyorder`, `sellitem`, `mylistings`, `myhistory`, `removelisting`, `inventory/{steamid}/730/2` still work | **Unverified, V1**. The legacy application used several of them until at least April 2026 |
| Active listings can be re-priced without relisting since November 2026 | Third party |
| Trade offers and trade history for Counter-Strike 2 need an access token; a Web API key is not enough | Third party |
| A rolled-back trade shows status 12 in `IEconService/GetTradeHistory` and `GetTradeStatus`, while the offer stays "accepted" | Third party, **V6** |
| Steam's terms forbid automation of the Market, and accounts can be restricted | Third party. Account risk is accepted by the brief |

### Session (work package D3)

Target design, decision D16:

1. The administrator enters account name, password, Steam Guard shared secret, identity secret and device identifier once on the Credentials page. They are stored encrypted (`VenueCredential`).
2. `SteamSessionProvider` logs in through Steam's authentication service as platform type mobile application, answering the Steam Guard challenge with a generated time-based code, and receives a refresh token. Library: **SteamKit2** (stable 3.5.0, October 2026, targets .NET 8 and .NET 10, actively maintained) for the authentication calls only.
3. The refresh token mints access tokens. The web cookie is `steamLoginSecure = {SteamIdentifier}%7C%7C{accessToken}` (third party, V7) plus a self-generated `sessionid` cookie that is echoed in POST forms.
4. `SessionMaintenanceService` renews the access token before it expires and alerts 14 days before the refresh token expires. Renewing a refresh token invalidates the old one at once, so the new token is saved in the same transaction before first use.
5. Fallback if V7 fails: a Credentials page field to paste `steamLoginSecure`, stored encrypted, never displayed back, with an expiry warning. Same port interface, different implementation, chosen by `Venues:Steam:SessionSource` (`RefreshToken`, `PastedCookie`).

No cookie, tracking identifier, Steam identifier, billing name or address is a constant in code (all were in the legacy source). Billing details, if `createbuyorder` still requires them, are `VenueCredential` entries.

### Steam Guard (work package D4)

`SteamGuardCodeGenerator`: time-based code from the shared secret (HMAC-SHA1 over the 30-second counter, Steam's 26-character alphabet, 5 characters). Pure function, test with a known vector.

`SteamGuardConfirmationClient`: lists and accepts mobile confirmations using the identity secret. Reference implementations to port from (both open source, check each licence and credit it): the vendored SteamAuth code in the legacy repository (`Services/API/SteamGuard/SteamAuth`), and ArchiSteamFarm's mobile authenticator. Confirmations are matched to the order by the **creator identifier** (listing or offer id) returned by Steam, never by parsing a price out of a headline (bug T4). If the identifier is unavailable, the fallback match is type plus asset name plus exact cents parsed with the culture-aware money parser.

### Read operations

| Port method | Source | Notes |
|---|---|---|
| `GetOrderBook(case)` | Listing page `GET /market/listings/730/{name}`, parse the embedded order book, euro | Works today (confirmed). 12-second spacing. If V1 shows `itemordershistogram` still works and an item name identifier can be found, add it as a second implementation and pick by configuration |
| `GetPriceOverview(case)` | `GET /market/priceoverview?appid=730&currency=3&market_hash_name=` | Cheap fallback: lowest price and median only |
| `GetInventory()` | `GET /inventory/{steamid}/730/2?l=english&count=...` with paging by `last_assetid` | Returns asset id, class id, marketable, tradable, market hash name and the tradable-after text if present. Build the description lookup **once** across all pages (bug A3). An asset with no matching description is reported as unknown and is **not** sellable (legacy treated it as sellable) |
| `GetWallet()` | Wallet block embedded in an authenticated Market or inventory page (`g_rgWalletInfo` or the new `CurrentUserWalletDetails`) | Euro cents: balance and any delayed balance. Also yields the fee constants, which the session check compares to configuration and raises a `FeeScheduleMismatch` discrepancy if they differ |
| `GetBuyOrderStatus(orderId)` | `GET /market/getbuyorderstatus?sessionid=&buy_orderid=` | Filled quantity, remaining quantity, active flag. V1 |
| `GetMyListings()` | `GET /market/mylistings/render/?start=&count=100` | Active listings, listings awaiting confirmation, own buy orders |
| `GetMyHistory(since)` | `GET /market/myhistory/render/?start=&count=100` | Completed purchases and sales with price and time. Source of Steam fills |
| `GetTradeHistory(since)` | `IEconService/GetTradeHistory` with access token | Trade status including rollback (status 12, V6) |

### Write operations

| Port method | Source | Notes |
|---|---|---|
| `CreateBuyOrder(case, priceEuroCents, quantity)` | `POST /market/createbuyorder` with `currency=3`, `price_total = price × quantity` | Returns the buy order id. Currency is always the wallet currency from configuration (legacy ignored its argument) |
| `CancelBuyOrder(orderId)` | `POST /market/cancelbuyorder` | |
| `CreateSellListing(reservedInventoryUnit, sellerProceedsEuroCents)` | `POST /market/sellitem` with `price = seller proceeds` | Then confirm through Steam Guard |
| `RemoveListing(listingId)` | `POST /market/removelisting/{id}` | |
| `SendTradeOffer(tradeUrl, reservedInventoryUnits)` | `POST /tradeoffer/new/send` | Then confirm. Behind `Venues:Steam:AutomaticTradeOffers`, default false (decision O5, V4) |

## CSFloat

### Facts

| Fact | Mark |
|---|---|
| Authentication is an API key in the `Authorization` header with no prefix, created on the profile developer tab | Confirmed (official documentation) |
| Documented endpoints: list listings, get listing, create listing (`asset_id`, `type`, `price` in cents) | Confirmed |
| Other endpoints below | Third party (community client), the legacy application used several |
| Seller fee 2%, rounded up to the cent; no buyer fee | Third party. Rounding: **V9** |
| Withdrawal fee by lifetime sales: 2.5% below 2,500 dollars, 2.0%, 1.5% from 10,000, 1.0% from 50,000, 0.5% from 100,000 | Third party |
| Card deposit fee 2.8% | Confirmed in a 2023 CSFloat post, may be stale |
| Proceeds become available about 8 days after the sale | Third party. **V10** |
| The seller sends the Steam trade offer from their own account, within a deadline after accepting (reported as 2 hours), and CSFloat verifies delivery through its browser extension or mobile application | Confirmed that the seller sends and that the extension verifies. Deadline: third party |
| Whether a sale is verified when the offer is sent by automation without the extension | **Unverified, V4** |
| Reversing a sold trade leads to a ban and loss of proceeds for the reverser. Who bears the loss when a counterparty reverses | **Unverified, V11** |
| `GET /listings/price-list` (all items, lowest price and quantity) is public | Confirmed by this project 2026-12-16 |
| `GET /history/{name}/graph` (daily count and average price) is public | Confirmed by this project |
| `GET /meta/exchange-rates` | Confirmed by this project |
| Rate limits are not documented beyond HTTP 429 | Confirmed |
| CSFloat's rules on automated selling | **Unverified, V12** |

### Session

API key only (`VenueCredential` `CsFloatApiKey`). The legacy pasted session cookie is dropped. If V8 shows an endpoint needs a browser session, add that one credential, encrypted.

### Operations

Base address `https://csfloat.com/api/v1/`. Prices are US dollar cents.

| Port method | Request | Notes |
|---|---|---|
| `GetLowestListings(case, limit 50)` | `GET listings?market_hash_name=&sort_by=lowest_price&type=buy_now&limit=50` | Ask book. Keep listing id and exact price per listing |
| `GetBuyOrders(case)` | `GET listings/{id}/buy-orders` for a listing of that case | Bid book. V8 |
| `GetPriceList()` | `GET listings/price-list` | One request for all cases. Used to pre-filter which cases deserve a full book read |
| `GetAccount()` | `GET me` | Available balance, pending balance, Steam identifier, trade URL |
| `GetInventory()` | `GET me/inventory` | Asset ids CSFloat sees as listable |
| `GetTrades(role, states)` | `GET me/trades?role=&state=&limit=&page=` | States reported: queued, pending, verified, failed, cancelled (V8). Source of CSFloat fills |
| `GetOwnListings()` | `GET me/listings` or the stall endpoint (V8) | |
| `BuyListings(listingIds, totalPriceCents)` | `POST listings/buy` with `contract_ids` and `total_price` | `total_price` is the sum of the **listing prices actually selected**, never the opportunity price (bug T2) |
| `CreateListing(reservedInventoryUnit, priceCents)` | `POST listings` with `type=buy_now` | |
| `UpdateListingPrice(listingId, priceCents)` | `PATCH listings/{id}` | |
| `RemoveListing(listingId)` | `DELETE listings/{id}` | |
| `AcceptSales(tradeIds)` | `POST trades/bulk/accept` | |

Selecting listings to buy compares integer cents with integer cents: `listing.PriceCents <= maximumPriceCents`. No division (bug T2 was `listing.Price / 100` in integer arithmetic).

## Exchange rate

Frankfurter, base `https://api.frankfurter.dev`, no key. `GET /v2/rate/eur/usd` (confirm the exact path in work package D8; version 1 `GET /v1/latest?base=EUR&symbols=USD` is the fallback). One call per day, stored in `ExchangeRateObservation`. Reporting only. If the call fails, the last stored rate is used and its date is shown. A missing rate never blocks trading and is never replaced by 1.0 (bug A4). The first observation is fetched at worker start; the worker stays in `Observe` until one exists.

## Alerts

Email through SMTP with MailKit. One message per event class per `Alerts` throttle window at most (a digest), except `Critical`, which sends at once. Email content never includes credentials. If SMTP is not configured, alerts are only logged and shown on the Overview page.
