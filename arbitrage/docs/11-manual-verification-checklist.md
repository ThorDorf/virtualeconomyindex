# 11. Manual verification checklist

Facts the plan depends on that could not be confirmed from the planning environment (it cannot reach Steam or CSFloat). The account owner checks each one with the real accounts, with the smallest possible amount, and writes the result and date in this file through a pull request. Until an item is ticked, the switch in the last column stays at its safe value.

How to record a result: replace `[ ]` with `[x]`, add `Result (date): …` under the item, and attach a scrubbed sample response to `tests/Arbitrage.Infrastructure.Tests/Fixtures/` where one is asked for. Scrubbed means no cookies, tokens, Steam identifiers, trade URLs, names or addresses.

## Blocking group D (venue clients)

- [ ] **V1. Steam Market endpoints after the 2026 frontend rebuild.** While logged in, open the browser developer tools on the Market and check which of these still answer: `market/itemordershistogram`, `market/priceoverview`, `market/createbuyorder`, `market/getbuyorderstatus`, `market/cancelbuyorder`, `market/sellitem`, `market/removelisting`, `market/mylistings/render`, `market/myhistory/render`, `inventory/{steamid}/730/2`. For those that fail, record the request the new pages make instead. Save one scrubbed response of each.
  *Safe value until done:* only the listing page parser and `priceoverview` are used (both confirmed working 2026-12-16).
  Result (2026-12-16, partial, read side only): checked from a logged-in browser on the rebuilt Market. Write endpoints were not called, because a call could place an order or a listing.
  - Still answer: `priceoverview` (200, same JSON); `getbuyorderstatus` (200, `{"success":8}` for a non-existent order id); `inventory/{steamid}/730/2` (200, `count=75` accepted, `last_assetid`/`more_items` only present when more pages exist; descriptions carry `market_tradable_restriction` and `market_marketable_restriction`, both 7 for cases).
  - Gone (404, HTML page): `itemordershistogram`, `mylistings/render`, `myhistory/render`, `mylistings`, `search/render`.
  - Replacements the new pages use:
    - Order book: `GET /market/orderbook?q=Load&qp=[730,"<market_hash_name>"]` (URL-encoded JSON array). Returns `{"data":{"success":true,"data":{amtMaxBuyOrder, amtMinSellOrder, eCurrency, cBuyOrders, cSellOrders, rgCompactBuyOrders, rgCompactSellOrders}}}`, prices in euro cents as price/quantity pairs. No `item_nameid` needed. Buy side: 25 levels; sell side: full depth (670 levels for Fracture Case). The page polls it.
    - History: `GET /market/actions?q=QueryMyHistory&qp=[start,50]`. Only a page size of 50 is accepted (other sizes give HTTP 400 with `eResult` 8). Items: `event_type` 3 = sale (`purchase.received_amount` = seller proceeds), 4 = purchase (`purchase.paid_amount` + `paid_fee` = buyer price, plus `added_tax`); `time_event` and `time_listing` are Unix **milliseconds**; currency id 2003 = euro.
    - Own listings and own buy orders: server-rendered pages `/market/activelistings` and `/market/buyorders` (no separate data request seen; account had none open, so the item shape is not recorded).
    - Item pages: `/market/listings/730/<name>` now 302-redirects to `/market/listings/730/<market_bucket_id>` (for example `G18DA243004`). Cases are flagged commodity: "Individual listings aren't accessible"; buyers place orders and the cheapest listing is matched to the highest order.
  - Write side, from the frontend code (not called): the new Market bundle no longer contains `createbuyorder`, `cancelbuyorder`, `removelisting` or `sellitem`. It calls named actions `CreateBuyOrder` (fields `appid, market_hash_name, eCurrency, price_total, quantity, tradefee_tax, confirmation_id`, plus billing `first_name, last_name, billing_address, city, us_state, country_code, postcode, bSaveAddress`), `CancelBuyOrder`, `CancelSellListing` (`listing_id`), `QueryBuyOrderStatus`, `QueryPriceHistory`, and a reprice action (seller and buyer price, `listingID`). The HTTP method and encoding of these mutation actions were not seen. Selling still starts on the inventory page, whose React dialog posts `market/sellitem` with `sessionid, appid, contextid, assetid, amount, price`. Whether the legacy `createbuyorder`, `cancelbuyorder` and `removelisting` POST routes still answer is unknown; capture the real requests in the developer tools during V3 and V13.
  - Wallet: the Market pages no longer define `g_rgWalletInfo`; the legacy inventory page still does.
  - Fixtures: `arbitrage/tests/Arbitrage.Infrastructure.Tests/Fixtures/Steam/` (see its README).
  *Remaining:* the request shapes of the write actions (needs a real order, done with V3/V13).
