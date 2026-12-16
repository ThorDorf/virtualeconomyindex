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
- [ ] **V9. CSFloat seller fee rounding.** Sell one item at an odd price (for example 0.17 dollars) and record the exact proceeds. Is the 2% fee rounded up per item?
  *Safe value:* `Fees:CsFloat:SellerFeeRounding = Up` (the pessimistic choice).
- [ ] **V10. CSFloat payout timing.** Record how long sale proceeds stay pending, measured from the verified trade.
  *Safe value:* `Inventory:CsFloatPayoutDelayDays = 8`. Pending proceeds are never spent regardless.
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
- [ ] **V17. Per-item publisher fee.** On three case listing pages, record the publisher fee rate the page reports. Confirm it is 0.10 for cases.
  *Safe value:* the fee schedule checker compares the wallet's fee constants with configuration on every reconciliation.

## Still unverified from the brief

These remain open and are restated so they are not forgotten: how reliably Steam buy orders fill and at what price (answered by running `DryRun`, then `Live` at small size, and reading the fill log), the optimal inventory size for the available capital, and the exact CSFloat payout timing (V10).
