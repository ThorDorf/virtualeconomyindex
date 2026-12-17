# Steam Community Market connector

- Documentation: none published (the endpoint is undocumented). Specification: `docs/08-data-sources-and-compliance.md` section 2.10.
- Terms: https://store.steampowered.com/agreement, read on 2026-12-17 (last updated 2026-09-10). Section 4.C forbids "scripts, bots, macros, or other non-human-controlled systems". Risk class 3 (grey, DATA-4): the connector stays `Enabled: false` until the owner has decided; it is the first source switched off on a complaint.
- Price unit: integer cents of the requested currency, divided by 100 (United States dollars, `currency=1`). Price basis: `BuyerPays` (Steam's fees are included).
- Endpoint: `GET market/search/render/?appid=730&norender=1&start=<offset>&count=100&sort_column=name&sort_dir=asc&currency=1`. Never a cookie, never a Steam account, never the Steam Web API key.

## Verify results

No request was sent to Steam (project rule: no real marketplace is called while developing), so the four items are not verified:

- (a) response shape: not verified: no request to the endpoint was made; the shape of the data sources document is used.
- (b) `sell_price` is in cents: not verified (same reason).
- (c) `currency=1` is dollars: not verified (same reason).
- (d) `total_count` is stable between pages: not verified (same reason).

The fixtures are built by hand from the documented shape (`*-documentation-example.json`); they are not live responses.

## Behaviour

- Cursor: `<offset>|<pass start, ISO 8601>`; `done|<pass start>` after the last page. While the pass start is younger than `PollingIntervalSeconds` a `done` cursor yields nothing and sends nothing. The last observation of a page carries the cursor of the next page (every observation of that page carries the same one).
- A page with fewer than `PageSize` rows before `total_count` is requested once more and then accepted. `success` false ends the run; the next run resumes at the same offset.
- HTTP 429 or 403: the shared pause handler pauses the connector for `Backoff:InitialPauseSeconds` (1800, doubling) and `ConnectorPausedException` ends the enumeration; the next run resumes from the same offset. `ResumeAfterTooManyRequestsSeconds` carries the same value and is bound for documentation; the pause is applied by the shared handler.
- The client is registered with `UseCookies = false`, so a cookie Steam sets is never sent back.
- Rows with a missing name, a negative or missing listing count, or no positive price while listings exist are skipped and counted. `sell_price_text` is never read; `asset_description` is discarded.

## Switches

- `Connectors:SteamCommunityMarket:Enabled` false: nothing is requested (default).
- `Connectors:SteamCommunityMarket:DisplayEnabled` false: Steam disappears from pages and from the reference price (`MarketplaceConfigurationSyncJob` copies it to `is_displayed`, and `ReferencePriceJob` requires `is_displayed` and `includes_in_reference_price`). No page, index or calculator may depend on Steam (PROD-2).

## Not used

`priceoverview`, `itemordershistogram`, `pricehistory`, any inventory call, any logged-in endpoint (data sources section 3).