- [ ] **V7. Steam session from a refresh token.** Confirm that a mobile-platform login yields a refresh token, that an access token minted from it works as the `steamLoginSecure` cookie value for Market pages, and how long each lives.
  *Safe value:* `Venues:Steam:SessionSource = PastedCookie`.
- [ ] **V8. CSFloat endpoints not in the official documentation.** With the new API key, confirm paths, fields and state names for: `me`, `me/inventory`, `me/trades` (which states exist), own listings, `listings/{id}/buy-orders`, `listings/buy`, `PATCH` and `DELETE listings/{id}`, `trades/bulk/accept`. Record rate limit response headers if any. Save scrubbed responses.
  *Safe value:* only the documented listing endpoints and the public price list are used.
  Result (2026-12-16, partial, read side only): checked with the logged-in **browser session**, not the API key, so whether the key is accepted on each path is still open. Write endpoints were not called.
  - `GET me`: 200. `user.balance` and `user.pending_balance` are integer cents; also `fee` (0.02 on this account), `withdraw_fee` (0.025), `preferences.currency`, `steam_id`, `statistics`. There is **no `trade_url` field** (only `trade_token`).
  - `GET me/inventory`: 200, a bare array of items: `asset_id, market_hash_name, tradable (0/1), is_commodity, type, reference {base_price, predicted_price, quantity, buy_order {max_price, quantity}}`.
  - `GET me/trades?limit=&page=`: 200, `{count, trades[]}`. `state` filter accepts exactly `queued`, `pending`, `verified`, `failed`, `cancelled` (comma list allowed; any other name gives 400). Counts on this account: verified 3163, cancelled 180, failed 58, queued 0, pending 0 (total 3401). `role=seller` / `role=buyer` work. Trade fields include `accepted_at`, `verification_mode` (`escrow`, `inventory`), `steam_offer {id, state, is_from_seller, sent_at, deadline_at, can_cancel_at}`, `trade_protection_ends_at`, `verified_at`, `verify_sale_at`, `is_settlement_period`, `inventory_check_status`, `contract {id, price, state (sold, refunded), item}`. The offer deadline is 2 hours after `accepted_at`. On all 500 most recent sales (7 to 19 August 2026) `steam_offer.is_from_seller` is `false` and the offer was sent seconds after acceptance; what that means for who sends the offer must be settled in V4.
  - Own listings: `GET me/listings` is **404**. Use `GET users/{steam_id}/stall?limit=` → `{total_count, total_price, cursor, data[]}`, listing `state` `listed`.
  - `GET listings/{id}/buy-orders?limit=`: 200, bare array `{market_hash_name, hybrid_properties, qty, price}` aggregated per price (cents).
  - `GET me/transactions?limit=&page=`: 200, `{count, transactions[]}` with `type` (`contract_sold`, `trade_verified`, `fine`, `contract_sale_refund`, `contract_purchased`, `contract_purchase_refund`, `deposit`, `withdrawal`), `balance_offset`, `pending_offset`, `details` (for `contract_sold`: `fee_amount` as a **string**). Not in the plan yet; it is the cleanest source of fees and payouts.
  - Rate limit headers on every response: `x-ratelimit-limit`, `x-ratelimit-remaining`, `x-ratelimit-reset` (Unix seconds). Limits differ per endpoint (browser session): `listings/{id}/buy-orders` 20 per about 1 minute; `listings` 200 per about 1 hour; `me/trades` 100 per window (about 10 minutes, inferred from the reset time); `me/inventory` 120 per about 24 hours; `me`, `me/transactions`, `users/{id}/stall` 50,000 per about 24 hours.
  - Not called (they buy, change or remove listings, or accept sales): `listings/buy`, `PATCH`/`DELETE listings/{id}`, `trades/bulk/accept`. They do not appear in the two main CSFloat scripts (lazy-loaded chunks not checked).
  - Fixtures: `arbitrage/tests/Arbitrage.Infrastructure.Tests/Fixtures/CsFloat/` (see its README).
  *Remaining:* repeat the reads with the API key (paths and limits may differ), and capture the write requests the first time each is used.

