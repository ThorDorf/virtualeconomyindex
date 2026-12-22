# Steam Community Market connector

- Endpoint: `GET market/priceoverview/?appid=730&currency=1&market_hash_name=<name>`, one item per request. Undocumented and public (decision DATA-4). Never a cookie, never a Steam account, never the Steam Web API key.
- History: until task ING-068 the connector crawled `market/search/render`, which answers 404 since December 2026.
- Terms: https://store.steampowered.com/agreement, read on 2026-12-17 (last updated 2026-09-10). Risk class 3 (grey, DATA-4): the first source switched off on a complaint.
- Price unit: dollar text such as `$1,234.56`. Price basis: `BuyerPays` (Steam's fees are included).

## Verify results

No request was sent to Steam while developing (project rule), so these are not verified live:

- (a) response fields `success`, `lowest_price`, `volume`, `median_price`: not verified.
- (b) dollar text for `currency=1`, with an optional ` USD` after the amount: not verified. Any other format gives no price and a warning in the log.
- (c) status 500 with `{"success":false}` for an unknown name: not verified. The name is skipped without a retry; any other status 500 is retried and then fails the run.
- (d) limit: community reports say about 20 requests per minute per address. This connector sends at most 10 and the history client of ING-063 at most 5.

The fixtures are built by hand (`*-documentation-example.json`); they are not live responses.

## Behaviour

- `ConnectorPollingJob` asks for the `MaximumItemsPerCycle` (800) variants with the highest listed value; the connector asks for them in name order, so a changed value does not move the cursor. A name with nothing listed gets a null price. A failed or unreadable answer is counted as invalid and leaves the stored price; the pass moves on.
- Cursor: `<names completed>|<pass start, ISO 8601>`, then `done|<pass start>`. While the pass start is younger than `PollingIntervalSeconds`, nothing is sent.
- `volume` is sales in 24 hours (`SalesCountLast24Hours`). The endpoint has no listing count, so `Quantity` is null.
- HTTP 429 or 403 pauses the connector for `Backoff:InitialPauseSeconds` (1800, doubling); the next run resumes from the cursor.
- One step sends about 7 requests (`TimeoutSeconds` 45). A pass that is not finished goes on in the same call of the job runner, in turn with the other unfinished jobs: about 2 or 3 steps per 5-minute call, so 4 to 5 hours for 800 names (estimate).

## Switches

- `Connectors:SteamCommunityMarket:Enabled` false: nothing is requested.
- `Connectors:SteamCommunityMarket:DisplayEnabled` false: Steam disappears from pages and from the reference price. No page, index or calculator may depend on Steam (PROD-2).
