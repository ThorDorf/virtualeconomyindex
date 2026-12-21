# Steam Community Market connector

- Endpoint: `GET market/priceoverview/?appid=730&currency=1&market_hash_name=<name>`, one item per request. Undocumented and public (decision DATA-4). Never a cookie, never a Steam account, never the Steam Web API key.
- History: until task ING-068 the connector crawled `market/search/render`, which answers 404 since December 2026.
- Terms: https://store.steampowered.com/agreement, read on 2026-12-17 (last updated 2026-09-10). Risk class 3 (grey, DATA-4): the first source switched off on a complaint.
- Price unit: dollar text such as `$1,234.56`. Price basis: `BuyerPays` (Steam's fees are included).

## Verify results

No request was sent to Steam while developing (project rule), so these are not verified live:

- (a) response fields `success`, `lowest_price`, `volume`, `median_price`: not verified.
- (b) dollar text for `currency=1`, with an optional ` USD` after the amount: not verified. Any other format gives no price and a warning in the log.
- (c) status 500 with `{"success":false}` for an unknown name: not verified. It counts as "no price"; any other status 500 fails the run.
- (d) limit: community reports say about 20 requests per minute per address. This connector sends at most 10 and the history client of ING-063 at most 5.

The fixtures are built by hand (`*-documentation-example.json`); they are not live responses.

## Behaviour

- `ConnectorPollingJob` asks for the `MaximumItemsPerCycle` (500) variants with the highest listed value. Every requested name yields one observation, with null prices when Steam has none, so a name without a price never holds up a pass.
- Cursor: `<names completed>|<pass start, ISO 8601>`, then `done|<pass start>`. While the pass start is younger than `PollingIntervalSeconds`, nothing is sent.
- `volume` is sales in 24 hours (`SalesCountLast24Hours`). The endpoint has no listing count, so `Quantity` is null.
- HTTP 429 or 403 pauses the connector for `Backoff:InitialPauseSeconds` (1800, doubling); the next run resumes from the cursor.
- One step sends about 7 requests (`TimeoutSeconds` 45), so a pass of 500 names needs about 70 steps.

## Switches

- `Connectors:SteamCommunityMarket:Enabled` false: nothing is requested.
- `Connectors:SteamCommunityMarket:DisplayEnabled` false: Steam disappears from pages and from the reference price. No page, index or calculator may depend on Steam (PROD-2).