## Blocking money-moving switches

- [ ] **V2. Hold on Steam Market purchases.** Buy one cheap case on the Market. Record: when it becomes tradable, when it becomes marketable, whether it can be listed on the Market during the hold, whether CSFloat can list it during the hold.
  *Safe value:* `Inventory:SteamMarketPurchaseHoldDays = 7`, and units unlock only when Steam reports them marketable and tradable.
- [ ] **V3. Buy order confirmation.** Place one small buy order. Does it need a mobile confirmation? Does the fill need one?
  *Safe value:* a submitted order stays `AwaitingConfirmation` until it appears in own listings, and only then becomes `Open`.
- [ ] **V4. CSFloat verification of an automated trade offer.** Sell one case on CSFloat and send the Steam offer without the browser extension running (for example from the Steam mobile application). Does CSFloat verify the sale and pay out?
  *Safe value:* `Venues:Steam:AutomaticTradeOffers = false`.
- [ ] **V5. Steam limits.** Record the wallet balance cap for the account's country, the rule limiting total buy order value relative to the balance, and any limit on the number of listings.
  *Safe value:* `Risk:MaximumOpenBuyOrderValueEuroCents` far below the balance, `Risk:MaximumSteamBalanceEuroCents = 30000`.
- [ ] **V6. Rollback visibility.** Confirm from Steam's developer documentation or a real case that `IEconService/GetTradeHistory` reports a reversed protected trade with status 12, and that it requires an access token.
  *Safe value:* the inventory checker flags any unit that disappears, which also catches a rollback.
- [x] **V9. CSFloat seller fee rounding.** Sell one item at an odd price (for example 0.17 dollars) and record the exact proceeds. Is the 2% fee rounded up per item?
  *Safe value:* `Fees:CsFloat:SellerFeeRounding = Up` (the pessimistic choice).
  Result (2026-12-16): **rounded up, per item.** Answered from the account's existing sales instead of a new sale: in `me/transactions`, each `contract_sold` entry has `pending_offset` = price − fee and `details.fee_amount` = fee. All 1,556 sales from 2025-03-18 to 2026-09-04 match `fee = ceil(0.02 × price)`; 692 of them have prices where rounding up and rounding to nearest differ (for example 14 → 1, 24 → 1, 54 → 2, 159 → 4, 715 → 15, 910 → 19), and every one rounds up. Floor is also ruled out (494 → 10). Smallest fee seen is 1 cent (price 14). The account's rate is `me.user.fee = 0.02`. Keep `SellerFeeRounding = Up`; read the rate from `me.user.fee` rather than hard-coding 2%.
- [x] **V10. CSFloat payout timing.** Record how long sale proceeds stay pending, measured from the verified trade.
  *Safe value:* `Inventory:CsFloatPayoutDelayDays = 8`. Pending proceeds are never spent regardless.
  Result (2026-12-16): measured from the account's `me/transactions` history (1,425 sales with both entries).
  - Measured **from the verified trade**, proceeds are pending for **zero time**: the `trade_verified` entry itself moves the amount from pending to available (`balance_offset = +x`, `pending_offset = −x`, same entry, every case).
  - Measured **from the sale** (`contract_sold` → `trade_verified`), since trade protection: minimum 168 h (7.0 days), median 188.6 h (7.9 days), 90th percentile 214 h (8.9 days), maximum 851 h (35 days, one case in January 2026). August 2026 alone (880 sales): median 178.7 h, 90th percentile 201.7 h, maximum 320 h. Before trade protection (March 2025) it was under a day.
  - Verification follows Steam's protection window: on the 403 verified trades of August 2026, `verified_at` is 0 to 24 h (median 0.95 h) after `trade_protection_ends_at`, which is about 7 days after acceptance. `trade_verified.details.type` is `buyer_ping` (944), `delay` (459), `notary` (20) or `buyer_confirm` (2).
  - Consequence: release proceeds on the `trade_verified` transaction (or `verified_at`), not on a timer. `CsFloatPayoutDelayDays` only matters for cash-flow forecasts; 8 days is near the median and 9 days covers 90%.
- [ ] **V13. Selling into a Steam buy order.** List one unit at the seller proceeds matching the highest bid. Does it fill at once, and are the proceeds what `steamSellerProceeds(bid)` predicts?
  *Safe value:* the fill price checker flags any difference.

- [ ] **V18. Where a listed item lives.** While a case is listed on the Steam Market and not yet sold, does it still appear in the inventory response? Same question for an item in an unaccepted outgoing trade offer.
  *Safe value:* units in `ListedOnSteam` and `InTrade` are never marked missing because they are absent.
- [ ] **V19. Remote access to the simply.com MySQL database** (blocks deployment, work package I2). From a machine outside simply.com: can it connect, is TLS available and can the certificate be verified, is there an address allow-list, what are the connection, query and size limits, how many users per database, and what is the backup retention? Measure the round-trip time of `SELECT 1` from the server's region.
  *Fallback if it fails:* a MySQL 8.4 container beside the worker.

## Policy and account questions

- [ ] **V11. CSFloat reversal policy.** Read the current terms: when a counterparty reverses a protected trade, who bears the loss, and what happens to a purchase whose seller reverses.
- [ ] **V12. CSFloat rules on automation.** Read the terms of service and API terms for selling and buying through the API.
- [ ] **V14. Effect of re-linking the Steam mobile authenticator** (open decision O6): length of any trade or Market hold.
- [ ] **V15. Buy order request details.** Does `createbuyorder` still require billing fields? If so they are stored as encrypted credentials, never in code.
- [ ] **V16. Steam Subscriber Agreement wording on automation.** Read the current text. The brief already accepts account risk; record the wording so the risk is explicit.
- [x] **V17. Per-item publisher fee.** On three case listing pages, record the publisher fee rate the page reports. Confirm it is 0.10 for cases.
  *Safe value:* the fee schedule checker compares the wallet's fee constants with configuration on every reconciliation.
  Result (2026-12-16): **0.10 for cases, confirmed.** The rebuilt listing pages no longer report a fee (no fee field in the page), so it was checked three other ways. (1) The wallet block on the inventory page (`g_rgWalletInfo`) gives `wallet_publisher_fee_percent_default = 0.10`, `wallet_fee_percent = 0.05`, `wallet_fee_minimum = 1`, `wallet_fee_base = 0`. (2) None of the account's 43 inventory descriptions, cases included, carries a per-item `market_fee` override, so the default applies. (3) Every purchase in the last 50 Market history events matches `fee = max(1, floor(0.05 × p)) + max(1, floor(0.10 × p))`, where `p` is the seller proceeds, on three cases: Revolution Case (31 + 4), Fever Case (70 + 10) and Winter Offensive Weapon Case (1190 + 178); no mismatches in 11 purchases. If a description ever carries `market_fee`, it overrides 0.10 for that item.

## Still unverified from the brief

These remain open and are restated so they are not forgotten: how reliably Steam buy orders fill and at what price (answered by running `DryRun`, then `Live` at small size, and reading the fill log), the optimal inventory size for the available capital, and the exact CSFloat payout timing (V10).
